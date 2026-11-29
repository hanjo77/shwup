using System;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>Languages the game can show. Add a new entry here and a column in <see cref="StringTable"/>.</summary>
    public enum Language
    {
        German = 0,
        English = 1,
    }

    /// <summary>
    /// Tiny localization system: every on-screen text is looked up by a key (e.g. "menu.start")
    /// in <see cref="StringTable"/>. The chosen language is stored in PlayerPrefs, so it survives restarts.
    /// UI elements listen to <see cref="Changed"/> and refresh themselves when the language switches.
    /// (Unity also has an official Localization package - this is the minimal version of the same idea.)
    /// </summary>
    public static class Localization
    {
        const string PrefKey = "HoverRacer.Language";

        static Language? current;

        /// <summary>Raised after the language has changed.</summary>
        public static event Action Changed;

        public static Language Current
        {
            get
            {
                if (current == null) current = LoadSavedLanguage();
                return current.Value;
            }
            set
            {
                if (current == value) return;
                current = value;
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Text for the key in the current language. Unknown keys are returned as-is, so they stand out.</summary>
        public static string Get(string key) => StringTable.Lookup(key, Current) ?? key;

        /// <summary>Like <see cref="Get"/>, then fills in {0}, {1} ... placeholders.</summary>
        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        /// <summary>The language's own name, e.g. "Deutsch" - always shown in that language.</summary>
        public static string NativeName(Language language) => language switch
        {
            Language.German => "Deutsch",
            Language.English => "English",
            _ => language.ToString()
        };

        static Language LoadSavedLanguage()
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                int saved = PlayerPrefs.GetInt(PrefKey);
                if (Enum.IsDefined(typeof(Language), saved)) return (Language)saved;
            }
            // First start: follow the system language, fall back to English
            return Application.systemLanguage == SystemLanguage.German ? Language.German : Language.English;
        }

        // Static fields survive play mode when "Enter Play Mode Options" skips the domain reload - reset them.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Changed = null;
        }
    }
}
