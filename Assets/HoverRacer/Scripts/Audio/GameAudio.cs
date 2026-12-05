using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Loads the sound files by name from any Resources folder (e.g. Assets/Resources/engine.wav = "engine")
    /// and plays short effects from a small pool of AudioSources (no new objects per sound).
    /// Missing files only log one warning, so the game also runs without sound.
    /// </summary>
    public static class GameAudio
    {
        public const string Engine = "engine";
        /// <summary>Soundtrack of the title screen (and of the race when there is no race track).</summary>
        public const string Music = "shwup";
        /// <summary>Soundtrack during a race.</summary>
        public const string RaceMusic = "schwup-track";
        public const string Jingle = "jingle";
        public const string Beep = "beep";
        public const string Rocket = "rocket";
        public const string Boom = "boom";
        public const string Scratch = "scratch";

        /// <summary>Every sound file the game looks for (the import rules use this list).</summary>
        public static readonly string[] Effects = { Engine, Jingle, Beep, Rocket, Boom, Scratch };

        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static readonly List<AudioSource> Pool = new List<AudioSource>();
        static Transform poolRoot;
        static int next;
        const int PoolSize = 8;

        /// <summary>The clip with this file name (without extension) from a Resources folder, or null.</summary>
        public static AudioClip Clip(string name) => Clip(name, true);

        /// <summary>Like <see cref="Clip(string)"/>, optionally without the warning (for sounds with a fallback).</summary>
        public static AudioClip Clip(string name, bool warnIfMissing)
        {
            if (Clips.TryGetValue(name, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>(name);
            if (clip == null)
            {
                if (warnIfMissing) Debug.LogWarning($"[HoverRacer] Sound '{name}' not found - put {name}.wav into a Resources folder.");
            }
            else if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            Clips[name] = clip;
            return clip;
        }

        /// <summary>
        /// Plays an effect once. <paramref name="at"/> = null: "in your head" (2D, the player's own bike);
        /// otherwise 3D at that position (other bikes), so you hear where it happens.
        /// Volume is multiplied by the effects volume from the options.
        /// <paramref name="lowPassHz"/> &gt; 0 muffles the sound (cuts the highs above that frequency).
        /// </summary>
        public static void PlayEffect(string name, float volume, float pitch, Vector3? at = null, float lowPassHz = 0f) =>
            PlayEffect(Clip(name), volume, pitch, at, lowPassHz);

        /// <inheritdoc cref="PlayEffect(string, float, float, Vector3?, float)"/>
        public static void PlayEffect(AudioClip clip, float volume, float pitch, Vector3? at = null, float lowPassHz = 0f)
        {
            if (clip == null || volume <= 0f) return;
            AudioSource s = NextSource();
            var filter = s.GetComponent<AudioLowPassFilter>();
            filter.enabled = lowPassHz > 0f;
            if (lowPassHz > 0f) filter.cutoffFrequency = lowPassHz;
            s.transform.position = at ?? Vector3.zero;
            s.spatialBlend = at.HasValue ? 1f : 0f;
            s.pitch = pitch;
            s.volume = Mathf.Clamp01(volume) * SoundSettings.EffectsVolume;
            s.clip = clip;
            s.Play();
        }

        static AudioSource NextSource()
        {
            if (poolRoot == null)
            {
                // Lives across scene loads; the old sources were destroyed with the previous root
                Pool.Clear();
                var root = new GameObject("Effect Sounds");
                Object.DontDestroyOnLoad(root);
                poolRoot = root.transform;
                for (int i = 0; i < PoolSize; i++)
                {
                    var go = new GameObject("Effect " + i);
                    go.transform.SetParent(poolRoot, false);
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.rolloffMode = AudioRolloffMode.Linear;
                    s.minDistance = 5f;
                    s.maxDistance = 120f;
                    s.dopplerLevel = 0f;
                    go.AddComponent<AudioLowPassFilter>().enabled = false;
                    Pool.Add(s);
                }
            }
            // Round robin: the oldest sound is cut first when more than PoolSize play at once
            next = (next + 1) % Pool.Count;
            return Pool[next];
        }
    }
}
