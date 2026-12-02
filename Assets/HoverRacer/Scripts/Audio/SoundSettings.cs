using UnityEngine;

namespace HoverRacer
{
    /// <summary>Music and effects volume from the options menu (0..1, in 10 % steps). Stored in PlayerPrefs.</summary>
    public static class SoundSettings
    {
        const string PrefMusic = "HoverRacer.Sound.Music";
        const string PrefEffects = "HoverRacer.Sound.Effects";

        public const float DefaultMusic = 0.6f;
        public const float DefaultEffects = 0.8f;

        /// <summary>Raised when a volume changes, so playing sounds can follow at once.</summary>
        public static event System.Action Changed;

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusic, DefaultMusic));
            set { Save(PrefMusic, value); }
        }

        public static float EffectsVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefEffects, DefaultEffects));
            set { Save(PrefEffects, value); }
        }

        /// <summary>Volume one step (10 %) up or down, rounded so it never drifts to 0.30000001.</summary>
        public static float Step(float volume, int direction) => Mathf.Clamp01(Mathf.Round(volume * 10f + direction) / 10f);

        static void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
