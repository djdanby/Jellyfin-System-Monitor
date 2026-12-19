using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Jellyfin.Plugin.SystemMonitor;

/// <summary>
/// Ein GPU-Messwert.
/// </summary>
/// <param name="Usage">Gesamtauslastung in Prozent (höchste Auslastung aller Engines, wie im Task-Manager).</param>
/// <param name="Video">Auslastung der Video-Engine (Decode/Encode, wichtig fürs Transcoding) in Prozent.</param>
/// <param name="MemUsed">Belegter Grafikspeicher in Bytes (dediziert + geteilt), 0 wenn unbekannt.</param>
public record GpuSample(double Usage, double Video, long MemUsed);

/// <summary>
/// Liest die GPU-Auslastung.
/// Windows: Leistungsindikatoren „GPU Engine“ (funktioniert mit AMD, Intel und NVIDIA – auch mit der Vega-Grafik im Ryzen 3400G).
/// Linux: amdgpu (/sys/class/drm/card*/device/gpu_busy_percent) oder nvidia-smi.
/// </summary>
public static class GpuReader
{
    private const uint PdhFmtDouble = 0x00000200;
    private const uint PdhFmtLarge = 0x00000400;
    private const uint PdhFmtNoCap100 = 0x00008000;
    private const int PdhMoreData = unchecked((int)0x800007D2);

    private static readonly object Lock = new();
    private static bool _initDone;
    private static bool _available;
    private static string _name = string.Empty;

    // Windows
    private static IntPtr _query;
    private static IntPtr _engineCounter;
    private static IntPtr _dedicatedCounter;
    private static IntPtr _sharedCounter;

    // Linux
    private static string? _amdBusyFile;
    private static string? _amdVramFile;
    private static string? _amdGttFile;

    /// <summary>Gets a value indicating whether eine GPU-Messung möglich ist.</summary>
    public static bool Available
    {
        get
        {
            Init();
            return _available;
        }
    }

    /// <summary>Gets the GPU name (soweit bekannt).</summary>
    public static string Name
    {
        get
        {
            Init();
            return _name;
        }
    }

    /// <summary>Liest einen Messwert (einmal pro Sekunde aufrufen).</summary>
    /// <returns>Messwert oder null.</returns>
    public static GpuSample? Read()
    {
        Init();
        if (!_available)
        {
            return null;
        }

        lock (Lock)
        {
            try
            {
                return OperatingSystem.IsWindows() ? ReadWindows() : ReadLinux();
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    private static void Init()
    {
        lock (Lock)
        {
            if (_initDone)
            {
                return;
            }

            _initDone = true;
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    InitWindows();
                }
                else if (OperatingSystem.IsLinux())
                {
                    InitLinux();
                }
            }
            catch (Exception)
            {
                _available = false;
            }
        }
    }

    // ---------------- Windows ----------------
    private static void InitWindows()
    {
        if (PdhOpenQueryW(null, IntPtr.Zero, out _query) != 0)
        {
            return;
        }

        if (PdhAddEnglishCounterW(_query, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _engineCounter) != 0)
        {
            PdhCloseQuery(_query);
            _query = IntPtr.Zero;
            return;
        }

        PdhAddEnglishCounterW(_query, @"\GPU Adapter Memory(*)\Dedicated Usage", IntPtr.Zero, out _dedicatedCounter);
        PdhAddEnglishCounterW(_query, @"\GPU Adapter Memory(*)\Shared Usage", IntPtr.Zero, out _sharedCounter);
        PdhCollectQueryData(_query); // Grundwert für die Rate
        _available = true;
        _name = ReadWindowsGpuName();
    }

    private static string ReadWindowsGpuName()
    {
        if (!OperatingSystem.IsWindows())
        {
            return string.Empty;
        }

        try
        {
            using var cls = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (cls is null)
            {
                return string.Empty;
            }

            var names = new List<string>();
            foreach (var sub in cls.GetSubKeyNames().Where(n => n.Length == 4 && n.All(char.IsDigit)))
            {
                using var k = cls.OpenSubKey(sub);
                var desc = k?.GetValue("DriverDesc") as string;
                if (!string.IsNullOrWhiteSpace(desc)
                    && !desc.Contains("Basic", StringComparison.OrdinalIgnoreCase)
                    && !desc.Contains("Virtual", StringComparison.OrdinalIgnoreCase)
                    && !desc.Contains("Remote", StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(desc.Trim());
                }
            }

            return string.Join(" + ", names.Distinct());
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    private static GpuSample? ReadWindows()
    {
        if (PdhCollectQueryData(_query) != 0)
        {
            return null;
        }

        // Instanzen heißen z. B. "pid_1234_luid_0x0000_0x0000D2A1_phys_0_eng_0_engtype_3D".
        // Pro Grafikkarte (luid) und Engine-Typ wird summiert, die höchste Summe ist die GPU-Auslastung (wie im Task-Manager).
        var perEngine = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in ReadArray(_engineCounter, PdhFmtDouble | PdhFmtNoCap100))
        {
            var luid = Between(name, "luid_", "_phys");
            var engType = After(name, "engtype_");
            var key = luid + "|" + engType;
            perEngine[key] = (perEngine.TryGetValue(key, out var v) ? v : 0) + value;
        }

        double usage = 0, video = 0;
        foreach (var (key, value) in perEngine)
        {
            usage = Math.Max(usage, value);
            var type = key[(key.IndexOf('|', StringComparison.Ordinal) + 1)..];
            if (type.Contains("video", StringComparison.OrdinalIgnoreCase)
                || type.Contains("codec", StringComparison.OrdinalIgnoreCase)
                || type.Contains("vcn", StringComparison.OrdinalIgnoreCase)
                || type.Contains("encode", StringComparison.OrdinalIgnoreCase)
                || type.Contains("decode", StringComparison.OrdinalIgnoreCase))
            {
                video = Math.Max(video, value);
            }
        }

        long mem = 0;
        if (_dedicatedCounter != IntPtr.Zero)
        {
            mem += (long)ReadArray(_dedicatedCounter, PdhFmtLarge).Sum(x => x.Value);
        }

        if (_sharedCounter != IntPtr.Zero)
        {
            mem += (long)ReadArray(_sharedCounter, PdhFmtLarge).Sum(x => x.Value);
        }

        return new GpuSample(Math.Clamp(usage, 0, 100), Math.Clamp(video, 0, 100), mem);
    }

    private static List<(string Name, double Value)> ReadArray(IntPtr counter, uint format)
    {
        var result = new List<(string, double)>();
        uint size = 0;
        var rc = PdhGetFormattedCounterArrayW(counter, format, ref size, out var count, IntPtr.Zero);
        if (rc != PdhMoreData || size == 0)
        {
            return result;
        }

        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            rc = PdhGetFormattedCounterArrayW(counter, format, ref size, out count, buffer);
            if (rc != 0)
            {
                return result;
            }

            // PDH_FMT_COUNTERVALUE_ITEM_W: Zeiger auf Name, dann CStatus (4) + Ausrichtung (4) + Wert (8).
            var itemSize = IntPtr.Size + 16;
            for (var i = 0; i < count; i++)
            {
                var item = buffer + (i * itemSize);
                var namePtr = Marshal.ReadIntPtr(item);
                var status = Marshal.ReadInt32(item, IntPtr.Size);
                var raw = Marshal.ReadInt64(item, IntPtr.Size + 8);
                if (status != 0 && status != 1)
                {
                    continue; // ungültiger Wert
                }

                var value = (format & PdhFmtLarge) != 0 ? raw : BitConverter.Int64BitsToDouble(raw);
                result.Add((Marshal.PtrToStringUni(namePtr) ?? string.Empty, value));
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        return result;
    }

    private static string Between(string s, string start, string end)
    {
        var a = s.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (a < 0)
        {
            return string.Empty;
        }

        a += start.Length;
        var b = s.IndexOf(end, a, StringComparison.OrdinalIgnoreCase);
        return b < 0 ? s[a..] : s[a..b];
    }

    private static string After(string s, string start)
    {
        var a = s.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        return a < 0 ? string.Empty : s[(a + start.Length)..];
    }

    // ---------------- Linux ----------------
    private static void InitLinux()
    {
        if (Directory.Exists("/sys/class/drm"))
        {
            foreach (var card in Directory.GetDirectories("/sys/class/drm", "card*").OrderBy(x => x, StringComparer.Ordinal))
            {
                var busy = Path.Combine(card, "device", "gpu_busy_percent");
                if (File.Exists(busy))
                {
                    _amdBusyFile = busy;
                    var vram = Path.Combine(card, "device", "mem_info_vram_used");
                    var gtt = Path.Combine(card, "device", "mem_info_gtt_used");
                    _amdVramFile = File.Exists(vram) ? vram : null;
                    _amdGttFile = File.Exists(gtt) ? gtt : null;
                    _available = true;
                    _name = "AMD Radeon (amdgpu)";
                    return;
                }
            }
        }

        var smi = RunNvidiaSmi("--query-gpu=name --format=csv,noheader");
        if (!string.IsNullOrWhiteSpace(smi))
        {
            _available = true;
            _name = smi.Split('\n')[0].Trim();
        }
    }

    private static GpuSample? ReadLinux()
    {
        if (_amdBusyFile is not null)
        {
            var usage = ReadNumber(_amdBusyFile);
            long mem = (long)(ReadNumber(_amdVramFile) + ReadNumber(_amdGttFile));
            return new GpuSample(Math.Clamp(usage, 0, 100), 0, mem);
        }

        var line = RunNvidiaSmi("--query-gpu=utilization.gpu,memory.used --format=csv,noheader,nounits");
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        var parts = line.Split('\n')[0].Split(',');
        var u = double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var uv) ? uv : 0;
        var m = parts.Length > 1 && double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var mv) ? mv * 1048576 : 0;
        return new GpuSample(Math.Clamp(u, 0, 100), 0, (long)m);
    }

    private static double ReadNumber(string? file)
    {
        if (file is null)
        {
            return 0;
        }

        var text = File.ReadAllText(file).Trim();
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }

    private static string? RunNvidiaSmi(string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("nvidia-smi", args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (p is null)
            {
                return null;
            }

            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            return p.ExitCode == 0 ? output : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---------------- PDH (pdh.dll) ----------------
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern int PdhOpenQueryW(string? dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern int PdhAddEnglishCounterW(IntPtr query, string counterPath, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll")]
    private static extern int PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern int PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bufferSize, out uint itemCount, IntPtr itemBuffer);

    [DllImport("pdh.dll")]
    private static extern int PdhCloseQuery(IntPtr query);
}
