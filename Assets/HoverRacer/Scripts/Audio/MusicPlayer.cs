using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// <summary>
    /// The soundtrack. Created automatically when the game starts and kept across scene loads.
    /// Which track plays: a <see cref="SceneMusic"/> component in the scene, otherwise the <see cref="SoundProfile"/>'s
    /// menu music (title screen) or race music (scenes with a <see cref="RaceManager"/>). When the scene changes
    /// the music fades over; the same track keeps playing without a break. Volume follows the options menu.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public static MusicPlayer Instance { get; private set; }

        /// <summary>
        /// Share of the music volume to fade to (1 = normal). The race sets it lower during the start countdown,
        /// so the calls stand out; the music follows smoothly over <see cref="DuckFadeSeconds"/>.
        /// </summary>
        public static float DuckTarget { get; set; } = 1f;
        const float DuckFadeSeconds = 0.4f;
        float duck = 1f;

        AudioSource source;
        float fade = 1f;
        float trackVolume = 1f;
        Coroutine switching;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreateOnStart()
        {
            if (Instance != null) return;
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicPlayer>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 0; // never cut the music for effects
            source.playOnAwake = false;
            SoundSettings.Changed += ApplyVolume;
            SceneManager.sceneLoaded += OnSceneLoaded;
            // Created after the first scene has loaded, so choose for it right away (no fade at game start)
            source.clip = ClipForScene(out trackVolume);
            ApplyVolume();
            if (source.clip != null) source.Play();
        }

        void OnDestroy()
        {
            SoundSettings.Changed -= ApplyVolume;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            float target = Mathf.Clamp01(DuckTarget);
            if (Mathf.Approximately(duck, target)) return;
            duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime / DuckFadeSeconds);
            ApplyVolume();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Test drive: the title / options music simply goes on (Hanjo's wish), the track's music is ignored
            if (TestDriveMode.Active && source.clip != null && source.isPlaying) return;
            AudioClip wanted = ClipForScene(out float wantedVolume);
            if (wanted == source.clip && source.isPlaying)
            {
                trackVolume = wantedVolume; // same track: keep playing without a break
                ApplyVolume();
                return;
            }
            if (switching != null) StopCoroutine(switching);
            switching = StartCoroutine(SwitchTo(wanted, wantedVolume));
        }

        static AudioClip ClipForScene(out float volume)
        {
            volume = 1f;
            SceneMusic sceneMusic = FindAnyObjectByType<SceneMusic>();
            if (sceneMusic != null && sceneMusic.music != null)
            {
                volume = sceneMusic.volume;
                return sceneMusic.music;
            }
            SoundProfile profile = SoundProfile.Active;
            bool race = FindAnyObjectByType<RaceManager>() != null;
            AudioClip clip = race ? profile.RaceMusic : null;
            return clip != null ? clip : profile.MenuMusic;
        }

        static float FadeTime => Mathf.Max(0.01f, SoundProfile.Active.musicFade);

        IEnumerator SwitchTo(AudioClip clip, float volume)
        {
            if (source.isPlaying)
                for (; fade > 0f; fade -= Time.unscaledDeltaTime / FadeTime) { ApplyVolume(); yield return null; }
            fade = 0f;
            source.Stop();
            source.clip = clip;
            trackVolume = volume;
            if (clip == null) { switching = null; yield break; }
            source.Play();
            for (; fade < 1f; fade += Time.unscaledDeltaTime / FadeTime) { ApplyVolume(); yield return null; }
            fade = 1f;
            ApplyVolume();
            switching = null;
        }

        void ApplyVolume()
        {
            if (source != null) source.volume = SoundSettings.MusicVolume * trackVolume * Mathf.Clamp01(fade) * duck;
        }
    }
}
