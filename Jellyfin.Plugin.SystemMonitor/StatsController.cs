using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Jellyfin.Plugin.SystemMonitor.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.SystemMonitor;

/// <summary>
/// Liefert die aktuellen Messwerte, die Anzeige-Einstellungen, die Übersetzungen
/// und speichert die eigenen Einstellungen jedes Benutzers.
/// </summary>
[ApiController]
[Authorize]
[Route("SystemMonitor")]
public class StatsController : ControllerBase
{
    private static readonly string[] Styles = { "bars", "text", "mini-h", "mini-v", "mini-h-only", "mini-v-only", "icon" };
    private static readonly string[] RamModes = { "both", "percent", "gb" };
    private static readonly string[] DiskModes = { "both", "used", "free" };
    private static readonly string[] ClockModes = { "off", "hm", "hms" };
    private static readonly string[] ClockPositions = { "with", "left", "right" };
    private static readonly string[] ClockFonts = { "server", "sans", "condensed", "mono", "serif" };
    private static readonly Lazy<string> I18nJson = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(typeof(Plugin).Namespace + ".Web.i18n.json");
        if (stream is null)
        {
            return "{}";
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    /// <summary>Gets the translations as JSON (für Anzeige und Einstellungsseite).</summary>
    internal static string Translations => I18nJson.Value;

    /// <summary>
    /// Übersetzungen (10 Sprachen, Deutsch zuerst).
    /// </summary>
    /// <returns>JSON.</returns>
    [HttpGet("I18n")]
    [AllowAnonymous]
    [Produces("application/json")]
    public ContentResult GetI18n()
    {
        Response.Headers.CacheControl = "public, max-age=300";
        return Content(I18nJson.Value, "application/json; charset=utf-8");
    }

    /// <summary>
    /// Aktuelle Werte (und auf Wunsch der Verlauf der letzten 2 Minuten).
    /// </summary>
    /// <param name="history">Verlauf mitliefern.</param>
    /// <returns>Werte und Einstellungen.</returns>
    [HttpGet("Stats")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> GetStats([FromQuery] bool history = false)
    {
        Response.Headers.CacheControl = "no-store";
        var config = Plugin.Instance?.Configuration;
        if (config is null || !config.Enabled || !Plugin.IsActiveCopy)
        {
            return Ok(new { enabled = false, lang = config?.Language ?? "auto" });
        }

        var isAdmin = User.IsInRole("Administrator");
        if (config.AdminsOnly && !isAdmin)
        {
            return Ok(new { enabled = false, lang = config.Language });
        }

        var me = FindPrefs(config, CurrentUserId()) ?? new UserDisplayPrefs();
        var hw = isAdmin || !config.HideHardwareForUsers;
        var s = SystemSampler.Latest();
        var userId = CurrentUserId();
        var diskAllowed = config.ShowDisk && (isAdmin || (config.DiskUsers ?? new()).Any(u => Norm(u) == userId));
        var showDisk = diskAllowed && !me.HideDisk;
        object[]? disks = null;
        if (showDisk)
        {
            var n = 0;
            disks = DiskReader.Selected(config.DiskDrives).Select(d =>
            {
                n++;
                var p = d.Total > 0 ? Math.Round(d.Used * 100.0 / d.Total, 1) : 0;
                var name = hw || OperatingSystem.IsWindows() ? d.Id : "HDD " + n;
                return (object)new { name, label = hw ? d.Label : string.Empty, p, used = hw ? d.Used : 0L, total = hw ? d.Total : 0L };
            }).ToArray();
        }

        var ramP = s is null || s.RamTotal <= 0 ? 0 : Math.Round(s.RamUsed * 100.0 / s.RamTotal, 1);

        var settings = new
        {
            refresh = Math.Clamp(config.RefreshSeconds, 1, 10),
            cpu = config.ShowCpu && !me.HideCpu,
            ram = config.ShowRam && !me.HideRam,
            gpu = config.ShowGpu && !me.HideGpu,
            proc = config.ShowJellyfinProcess && !me.HideProc,
            clock = Pick(me.Clock, config.Clock, ClockModes),
            clockPos = Pick(me.ClockPosition, config.ClockPosition, ClockPositions),
            clockFont = Pick(me.ClockFont, config.ClockFont, ClockFonts),
            clockSize = int.TryParse(me.ClockSize, out var cs) ? Math.Clamp(cs, -6, 24) : Math.Clamp(config.ClockSize, -6, 24),
            netDown = config.ShowNetDown && !me.HideNetDown,
            netUp = config.ShowNetUp && !me.HideNetUp,
            netUnit = config.NetUnit == "mb" ? "mb" : "mbit",
            netMax = Math.Clamp(config.NetMaxMbit, 1, 100000),
            hideAll = me.HideAll,
            ramDisplay = hw ? Pick(me.RamDisplay, config.RamDisplay, RamModes) : "percent",
            position = Pick(me.Position, config.Position, new[] { "left", "right" }),
            style = Pick(me.Style, config.Style, Styles),
            miniValues = config.MiniShowValues,
            autoCompact = config.AutoCompact,
            warn = Math.Clamp(config.WarnPercent, 1, 100),
            crit = Math.Clamp(config.CritPercent, 1, 100),
            popup = me.Popup == "on" || (me.Popup != "off" && config.EnablePopup),
            disk = showDisk,
            diskDisplay = Pick(me.DiskDisplay, config.DiskDisplay, DiskModes),
            diskMenu = config.DiskOnlyInMenu,
        };

        return Ok(new
        {
            enabled = true,
            lang = config.Language,
            hw,
            settings,
            allowed = new { cpu = config.ShowCpu, ram = config.ShowRam, gpu = config.ShowGpu && GpuReader.Available, proc = config.ShowJellyfinProcess, netDown = config.ShowNetDown, netUp = config.ShowNetUp, disk = diskAllowed },
            admin = new { position = config.Position, style = config.Style, ramDisplay = config.RamDisplay, popup = config.EnablePopup, diskDisplay = config.DiskDisplay, clock = config.Clock, clockPos = config.ClockPosition, clockFont = config.ClockFont, clockSize = config.ClockSize },
            me = new { hideAll = me.HideAll, hideCpu = me.HideCpu, hideRam = me.HideRam, hideGpu = me.HideGpu, hideProc = me.HideProc, hideNetDown = me.HideNetDown, hideNetUp = me.HideNetUp, hideDisk = me.HideDisk, position = me.Position, style = me.Style, ramDisplay = me.RamDisplay, diskDisplay = me.DiskDisplay, clock = me.Clock, clockPos = me.ClockPosition, clockFont = me.ClockFont, clockSize = me.ClockSize, popup = me.Popup },
            disks,
            netAdapters = isAdmin ? SystemSampler.Adapters.Select(n => new { id = n.Id, name = n.Name, description = n.Description, isVirtual = n.Virtual, counted = n.Counted, down = n.Down, up = n.Up, link = n.LinkSpeed, total = n.Total }).ToArray() : null,
            allDisks = isAdmin ? DiskReader.All().Select(d => new { id = d.Id, label = d.Label, total = d.Total }).ToArray() : null,
            cores = hw ? SystemSampler.Cores : 0,
            now = s is null ? null : (hw
                ? new { time = s.Time, cpu = s.Cpu, ramP, ramUsed = s.RamUsed, ramTotal = s.RamTotal, procCpu = s.ProcCpu, procRam = s.ProcRam, gpu = s.Gpu, gpuVideo = s.GpuVideo, gpuMem = s.GpuMem, netDown = s.NetDown, netUp = s.NetUp }
                : (object)new { time = s.Time, cpu = s.Cpu, ramP, ramUsed = 0L, ramTotal = 0L, procCpu = s.ProcCpu, procRam = 0L, gpu = s.Gpu, gpuVideo = s.GpuVideo, gpuMem = 0L, netDown = s.NetDown, netUp = s.NetUp }),
            gpuName = hw && GpuReader.Available ? GpuReader.Name : string.Empty,
            history = history ? SystemSampler.GetHistory().Select(h => new[] { h.Cpu, h.RamTotal > 0 ? Math.Round(h.RamUsed * 100.0 / h.RamTotal, 1) : 0, h.Gpu, h.NetDown, h.NetUp }).ToArray() : null,
        });
    }

    /// <summary>
    /// Speichert die eigenen Anzeige-Einstellungen des angemeldeten Benutzers.
    /// </summary>
    /// <param name="prefs">Einstellungen.</param>
    /// <returns>Ergebnis.</returns>
    [HttpPost("MyPrefs")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult SaveMyPrefs([FromBody] UserDisplayPrefs prefs)
    {
        var plugin = Plugin.Instance;
        var config = plugin?.Configuration;
        var userId = CurrentUserId();
        if (plugin is null || config is null || string.IsNullOrEmpty(userId) || prefs is null)
        {
            return BadRequest();
        }

        if (!config.Enabled || (config.AdminsOnly && !User.IsInRole("Administrator")))
        {
            return Forbid();
        }

        lock (config.UserPrefs)
        {
            config.UserPrefs.RemoveAll(p => string.Equals(p.UserId, userId, StringComparison.OrdinalIgnoreCase));
            var clean = new UserDisplayPrefs
            {
                UserId = userId,
                HideAll = prefs.HideAll,
                HideCpu = prefs.HideCpu,
                HideRam = prefs.HideRam,
                HideGpu = prefs.HideGpu,
                HideProc = prefs.HideProc,
                Clock = Valid(prefs.Clock, ClockModes),
                ClockPosition = Valid(prefs.ClockPosition, ClockPositions),
                ClockFont = Valid(prefs.ClockFont, ClockFonts),
                ClockSize = int.TryParse(prefs.ClockSize, out var csz) ? Math.Clamp(csz, -6, 24).ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
                HideNetDown = prefs.HideNetDown,
                HideNetUp = prefs.HideNetUp,
                HideDisk = prefs.HideDisk,
                DiskDisplay = Valid(prefs.DiskDisplay, DiskModes),
                Position = Valid(prefs.Position, new[] { "left", "right" }),
                Style = Valid(prefs.Style, Styles),
                RamDisplay = Valid(prefs.RamDisplay, RamModes),
                Popup = Valid(prefs.Popup, new[] { "on", "off" }),
            };
            var isDefault = !clean.HideAll && !clean.HideCpu && !clean.HideRam && !clean.HideGpu && !clean.HideProc && !clean.HideDisk && !clean.HideNetDown && !clean.HideNetUp
                && clean.DiskDisplay.Length == 0 && clean.Clock.Length == 0 && clean.ClockPosition.Length == 0 && clean.ClockFont.Length == 0 && clean.ClockSize.Length == 0 && clean.Position.Length == 0 && clean.Style.Length == 0 && clean.RamDisplay.Length == 0 && clean.Popup.Length == 0;
            if (!isDefault)
            {
                config.UserPrefs.Add(clean);
            }
        }

        plugin.SaveConfiguration();
        return NoContent();
    }

    private static UserDisplayPrefs? FindPrefs(PluginConfiguration config, string userId)
    {
        if (string.IsNullOrEmpty(userId) || config.UserPrefs is null)
        {
            return null;
        }

        lock (config.UserPrefs)
        {
            return config.UserPrefs.FirstOrDefault(p => string.Equals(p.UserId, userId, StringComparison.OrdinalIgnoreCase));
        }
    }

    private static string Pick(string? user, string admin, string[] allowed)
        => !string.IsNullOrEmpty(user) && allowed.Contains(user) ? user : admin;

    private static string Valid(string? value, string[] allowed)
        => !string.IsNullOrEmpty(value) && allowed.Contains(value) ? value : string.Empty;

    private static string Norm(string? id) => (id ?? string.Empty).Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

    private string CurrentUserId() => Norm(User.Claims.FirstOrDefault(c => c.Type == "Jellyfin-UserId")?.Value);
}
