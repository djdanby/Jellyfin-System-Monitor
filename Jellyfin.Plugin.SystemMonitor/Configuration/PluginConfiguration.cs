using System.Collections.Generic;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.SystemMonitor.Configuration;

/// <summary>
/// Einstellungen von Jellyfin System Monitor.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets a value indicating whether die Anzeige oben im Kopfbereich aktiv ist.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether nur Administratoren die Anzeige sehen.</summary>
    public bool AdminsOnly { get; set; } = true;

    /// <summary>Gets or sets the refresh interval in seconds (1 bis 10).</summary>
    public int RefreshSeconds { get; set; } = 2;

    /// <summary>Gets or sets a value indicating whether die CPU-Auslastung angezeigt wird.</summary>
    public bool ShowCpu { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether die RAM-Auslastung angezeigt wird.</summary>
    public bool ShowRam { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether die GPU-Auslastung angezeigt wird (falls messbar).</summary>
    public bool ShowGpu { get; set; } = true;

    /// <summary>Gets or sets how RAM is shown: "percent", "gb" or "both".</summary>
    public string RamDisplay { get; set; } = "both";

    /// <summary>Gets or sets the position in the header: "right" or "left".</summary>
    public string Position { get; set; } = "right";

    /// <summary>
    /// Gets or sets the style: "bars" (mit Balken), "text" (nur Zahlen),
    /// "mini-h" (Mini-Balken waagerecht), "mini-v" (Mini-Balken senkrecht),
    /// "mini-h-only" / "mini-v-only" (Mini-Balken ohne Prozentzahl).
    /// </summary>
    public string Style { get; set; } = "icon";

    /// <summary>Gets or sets a value indicating whether die Anzeige bei Platzmangel automatisch auf Mini-Balken umschaltet.</summary>
    public bool AutoCompact { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether bei Mini-Balken zusätzlich die Prozentzahl daneben steht.</summary>
    public bool MiniShowValues { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether zusätzlich der Verbrauch von Jellyfin selbst angezeigt wird.</summary>
    public bool ShowJellyfinProcess { get; set; }

    /// <summary>Gets or sets the percentage from which the value turns yellow.</summary>
    public int WarnPercent { get; set; } = 70;

    /// <summary>Gets or sets the percentage from which the value turns red.</summary>
    public int CritPercent { get; set; } = 90;

    /// <summary>Gets or sets the language: "auto" (Jellyfin-Sprache des Benutzers) or de, en, es, fr, it, nl, pl, pt, ru, tr.</summary>
    public string Language { get; set; } = "auto";

    /// <summary>Gets or sets a value indicating whether normale Benutzer nur Prozentwerte bekommen (keine Hardware-Details).</summary>
    public bool HideHardwareForUsers { get; set; } = true;

    /// <summary>Gets or sets the per-user display settings.</summary>
    public List<UserDisplayPrefs> UserPrefs { get; set; } = new();

    /// <summary>Gets or sets a value indicating whether ein Klick den Verlauf (letzte 2 Minuten) öffnet.</summary>
    public bool EnablePopup { get; set; } = true;

    /// <summary>Gets or sets the clock: "off", "hm" (Stunden:Minuten) or "hms" (mit Sekunden).</summary>
    public string Clock { get; set; } = "off";

    /// <summary>Gets or sets where the clock sits: "with" (in der Anzeige), "left" or "right" (eigenständig in der Kopfleiste).</summary>
    public string ClockPosition { get; set; } = "with";

    /// <summary>Gets or sets the clock font: "server" (wie der Servername), "sans", "condensed", "mono" or "serif".</summary>
    public string ClockFont { get; set; } = "server";

    /// <summary>Gets or sets how many pixels the clock is larger (or smaller) than the server name (-6 bis +24).</summary>
    public int ClockSize { get; set; }

    /// <summary>Gets or sets a value indicating whether der Download angezeigt wird.</summary>
    public bool ShowNetDown { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether der Upload angezeigt wird.</summary>
    public bool ShowNetUp { get; set; } = true;

    /// <summary>Gets or sets the network adapters that are counted (leer = alle echten Karten, ohne virtuelle).</summary>
    public List<string> NetAdapters { get; set; } = new();

    /// <summary>Gets or sets the network unit: "mbit" (Mbit/s) or "mb" (MB/s).</summary>
    public string NetUnit { get; set; } = "mbit";

    /// <summary>Gets or sets the speed of the internet line in Mbit/s (voller Balken = 100 %).</summary>
    public int NetMaxMbit { get; set; } = 1000;

    /// <summary>Gets or sets a value indicating whether die Festplattenbelegung angezeigt wird.</summary>
    public bool ShowDisk { get; set; } = true;

    /// <summary>Gets or sets how disks are shown: "both" (belegt + frei), "used" (belegt) or "free" (frei).</summary>
    public string DiskDisplay { get; set; } = "both";

    /// <summary>Gets or sets a value indicating whether die Festplatten nur im Klappmenü stehen (nicht oben in der Leiste).</summary>
    public bool DiskOnlyInMenu { get; set; } = true;

    /// <summary>Gets or sets the chosen drives (leer = alle Laufwerke).</summary>
    public List<string> DiskDrives { get; set; } = new();

    /// <summary>Gets or sets the users (ohne Administratorrechte) who may also see the disks. Administratoren sehen sie immer.</summary>
    public List<string> DiskUsers { get; set; } = new();
}

/// <summary>
/// Eigene Anzeige-Einstellungen eines Benutzers (Profil → Einstellungen → System-Anzeige).
/// Leerer Text = wie vom Administrator eingestellt.
/// </summary>
public class UserDisplayPrefs
{
    /// <summary>Gets or sets the user id (ohne Bindestriche).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether die Anzeige für diesen Benutzer ganz ausgeblendet ist.</summary>
    public bool HideAll { get; set; }

    /// <summary>Gets or sets a value indicating whether CPU ausgeblendet ist.</summary>
    public bool HideCpu { get; set; }

    /// <summary>Gets or sets a value indicating whether RAM ausgeblendet ist.</summary>
    public bool HideRam { get; set; }

    /// <summary>Gets or sets a value indicating whether GPU ausgeblendet ist.</summary>
    public bool HideGpu { get; set; }

    /// <summary>Gets or sets a value indicating whether JLF ausgeblendet ist.</summary>
    public bool HideProc { get; set; }

    /// <summary>Gets or sets the clock ("" = Standard, "off", "hm", "hms").</summary>
    public string Clock { get; set; } = string.Empty;

    /// <summary>Gets or sets the clock position ("" = Standard, "with", "left", "right").</summary>
    public string ClockPosition { get; set; } = string.Empty;

    /// <summary>Gets or sets the clock font ("" = Standard).</summary>
    public string ClockFont { get; set; } = string.Empty;

    /// <summary>Gets or sets the clock size offset in pixels ("" = Standard).</summary>
    public string ClockSize { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether der Download ausgeblendet ist.</summary>
    public bool HideNetDown { get; set; }

    /// <summary>Gets or sets a value indicating whether der Upload ausgeblendet ist.</summary>
    public bool HideNetUp { get; set; }

    /// <summary>Gets or sets a value indicating whether die Festplatten ausgeblendet sind.</summary>
    public bool HideDisk { get; set; }

    /// <summary>Gets or sets the disk display ("" = Standard, "both", "used", "free").</summary>
    public string DiskDisplay { get; set; } = string.Empty;

    /// <summary>Gets or sets the position ("" = Standard, "left", "right").</summary>
    public string Position { get; set; } = string.Empty;

    /// <summary>Gets or sets the style ("" = Standard).</summary>
    public string Style { get; set; } = string.Empty;

    /// <summary>Gets or sets the RAM display ("" = Standard).</summary>
    public string RamDisplay { get; set; } = string.Empty;

    /// <summary>Gets or sets the popup setting ("" = Standard, "on", "off").</summary>
    public string Popup { get; set; } = string.Empty;
}
