using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Jellyfin.Plugin.SystemMonitor;

/// <summary>
/// Ein Messwert.
/// </summary>
/// <param name="Time">Zeitpunkt (Unix-Millisekunden).</param>
/// <param name="Cpu">CPU-Auslastung des ganzen Systems in Prozent.</param>
/// <param name="RamUsed">Belegter Arbeitsspeicher in Bytes.</param>
/// <param name="RamTotal">Gesamter Arbeitsspeicher in Bytes.</param>
/// <param name="ProcCpu">CPU-Anteil von Jellyfin in Prozent (bezogen auf alle Kerne).</param>
/// <param name="ProcRam">Arbeitsspeicher von Jellyfin in Bytes.</param>
/// <param name="Gpu">GPU-Auslastung in Prozent, -1 wenn keine GPU messbar ist.</param>
/// <param name="GpuVideo">Auslastung der Video-Engine (Transcoding) in Prozent.</param>
/// <param name="GpuMem">Belegter Grafikspeicher in Bytes.</param>
/// <param name="NetDown">Download aller Netzwerkkarten in Bytes pro Sekunde.</param>
/// <param name="NetUp">Upload aller Netzwerkkarten in Bytes pro Sekunde.</param>
/// <summary>
/// Eine Netzwerkkarte mit ihrer zuletzt gemessenen Geschwindigkeit.
/// </summary>
/// <param name="Id">Kennung.</param>
/// <param name="Name">Name (z. B. "Ethernet").</param>
/// <param name="Description">Beschreibung (z. B. Kartenmodell).</param>
/// <param name="Virtual">Sieht nach virtuellem Adapter aus.</param>
/// <param name="Counted">Wird mitgezählt.</param>
/// <param name="Down">Download in Bytes pro Sekunde.</param>
/// <param name="Up">Upload in Bytes pro Sekunde.</param>
/// <param name="LinkSpeed">Verbindungsgeschwindigkeit in Bit/s.</param>
/// <param name="Total">Bisher insgesamt übertragene Bytes (0 = nie benutzt).</param>
public record NetAdapter(string Id, string Name, string Description, bool Virtual, bool Counted, long Down, long Up, long LinkSpeed, long Total = 0);

public record Sample(long Time, double Cpu, long RamUsed, long RamTotal, double ProcCpu, long ProcRam, double Gpu, double GpuVideo, long GpuMem, long NetDown = 0, long NetUp = 0);

/// <summary>
/// Misst CPU und RAM jede Sekunde – aber nur, solange jemand zuschaut.
/// Kommt 60 Sekunden lang keine Anfrage, schläft die Messung (kostet dann nichts).
/// </summary>
public static class SystemSampler
{
    private const int HistorySize = 120;
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);
    private static readonly object Lock = new();
    private static readonly LinkedList<Sample> History = new();

    private static Timer? _timer;
    private static DateTime _lastRequest = DateTime.MinValue;
    private static ulong _prevIdle;
    private static ulong _prevTotal;
    private static bool _hasPrevCpu;
    private static TimeSpan _prevProcCpu;
    private static DateTime _prevProcTime;
    private static long _prevNetRx = -1;
    private static DateTime _prevNetTime;

    /// <summary>Gets the number of logical processors.</summary>
    public static int Cores => Environment.ProcessorCount;

    /// <summary>Gets the newest sample (startet die Messung bei Bedarf).</summary>
    /// <returns>Sample or null if noch keiner vorliegt.</returns>
    public static Sample? Latest()
    {
        Touch();
        lock (Lock)
        {
            return History.Last?.Value;
        }
    }

    /// <summary>Gets the history (bis zu 2 Minuten).</summary>
    /// <returns>Samples, oldest first.</returns>
    public static Sample[] GetHistory()
    {
        Touch();
        lock (Lock)
        {
            return History.ToArray();
        }
    }

    private static void Touch()
    {
        lock (Lock)
        {
            _lastRequest = DateTime.UtcNow;
            if (_timer is null)
            {
                _hasPrevCpu = false;
                _prevProcTime = DateTime.MinValue;
                _prevNetRx = -1;
                Tick(null); // Grundwert sofort, damit der erste Aufruf schon Zahlen hat
                _timer = new Timer(Tick, null, TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1));
            }
        }
    }

    private static void Tick(object? state)
    {
        try
        {
            if (state is not null || _timer is not null)
            {
                lock (Lock)
                {
                    if (DateTime.UtcNow - _lastRequest > IdleTimeout)
                    {
                        _timer?.Dispose();
                        _timer = null;
                        History.Clear();
                        return;
                    }
                }
            }

            var cpu = ReadCpu();
            var (used, total) = ReadRam();
            var (procCpu, procRam) = ReadProcess();
            var gpu = ShowGpuWanted() ? GpuReader.Read() : null;
            var (netDown, netUp) = ReadNetwork();
            if (cpu is null)
            {
                return; // erster Durchlauf: noch kein Vergleichswert
            }

            var sample = new Sample(
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Math.Round(Math.Clamp(cpu.Value, 0, 100), 1),
                used,
                total,
                Math.Round(Math.Clamp(procCpu, 0, 100), 1),
                procRam,
                gpu is null ? -1 : Math.Round(gpu.Usage, 1),
                gpu is null ? 0 : Math.Round(gpu.Video, 1),
                gpu?.MemUsed ?? 0,
                netDown,
                netUp);

            lock (Lock)
            {
                History.AddLast(sample);
                while (History.Count > HistorySize)
                {
                    History.RemoveFirst();
                }
            }
        }
        catch (Exception)
        {
            // Messfehler nie nach außen geben – dann fehlt eben ein Wert.
        }
    }

    // ---------------- Netzwerk ----------------
    // Je Netzwerkkarte wird die Geschwindigkeit gemessen. Gezählt werden die in den Einstellungen
    // gewählten Karten, sonst alle echten (physischen) Karten – virtuelle Adapter (Hyper-V, VirtualBox,
    // VPN, Docker …) würden denselben Verkehr doppelt zählen.
    private static readonly Dictionary<string, (long Rx, long Tx)> PrevNet = new();
    private static readonly string[] VirtualHints =
    {
        "virtual", "vethernet", "hyper-v", "vmware", "virtualbox", "loopback", "tap-", "tap adapter", "wintun", "wireguard",
        "tailscale", "zerotier", "bluetooth", "wsl", "docker", "vpn", "pseudo", "teredo", "isatap", "npcap", "miniport", "kernel debug",
        "filter", "scheduler", "mac layer",
    };

    private static readonly string[] VirtualPrefixes = { "veth", "docker", "br-", "virbr", "lo", "tun", "tap", "wg", "zt", "tailscale", "vmnet", "vboxnet" };

    /// <summary>Gets the network adapters with their last measured speed (Bytes/s).</summary>
    public static NetAdapter[] Adapters { get; private set; } = Array.Empty<NetAdapter>();

    /// <summary>Gets a value indicating whether the entry is only a Windows filter layer of a real card (zählt nie).</summary>
    /// <param name="name">Name.</param>
    /// <param name="description">Description.</param>
    /// <returns>True if filter layer.</returns>
    public static bool IsFilterLayer(string name, string description)
    {
        var t = ((name ?? string.Empty) + " " + (description ?? string.Empty)).ToLowerInvariant();
        return t.Contains("filter", StringComparison.Ordinal) || t.Contains("scheduler", StringComparison.Ordinal) || t.Contains("mac layer", StringComparison.Ordinal);
    }

    /// <summary>Gets a value indicating whether an adapter looks virtual.</summary>
    /// <param name="name">Name.</param>
    /// <param name="description">Description.</param>
    /// <returns>True if virtual.</returns>
    public static bool LooksVirtual(string name, string description)
    {
        var n = (name ?? string.Empty).ToLowerInvariant();
        var d = (description ?? string.Empty).ToLowerInvariant();
        if (VirtualHints.Any(h => n.Contains(h, StringComparison.Ordinal) || d.Contains(h, StringComparison.Ordinal)))
        {
            return true;
        }

        return !OperatingSystem.IsWindows() && VirtualPrefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal));
    }

    private static (long Down, long Up) ReadNetwork()
    {
        try
        {
            var now = DateTime.UtcNow;
            var sec = _prevNetRx >= 0 ? (now - _prevNetTime).TotalSeconds : 0;
            var chosen = Plugin.Instance?.Configuration.NetAdapters ?? new List<string>();
            var list = new List<NetAdapter>();
            long down = 0, up = 0;
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up
                    || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                long rx, tx;
                try
                {
                    var st = ni.GetIPStatistics();
                    rx = st.BytesReceived;
                    tx = st.BytesSent;
                }
                catch (Exception)
                {
                    continue;
                }

                long d = 0, u = 0;
                if (sec > 0.2 && PrevNet.TryGetValue(ni.Id, out var prev))
                {
                    d = (long)Math.Max(0, (rx - prev.Rx) / sec);
                    u = (long)Math.Max(0, (tx - prev.Tx) / sec);
                }

                PrevNet[ni.Id] = (rx, tx);
                if (IsFilterLayer(ni.Name, ni.Description))
                {
                    continue;
                }

                var isVirtual = ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel || LooksVirtual(ni.Name, ni.Description);
                var counted = chosen.Count > 0 ? chosen.Contains(ni.Id, StringComparer.OrdinalIgnoreCase) : !isVirtual;
                list.Add(new NetAdapter(ni.Id, ni.Name, ni.Description, isVirtual, counted, d, u, ni.Speed, rx + tx));
                if (counted)
                {
                    down += d;
                    up += u;
                }
            }

            Adapters = list.ToArray();
            _prevNetRx = 0;
            _prevNetTime = now;
            return (down, up);
        }
        catch (Exception)
        {
            return (0, 0);
        }
    }

    private static bool ShowGpuWanted()
    {
        try
        {
            return Plugin.Instance?.Configuration.ShowGpu ?? true;
        }
        catch (Exception)
        {
            return true;
        }
    }

    // ---------------- CPU ----------------
    private static double? ReadCpu()
    {
        ulong idle, total;
        if (OperatingSystem.IsWindows())
        {
            if (!GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
            {
                return null;
            }

            idle = idleFt;
            total = kernelFt + userFt; // Kernel-Zeit enthält die Leerlaufzeit bereits
        }
        else if (File.Exists("/proc/stat"))
        {
            var line = File.ReadLines("/proc/stat").FirstOrDefault(l => l.StartsWith("cpu ", StringComparison.Ordinal));
            if (line is null)
            {
                return null;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1)
                .Select(p => ulong.Parse(p, CultureInfo.InvariantCulture)).ToArray();
            idle = parts[3] + (parts.Length > 4 ? parts[4] : 0); // idle + iowait
            total = 0;
            for (var i = 0; i < Math.Min(parts.Length, 8); i++)
            {
                total += parts[i];
            }
        }
        else
        {
            return null;
        }

        double? result = null;
        if (_hasPrevCpu && total > _prevTotal)
        {
            var dTotal = (double)(total - _prevTotal);
            var dIdle = (double)(idle - _prevIdle);
            result = (1.0 - (dIdle / dTotal)) * 100.0;
        }

        _prevIdle = idle;
        _prevTotal = total;
        _hasPrevCpu = true;
        return result;
    }

    // ---------------- RAM ----------------
    private static (long Used, long Total) ReadRam()
    {
        if (OperatingSystem.IsWindows())
        {
            var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
            if (GlobalMemoryStatusEx(ref status))
            {
                return ((long)(status.TotalPhys - status.AvailPhys), (long)status.TotalPhys);
            }
        }
        else if (File.Exists("/proc/meminfo"))
        {
            long total = 0, available = 0;
            foreach (var line in File.ReadLines("/proc/meminfo"))
            {
                if (line.StartsWith("MemTotal:", StringComparison.Ordinal))
                {
                    total = ParseKb(line);
                }
                else if (line.StartsWith("MemAvailable:", StringComparison.Ordinal))
                {
                    available = ParseKb(line);
                }
            }

            if (total > 0)
            {
                return (total - available, total);
            }
        }

        var info = GC.GetGCMemoryInfo();
        return (info.MemoryLoadBytes, info.TotalAvailableMemoryBytes);
    }

    private static long ParseKb(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var kb) ? kb * 1024 : 0;
    }

    // ---------------- Jellyfin-Prozess ----------------
    private static (double Cpu, long Ram) ReadProcess()
    {
        using var proc = Process.GetCurrentProcess();
        var now = DateTime.UtcNow;
        var cpuTime = proc.TotalProcessorTime;
        double cpu = 0;
        if (_prevProcTime != DateTime.MinValue)
        {
            var elapsed = (now - _prevProcTime).TotalMilliseconds;
            if (elapsed > 0)
            {
                cpu = (cpuTime - _prevProcCpu).TotalMilliseconds / (elapsed * Cores) * 100.0;
            }
        }

        _prevProcCpu = cpuTime;
        _prevProcTime = now;
        return (cpu, proc.WorkingSet64);
    }

    // ---------------- Windows-API ----------------
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out ulong idleTime, out ulong kernelTime, out ulong userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }
}
