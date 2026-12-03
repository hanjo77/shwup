using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// <summary>
    /// The soundtrack. Created automatically when the game starts and kept across scene loads.
    /// The title screen plays "shwup", a race scene (one with a <see cref="RaceManager"/>) plays "schwup-track";
    /// when the scene changes the music fades over. If the race track is missing, "shwup" simply runs on.
    /// Volume follows the options menu.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public static MusicPlayer Instance { get; private set; }

        [Tooltip("Seconds to fade out the old and fade in the new track when the scene changes")]
        public float fadeTime = 0.8f;

        AudioSource source;
        float fade = 1f;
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
            source.clip = ClipForScene();
            ApplyVolume();
            if (source.clip != null) source.Play();
        }

        void OnDestroy()
        {
            SoundSettings.Changed -= ApplyVolume;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AudioClip wanted = ClipForScene();
            if (wanted == source.clip && source.isPlaying) return; // same track: keep playing without a break
            if (switching != null) StopCoroutine(switching);
            switching = StartCoroutine(SwitchTo(wanted));
        }

        static AudioClip ClipForScene()
        {
            bool race = FindAnyObjectByType<RaceManager>() != null;
            AudioClip clip = race ? GameAudio.Clip(GameAudio.RaceMusic) : null;
            return clip != null ? clip : GameAudio.Clip(GameAudio.Music);
        }

        IEnumerator SwitchTo(AudioClip clip)
        {
            if (source.isPlaying)
                for (; fade > 0f; fade -= Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime)) { ApplyVolume(); yield return null; }
            fade = 0f;
            source.Stop();
            source.clip = clip;
            if (clip == null) yield break;
            source.Play();
            for (; fade < 1f; fade += Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime)) { ApplyVolume(); yield return null; }
            fade = 1f;
            ApplyVolume();
            switching = null;
        }

        void ApplyVolume()
        {
            if (source != null) source.volume = SoundSettings.MusicVolume * Mathf.Clamp01(fade);
        }
    }
}
