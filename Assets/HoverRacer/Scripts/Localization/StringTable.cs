using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// All in-game texts. One row per key, one column per <see cref="Language"/> (same order as the enum).
    /// Unity rich text tags such as &lt;size=20&gt; are allowed. {0} is a placeholder for <see cref="Localization.Format"/>.
    /// </summary>
    public static class StringTable
    {
        //                                      German                                   English
        static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]>
        {
            // ---------- Main menu ----------
            ["menu.start"]        = new[] { "RENNEN STARTEN",                          "START RACE" },
            ["menu.options"]      = new[] { "OPTIONEN",                                "OPTIONS" },
            ["menu.quit"]         = new[] { "BEENDEN",                                 "QUIT" },
            ["menu.hint"]         = new[] { "Mit dem Controller zielen und Trigger drücken  ·  Desktop: Maus",
                                            "Point with a controller and pull the trigger  ·  Desktop: mouse" },

            // ---------- Options ----------
            ["options.title"]     = new[] { "OPTIONEN",                                "OPTIONS" },
            ["options.language"]  = new[] { "SPRACHE",                                 "LANGUAGE" },
            ["options.back"]      = new[] { "ZURÜCK",                                  "BACK" },
            ["options.cadence"]   = new[] { "TRITTFREQUENZ-SENSOR",                    "CADENCE SENSOR" },
            ["options.cadence.on"]  = new[] { "SENSOR: AN",                            "SENSOR: ON" },
            ["options.cadence.off"] = new[] { "SENSOR: AUS",                           "SENSOR: OFF" },
            ["options.cadence.search"] = new[] { "NEU SUCHEN",                         "SEARCH AGAIN" },

            // ---------- Cadence sensor status (options page) ----------
            ["cadence.off"]       = new[] { "Aus  ·  Gas gibst du mit dem rechten Trigger",
                                            "Off  ·  the right trigger is your throttle" },
            ["cadence.unsupported"] = new[] { "Auf diesem Gerät nicht verfügbar (nur Quest)",
                                            "Not available on this device (Quest only)" },
            ["cadence.permission"] = new[] { "Bluetooth-Berechtigung fehlt  ·  Quest-Einstellungen > Apps",
                                            "Bluetooth permission missing  ·  Quest settings > Apps" },
            ["cadence.bluetoothoff"] = new[] { "Bluetooth ist ausgeschaltet",          "Bluetooth is switched off" },
            ["cadence.searching"] = new[] { "Suche …  {0} Bluetooth-Geräte in Reichweite  ·  VZfit schliessen und treten",
                                            "Searching …  {0} Bluetooth devices in range  ·  close VZfit and pedal" },
            ["cadence.unknown"]   = new[] { "{0}: unbekanntes Protokoll  ·  Daten werden aufgezeichnet",
                                            "{0}: unknown protocol  ·  recording its data" },
            ["cadence.devices"]   = new[] { "Gefundene Geräte (auswählen zum Verbinden)", "Devices found (select one to connect)" },
            ["cadence.device.csc"] = new[] { "{0}  ·  Trittfrequenz",                  "{0}  ·  cadence" },
            ["cadence.zero"]      = new[] { "SCHUB AB {0} U/MIN",                      "THRUST FROM {0} RPM" },
            ["cadence.full"]      = new[] { "VOLLGAS BEI {0} U/MIN",                   "FULL THROTTLE AT {0} RPM" },
            ["cadence.connecting"] = new[] { "Verbinde mit {0} …",                     "Connecting to {0} …" },
            ["cadence.connected"] = new[] { "Verbunden: {0}  ·  {1} U/min",            "Connected: {0}  ·  {1} rpm" },

            // ---------- Cockpit HUD (cadence) ----------
            ["hud.cadence"]       = new[] { "{0} U/min",                               "{0} rpm" },

            // ---------- Cockpit HUD ----------
            ["hud.lap"]           = new[] { "Runde {0}",                               "Lap {0}" },
            ["hud.last"]          = new[] { "Letzte",                                  "Last" },
            ["hud.best"]          = new[] { "Beste",                                   "Best" },
            ["hud.hint.vr"]       = new[] { "A: zentrieren   X: zurücksetzen   Menütaste: Hauptmenü",
                                            "A: recenter   X: reset   Menu button: main menu" },
            ["hud.hint.desktop"]  = new[] { "WASD/Pfeile   Leertaste: ducken   R: zurück   Esc: Menü",
                                            "WASD/Arrows   Space: tuck   R: reset   Esc: menu" },
        };

        /// <summary>Text for key and language, or null if the key does not exist.</summary>
        public static string Lookup(string key, Language language)
        {
            if (key == null || !Rows.TryGetValue(key, out string[] row)) return null;
            int i = (int)language;
            return i < row.Length ? row[i] : row[0];
        }

        /// <summary>All keys (used by the EditMode test that checks every row is complete).</summary>
        public static IEnumerable<string> Keys => Rows.Keys;

        /// <summary>Number of translations in a row.</summary>
        public static int ColumnCount(string key) => Rows.TryGetValue(key, out string[] row) ? row.Length : 0;
    }
}
