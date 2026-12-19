using System.Text;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The player's name, shown to the others in online races. Asked for on the first start (<see cref="NameEntryPage"/>),
    /// changed later in Options > General. Stored in PlayerPrefs.
    /// Only letters A-Z, digits, space, '-' and '_' (upper case): the game font and every device can show them,
    /// and the on-screen keyboard has exactly these keys.
    /// </summary>
    public static class PlayerName
    {
        const string PrefKey = "hover.playerName";
        public const int MaxLength = 12;

        /// <summary>True once the player has chosen a name.</summary>
        public static bool IsSet => !string.IsNullOrEmpty(Clean(PlayerPrefs.GetString(PrefKey, "")));

        /// <summary>The name, or "PILOT" when none is set yet.</summary>
        public static string Current
        {
            get
            {
                string name = Clean(PlayerPrefs.GetString(PrefKey, ""));
                return string.IsNullOrEmpty(name) ? "PILOT" : name;
            }
            set
            {
                PlayerPrefs.SetString(PrefKey, Clean(value));
                PlayerPrefs.Save();
            }
        }

        /// <summary>True for a character the name may contain (after upper-casing).</summary>
        public static bool IsAllowed(char c) => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == ' ' || c == '-' || c == '_';

        /// <summary>Upper case, only allowed characters, no double or outer spaces, at most <see cref="MaxLength"/>.</summary>
        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(MaxLength);
            foreach (char ch in raw.ToUpperInvariant())
            {
                if (!IsAllowed(ch)) continue;
                if (ch == ' ' && (sb.Length == 0 || sb[sb.Length - 1] == ' ')) continue;
                if (sb.Length >= MaxLength) break;
                sb.Append(ch);
            }
            return sb.ToString().TrimEnd();
        }
    }
}
