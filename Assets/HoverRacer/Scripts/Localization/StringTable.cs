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
