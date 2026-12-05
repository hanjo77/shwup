using System;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Languages the game can show. To add one: append it here (never reorder - the number is saved in PlayerPrefs),
    /// add a column to every row in <see cref="StringTable"/> and its name to <see cref="Localization.NativeName"/>.
    /// </summary>
    public enum Language
    {
        German = 0,
        English = 1,
        French = 2,
        Italian = 3,
        Spanish = 4,
        Japanese = 5,
        Chinese = 6, // simplified
        Korean = 7,
        Russian = 8,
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

        /// <summary>All languages in enum order (for the language dropdown).</summary>
        public static Language[] All => (Language[])Enum.GetValues(typeof(Language));

        /// <summary>The language's own name, e.g. "Deutsch" - always shown in that language.</summary>
        public static string NativeName(Language language) => language switch
        {
            Language.German => "Deutsch",
            Language.English => "English",
            Language.French => "Français",
            Language.Italian => "Italiano",
            Language.Spanish => "Español",
            Language.Japanese => "日本語",
            Language.Chinese => "简体中文",
            Language.Korean => "한국어",
            Language.Russian => "Русский",
            _ => language.ToString()
        };

        /// <summary>Two-letter ISO 639-1 code of the language, e.g. "de" (used for per-language files such as the countdown voice).</summary>
        public static string Code(Language language) => language switch
        {
            Language.German => "de",
            Language.English => "en",
            Language.French => "fr",
            Language.Italian => "it",
            Language.Spanish => "es",
            Language.Japanese => "ja",
            Language.Chinese => "zh",
            Language.Korean => "ko",
            Language.Russian => "ru",
            _ => "en"
        };

        static Language LoadSavedLanguage()
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                int saved = PlayerPrefs.GetInt(PrefKey);
                if (Enum.IsDefined(typeof(Language), saved)) return (Language)saved;
            }
            // First start: follow the system language, fall back to English
            return Application.systemLanguage switch
            {
                SystemLanguage.German => Language.German,
                SystemLanguage.French => Language.French,
                SystemLanguage.Italian => Language.Italian,
                SystemLanguage.Spanish => Language.Spanish,
                SystemLanguage.Japanese => Language.Japanese,
                SystemLanguage.Chinese => Language.Chinese,
                SystemLanguage.ChineseSimplified => Language.Chinese,
                SystemLanguage.ChineseTraditional => Language.Chinese,
                SystemLanguage.Korean => Language.Korean,
                SystemLanguage.Russian => Language.Russian,
                _ => Language.English
            };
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
