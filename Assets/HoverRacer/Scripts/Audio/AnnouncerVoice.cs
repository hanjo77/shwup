using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The announcer: says the track name (in the track selection and at the start of a race) and "Bravo!" / "Pfui!"
    /// on the result screen, in the chosen game language.
    /// Recordings live in a Resources folder as <c>Announcer/&lt;language code&gt;/&lt;line&gt;</c>, e.g.
    /// Assets/Resources/Announcer/de/sunset.wav. The line of a track is the middle part of its name key
    /// (track.sunset.name -> "sunset"), so renamed titles keep their files. A missing recording is simply skipped.
    /// Tools/Audio/split_announcer.py cuts one recording per language into these files.
    /// Has its own AudioSource, so a new line cuts off the previous one (no babble when scrolling through tracks).
    /// Volumes and switches are in the Sound Profile (Effects > Announcer).
    /// </summary>
    public class AnnouncerVoice : MonoBehaviour
    {
        public const string Folder = "Announcer";
        public const string Bravo = "bravo";
        public const string Pfui = "pfui";

        static AnnouncerVoice instance;
        AudioSource source;
        string pending;
        float pendingAt;

        /// <summary>
        /// The recording line of a track: the middle part of its name key ("track.sunset.name" -> "sunset"),
        /// or null when the track has no key in that form (e.g. a custom track with only a display name).
        /// </summary>
        public static string LineOf(TrackDefinition track)
        {
            string key = track != null ? track.nameKey : null;
            if (string.IsNullOrEmpty(key)) return null;
            const string prefix = "track.", suffix = ".name";
            if (!key.StartsWith(prefix) || !key.EndsWith(suffix) || key.Length <= prefix.Length + suffix.Length) return null;
            return key.Substring(prefix.Length, key.Length - prefix.Length - suffix.Length);
        }

        /// <summary>Resources path of a line in a language, e.g. "Announcer/de/sunset".</summary>
        public static string ResourcePath(Language language, string line) =>
            string.IsNullOrEmpty(line) ? null : Folder + "/" + Localization.Code(language) + "/" + line;

        /// <summary>The recording of a line in the current language, or null.</summary>
        public static AudioClip Clip(string line)
        {
            string path = ResourcePath(Localization.Current, line);
            return path == null ? null : GameAudio.Clip(path, false);
        }

        /// <summary>Length (s) of a line's recording in the current language, 0 when there is none.</summary>
        public static float Length(string line)
        {
            AudioClip clip = Clip(line);
            return clip != null ? clip.length : 0f;
        }

        /// <summary>Says a line now (cuts off the line before). Returns its length in seconds, 0 when nothing was said.</summary>
        public static float Say(string line)
        {
            AudioClip clip = Clip(line);
            float volume = SoundProfile.Active.effects.announcerVolume;
            if (clip == null || volume <= 0f) return 0f;
            AnnouncerVoice a = Instance;
            a.pending = null;
            a.source.Stop();
            a.source.clip = clip;
            a.source.volume = Mathf.Clamp01(volume) * SoundSettings.EffectsVolume;
            a.source.Play();
            return clip.length;
        }

        /// <summary>Says the track's name now. Returns its length in seconds, 0 when nothing was said.</summary>
        public static float SayTrack(TrackDefinition track) => Say(LineOf(track));

        /// <summary>
        /// Says the track's name after a short pause (Sound Profile: announcerMenuDelay). Calling it again before that
        /// replaces the pending line, so quickly paging through the tracks only says the one you stop on.
        /// </summary>
        public static void SayTrackSoon(TrackDefinition track)
        {
            string line = LineOf(track);
            if (Clip(line) == null) return;
            AnnouncerVoice a = Instance;
            a.source.Stop();
            a.pending = line;
            a.pendingAt = Time.unscaledTime + Mathf.Max(0f, SoundProfile.Active.effects.announcerMenuDelay);
        }

        /// <summary>Stops the current and any pending line.</summary>
        public static void Stop()
        {
            if (instance == null) return;
            instance.pending = null;
            instance.source.Stop();
        }

        static AnnouncerVoice Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("Announcer Voice");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AnnouncerVoice>();
                instance.source = go.AddComponent<AudioSource>();
                instance.source.playOnAwake = false;
                instance.source.spatialBlend = 0f; // "in your head", like the countdown calls
                instance.source.priority = 0;      // never dropped for engine or effect sounds
                return instance;
            }
        }

        void Update()
        {
            if (pending == null || Time.unscaledTime < pendingAt) return;
            string line = pending;
            pending = null;
            Say(line);
        }
    }
}
