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
        public const string Music = "shwup";
        public const string Jingle = "jingle";

        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static readonly List<AudioSource> Pool = new List<AudioSource>();
        static Transform poolRoot;
        static int next;
        const int PoolSize = 8;

        /// <summary>The clip with this file name (without extension) from a Resources folder, or null.</summary>
        public static AudioClip Clip(string name)
        {
            if (Clips.TryGetValue(name, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>(name);
            if (clip == null) Debug.LogWarning($"[HoverRacer] Sound '{name}' not found - put {name}.wav into a Resources folder.");
            else if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            Clips[name] = clip;
            return clip;
        }

        /// <summary>
        /// Plays an effect once. <paramref name="at"/> = null: "in your head" (2D, the player's own bike);
        /// otherwise 3D at that position (other bikes), so you hear where it happens.
        /// Volume is multiplied by the effects volume from the options.
        /// </summary>
        public static void PlayEffect(string name, float volume, float pitch, Vector3? at = null)
        {
            AudioClip clip = Clip(name);
            if (clip == null || volume <= 0f) return;
            AudioSource s = NextSource();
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
                    Pool.Add(s);
                }
            }
            // Round robin: the oldest sound is cut first when more than PoolSize play at once
            next = (next + 1) % Pool.Count;
            return Pool[next];
        }
    }
}
