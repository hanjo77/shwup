using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The soundtrack ("shwup" from a Resources folder). Created automatically when the game starts and kept
    /// across scene loads, so the music runs on from the title screen into the race without restarting.
    /// Volume follows the options menu.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public static MusicPlayer Instance { get; private set; }

        AudioSource source;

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
            source.clip = GameAudio.Clip(GameAudio.Music);
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 0; // never cut the music for effects
            source.playOnAwake = false;
            ApplyVolume();
            if (source.clip != null) source.Play();
            SoundSettings.Changed += ApplyVolume;
        }

        void OnDestroy()
        {
            SoundSettings.Changed -= ApplyVolume;
            if (Instance == this) Instance = null;
        }

        void ApplyVolume()
        {
            if (source != null) source.volume = SoundSettings.MusicVolume;
        }
    }
}
