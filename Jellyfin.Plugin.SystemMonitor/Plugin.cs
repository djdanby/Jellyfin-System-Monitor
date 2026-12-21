using System;
using System.Collections.Generic;
using Jellyfin.Plugin.SystemMonitor.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.SystemMonitor;

/// <summary>
/// Jellyfin System Monitor: zeigt CPU- und RAM-Auslastung des Servers live oben im Kopfbereich von Jellyfin.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Plugin"/> class.
    /// </summary>
    /// <param name="applicationPaths">Application paths.</param>
    /// <param name="xmlSerializer">XML serializer.</param>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
        AppDomain.CurrentDomain.SetData(ActiveKey, typeof(Plugin).Assembly.FullName);
    }

    /// <summary>Gets the current plugin instance.</summary>
    public static Plugin? Instance { get; private set; }

    /// <summary>
    /// Gets a value indicating whether this is the newest loaded copy of the plugin
    /// (falls Jellyfin noch eine ältere Version mitlädt, arbeitet nur die neueste).
    /// </summary>
    internal static bool IsActiveCopy
    {
        get
        {
            // Die zuletzt von Jellyfin gestartete Kopie des Plugins ist die aktive
            // (wichtig, falls nach einem Neustart im laufenden Prozess noch eine andere Version im Speicher liegt).
            var active = AppDomain.CurrentDomain.GetData(ActiveKey) as string;
            return active is null || string.Equals(active, typeof(Plugin).Assembly.FullName, StringComparison.Ordinal);
        }
    }

    private const string ActiveKey = "Jellyfin.Plugin.SystemMonitor.ActiveAssembly";

    /// <inheritdoc />
    public override string Name => "Jellyfin System Monitor";

    /// <inheritdoc />
    public override string Description => "Zeigt die CPU-, RAM- und GPU-Auslastung, Download/Upload sowie die Festplattenbelegung (je Laufwerk C:, D: …: belegt/frei) des Servers live oben im Kopfbereich von Jellyfin (alle 1–10 Sekunden aktualisiert). Auf Wunsch mit kleiner Digitaluhr. Wahlweise mit Balken, nur Zahlen, als platzsparende Mini-Balken (waagerecht/senkrecht, grün → gelb → rot) oder als kleines Tacho-Symbol, das die Werte beim Klick aufklappt. Optional mit Verbrauch von Jellyfin selbst (JLF), Farbwarnung ab einstellbaren Grenzwerten und Verlauf der letzten 2 Minuten per Klick. Wird die Kopfleiste zu voll, verkleinert sich die Anzeige automatisch. Jeder Benutzer kann die Anzeige in seinen Profil-Einstellungen anpassen oder ausblenden. 10 Sprachen. Standardmäßig nur für Administratoren sichtbar; die Festplatten lassen sich einzelnen Benutzern freigeben. Entwickler: RostigerSpieler.";

    /// <inheritdoc />
    public override Guid Id => Guid.Parse("cd0e9f7a-5d97-49b1-bb2e-77a71899f36f");

    /// <inheritdoc />
    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = Name,
                DisplayName = "System Monitor",
                EmbeddedResourcePath = GetType().Namespace + ".Configuration.configPage.html",
                EnableInMainMenu = true,
                MenuIcon = "speed",
            },
        ];
    }
}
