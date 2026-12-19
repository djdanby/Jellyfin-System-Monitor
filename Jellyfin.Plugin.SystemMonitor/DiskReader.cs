using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Jellyfin.Plugin.SystemMonitor;

/// <summary>
/// Ein Laufwerk mit Belegung.
/// </summary>
/// <param name="Id">Kennung (Laufwerksbuchstabe wie "C:" oder Einhängepunkt wie "/mnt/filme").</param>
/// <param name="Label">Name des Laufwerks (falls vorhanden).</param>
/// <param name="Used">Belegter Platz in Bytes.</param>
/// <param name="Total">Gesamtgröße in Bytes.</param>
public record DiskInfo(string Id, string Label, long Used, long Total);

/// <summary>
/// Liest die Festplattenbelegung. Das Ergebnis wird 10 Sekunden zwischengespeichert,
/// weil sich der freie Platz nur langsam ändert.
/// </summary>
public static class DiskReader
{
    private static readonly TimeSpan CacheTime = TimeSpan.FromSeconds(10);
    private static readonly object Lock = new();
    private static readonly HashSet<string> SkipFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "tmpfs", "devtmpfs", "overlay", "squashfs", "proc", "sysfs", "cgroup", "cgroup2", "devpts", "mqueue",
        "debugfs", "tracefs", "securityfs", "pstore", "autofs", "fusectl", "configfs", "bpf", "nsfs", "ramfs", "efivarfs", "hugetlbfs",
    };

    private static DiskInfo[] _cache = Array.Empty<DiskInfo>();
    private static DateTime _cacheTime = DateTime.MinValue;

    /// <summary>Gets all fixed drives with their usage.</summary>
    /// <returns>Laufwerke.</returns>
    public static DiskInfo[] All()
    {
        lock (Lock)
        {
            if (DateTime.UtcNow - _cacheTime < CacheTime)
            {
                return _cache;
            }
        }

        var list = new List<DiskInfo>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady || (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Network) || d.TotalSize < 1073741824)
                    {
                        continue;
                    }

                    if (!OperatingSystem.IsWindows())
                    {
                        if (SkipFormats.Contains(d.DriveFormat) || d.Name.StartsWith("/proc", StringComparison.Ordinal)
                            || d.Name.StartsWith("/sys", StringComparison.Ordinal) || d.Name.StartsWith("/dev", StringComparison.Ordinal)
                            || d.Name.StartsWith("/run", StringComparison.Ordinal) || d.Name.StartsWith("/snap", StringComparison.Ordinal)
                            || d.Name.StartsWith("/boot", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        // Dasselbe Dateisystem mehrfach eingehängt (z. B. Docker-Bind-Mounts) nur einmal zählen
                        var key = d.TotalSize + "/" + d.TotalFreeSpace;
                        if (!seen.Add(key))
                        {
                            continue;
                        }
                    }

                    var id = OperatingSystem.IsWindows() ? d.Name.TrimEnd('\\', '/') : d.Name;
                    string label;
                    try
                    {
                        label = d.VolumeLabel ?? string.Empty;
                    }
                    catch (Exception)
                    {
                        label = string.Empty;
                    }

                    // Buchstabe steht oft schon im Namen („Daten D:“) – nicht doppelt anzeigen
                    if (OperatingSystem.IsWindows() && label.EndsWith(id, StringComparison.OrdinalIgnoreCase))
                    {
                        label = label[..^id.Length].TrimEnd(' ', '-', ':');
                    }

                    if (label == id)
                    {
                        label = string.Empty;
                    }

                    list.Add(new DiskInfo(id, label, d.TotalSize - d.TotalFreeSpace, d.TotalSize));
                }
                catch (Exception)
                {
                    // Laufwerk nicht lesbar – überspringen
                }
            }
        }
        catch (Exception)
        {
            // keine Laufwerke lesbar
        }

        var result = list.OrderBy(x => x.Id, StringComparer.OrdinalIgnoreCase).ToArray();
        lock (Lock)
        {
            _cache = result;
            _cacheTime = DateTime.UtcNow;
        }

        return result;
    }

    /// <summary>Gets the drives chosen in the settings (leer = alle).</summary>
    /// <param name="chosen">Gewählte Kennungen.</param>
    /// <returns>Laufwerke.</returns>
    public static DiskInfo[] Selected(IList<string>? chosen)
    {
        var all = All();
        if (chosen is null || chosen.Count == 0)
        {
            return all;
        }

        var pick = all.Where(d => chosen.Contains(d.Id, StringComparer.OrdinalIgnoreCase)).ToArray();
        return pick.Length > 0 ? pick : all;
    }
}
