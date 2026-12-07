using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Engine hum of one bike: the "engine" clip loops and its pitch follows speed and throttle
    /// (faster = higher). Turbo pushes it up, a system failure or weapon hit lets it sag.
    /// The player's own engine plays "in the head" (2D), the opponents' in 3D so you hear them coming.
    /// Clip and curve come from the <see cref="SoundProfile"/>. Added to every bike by the <see cref="RaceManager"/>.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class EngineAudio : MonoBehaviour
    {
        [Tooltip("Own settings for this bike (empty = the game's Sound Profile)")]
        public SoundProfile profileOverride;

        /// <summary>
        /// Share of the engine volume all bikes fade to (1 = normal). The race lowers it once you cross
        /// the finish line (honour lap) so the music comes through; every engine follows over <see cref="DuckFadeSeconds"/>.
        /// </summary>
        public static float DuckTarget { get; set; } = 1f;
        /// <summary>Fade time for <see cref="DuckTarget"/> changes (0 = instant).</summary>
        public static float DuckFadeSeconds { get; set; } = 2f;

        SoundProfile Profile => profileOverride != null ? profileOverride : SoundProfile.Active;
        EngineSoundSettings S => Profile.engineSound;

        HoverbikeController bike;
        AudioSource source;
        bool isPlayer;
        float pitch, volume, duck = 1f;

        void Start()
        {
            bike = GetComponent<HoverbikeController>();
            AudioClip clip = Profile.Engine;
            if (clip == null) { enabled = false; return; }
            isPlayer = bike.input is BikeInput;

            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = isPlayer ? 0f : 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = 90f;
            source.dopplerLevel = isPlayer ? 0f : 0.4f; // a little "neeeoowww" when an opponent passes
            pitch = S.idlePitch;
            source.pitch = pitch;
            // Start at a random point so several bikes don't hum in lockstep
            source.time = Random.value * Mathf.Max(0f, clip.length - 0.1f);
            source.Play();
        }

        void Update()
        {
            if (source == null || bike == null || bike.Profile == null) return;
            float speed01 = Mathf.Clamp01(bike.Speed / Mathf.Max(1f, bike.Profile.maxSpeed));
            BikeControls c = bike.input;
            bool powerless = (bike.Energy != null && bike.Energy.IsFailed) || bike.ThrustCutTimeLeft > 0f || (c != null && c.Coasting);
            float throttle = c != null && !powerless ? c.Throttle : 0f;

            float targetPitch = Mathf.Lerp(S.idlePitch, S.topPitch, speed01) + throttle * S.throttlePitch + bike.BoostFactor * S.turboPitch;
            if (powerless) targetPitch *= 0.75f; // the engine sags while it has no power
            float targetVolume = Mathf.Lerp(S.idleVolume, S.fullVolume, Mathf.Max(speed01, throttle)) * (isPlayer ? 1f : S.opponentVolume);

            float k = 1f - Mathf.Exp(-S.response * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            volume = Mathf.Lerp(volume, targetVolume, k);
            source.pitch = pitch;
            float duckTarget = Mathf.Clamp01(DuckTarget);
            duck = DuckFadeSeconds <= 0f ? duckTarget : Mathf.MoveTowards(duck, duckTarget, Time.deltaTime / DuckFadeSeconds);
            source.volume = volume * duck * SoundSettings.EffectsVolume;
        }
    }
}
