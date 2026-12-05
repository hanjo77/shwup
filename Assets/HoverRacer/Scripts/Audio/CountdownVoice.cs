using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Plays the calls of the start countdown in the chosen game language.
    /// Recordings live in a Resources folder as <c>Countdown/&lt;language code&gt;/ready</c>, <c>set</c> and <c>go</c>
    /// (e.g. Assets/Resources/Countdown/de/go.wav). Without a recording for the language the countdown beeps instead:
    /// two normal beeps and a high one for "Go". Volumes and beep pitches are in the Sound Profile.
    /// </summary>
    public static class CountdownVoice
    {
        public const string Folder = "Countdown";

        /// <summary>File name (without extension) of a call: "ready", "set" or "go".</summary>
        public static string FileName(CountdownStep step) => step switch
        {
            CountdownStep.Ready => "ready",
            CountdownStep.Set => "set",
            CountdownStep.Go => "go",
            _ => null
        };

        /// <summary>Resources path of a call in a language, e.g. "Countdown/de/go".</summary>
        public static string ResourcePath(Language language, CountdownStep step)
        {
            string file = FileName(step);
            return file == null ? null : Folder + "/" + Localization.Code(language) + "/" + file;
        }

        /// <summary>Loads all three calls of the current language ahead of time, so the first one isn't late.</summary>
        public static void Preload()
        {
            for (var step = CountdownStep.Ready; step <= CountdownStep.Go; step++) Clip(step);
        }

        /// <summary>The recording of a call in the current language, or null.</summary>
        public static AudioClip Clip(CountdownStep step)
        {
            string path = ResourcePath(Localization.Current, step);
            return path == null ? null : GameAudio.Clip(path, false);
        }

        /// <summary>Says (or beeps) the call. "In your head" (2D), like the player's own sounds.</summary>
        public static void Play(CountdownStep step)
        {
            if (step == CountdownStep.None) return;
            SoundProfile profile = SoundProfile.Active;
            EffectSoundSettings s = profile.effects;
            AudioClip voice = Clip(step);
            if (voice != null)
            {
                GameAudio.PlayEffect(voice, s.countdownVoiceVolume, 1f);
                return;
            }
            float pitch = step == CountdownStep.Go ? s.countdownGoPitch : s.countdownBeepPitch;
            GameAudio.PlayEffect(profile.Beep, s.countdownBeepVolume, pitch);
        }
    }
}
