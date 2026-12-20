using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.SystemMonitor;

/// <summary>
/// Lokales Plugin-Repository: liefert den Katalog-Eintrag (Entwickler, Repository, Versionen)
/// direkt vom eigenen Jellyfin-Server – unabhängig von GitHub.
/// In Jellyfin eintragen als: http://SERVER:8096/SystemMonitor/Repository/manifest.json
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("SystemMonitor/Repository")]
public class RepositoryController : ControllerBase
{
    /// <summary>Entwicklername.</summary>
    public const string Developer = "RostigerSpieler";

    /// <summary>Startseite des Plugins auf GitHub.</summary>
    public const string ProjectUrl = "https://github.com/djdanby/Jellyfin-System-Monitor";

    /// <summary>Katalog-Eintrag im Format eines Jellyfin-Plugin-Repositorys.</summary>
    /// <returns>manifest.json.</returns>
    [HttpGet("manifest.json")]
    [Produces("application/json")]
    public ActionResult<object> GetManifest()
    {
        // Klick auf „Repository“ auf der Plugin-Seite (Browser) → direkt zur GitHub-Seite statt Manifest-Code.
        // Jellyfin selbst fragt ohne „text/html“ an und bekommt weiter das Manifest.
        var accept = Request.Headers.Accept.ToString();
        if (accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            return Redirect(ProjectUrl);
        }

        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return NotFound();
        }

        var version = typeof(Plugin).Assembly.GetName().Version?.ToString() ?? "1.0.0.0";
        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var zip = BuildPackage(out var md5);

        return Ok(new[]
        {
            new
            {
                guid = plugin.Id.ToString(),
                name = plugin.Name,
                description = plugin.Description,
                overview = "CPU-, RAM-, GPU-Auslastung, Netzwerk und Festplattenbelegung des Servers live im Jellyfin-Kopfbereich",
                owner = Developer,
                category = "General",
                imageUrl = baseUrl + "/SystemMonitor/Repository/logo.png",
                versions = new[]
                {
                    new
                    {
                        version,
                        changelog = "Lokal installierte Version.",
                        targetAbi = "12.4.0.0",
                        sourceUrl = baseUrl + "/SystemMonitor/Repository/package.zip",
                        checksum = zip is null ? string.Empty : md5,
                        timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.0000000Z", System.Globalization.CultureInfo.InvariantCulture),
                    },
                },
            },
        });
    }

    /// <summary>Das installierte Plugin als ZIP (für Installation über dieses Repository).</summary>
    /// <returns>ZIP-Datei.</returns>
    [HttpGet("package.zip")]
    public ActionResult GetPackage()
    {
        var zip = BuildPackage(out _);
        return zip is null ? NotFound() : File(zip, "application/zip", "jellyfin-system-monitor.zip");
    }

    /// <summary>Logo des Plugins.</summary>
    /// <returns>PNG.</returns>
    [HttpGet("logo.png")]
    public ActionResult GetLogo()
    {
        var dir = PluginFolder();
        var file = dir is null ? null : Path.Combine(dir, "logo.png");
        return file is not null && System.IO.File.Exists(file) ? PhysicalFile(file, "image/png") : NotFound();
    }

    private static string? PluginFolder()
        => Path.GetDirectoryName(typeof(Plugin).Assembly.Location);

    private static byte[]? BuildPackage(out string md5)
    {
        md5 = string.Empty;
        try
        {
            var dir = PluginFolder();
            if (dir is null || !Directory.Exists(dir))
            {
                return null;
            }

            using var ms = new MemoryStream();
            using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                foreach (var name in new[] { "Jellyfin.Plugin.SystemMonitor.dll", "meta.json", "logo.png" })
                {
                    var path = Path.Combine(dir, name);
                    if (!System.IO.File.Exists(path))
                    {
                        continue;
                    }

                    var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
                    entry.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
                    using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    using var output = entry.Open();
                    input.CopyTo(output);
                }
            }

            var bytes = ms.ToArray();
            md5 = Convert.ToHexString(MD5.HashData(bytes)).ToLowerInvariant();
            return bytes;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
