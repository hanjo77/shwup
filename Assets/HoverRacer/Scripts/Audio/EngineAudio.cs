using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Engine hum of one bike: the "engine" clip loops and its pitch follows speed and throttle
    /// (faster = higher). Turbo pushes it up, a system failure or weapon hit lets it sag.
    /// The player's own engine plays "in the head" (2D), the opponents' in 3D so you hear them coming.
    /// Added to every bike by the <see cref="RaceManager"/>.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class EngineAudio : MonoBehaviour
    {
        [Tooltip("Pitch when standing still")]
        public float idlePitch = 0.6f;
        [Tooltip("Pitch at top speed")]
        public float topPitch = 1.5f;
        [Tooltip("Extra pitch at full throttle (the engine 'pulls')")]
        public float throttlePitch = 0.12f;
        [Tooltip("Extra pitch per Turbo strength (0.35 Turbo x 0.5 = +0.175)")]
        public float turboPitch = 0.5f;
        [Range(0f, 1f)] public float idleVolume = 0.35f;
        [Range(0f, 1f)] public float fullVolume = 0.8f;
        [Tooltip("Opponents are a bit quieter than your own bike")]
        [Range(0f, 1f)] public float opponentVolume = 0.7f;
        [Tooltip("How quickly pitch and volume follow (higher = more direct)")]
        public float response = 4f;

        HoverbikeController bike;
        AudioSource source;
        bool isPlayer;
        float pitch, volume;

        void Start()
        {
            bike = GetComponent<HoverbikeController>();
            AudioClip clip = GameAudio.Clip(GameAudio.Engine);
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
            pitch = idlePitch;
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

            float targetPitch = Mathf.Lerp(idlePitch, topPitch, speed01) + throttle * throttlePitch + bike.BoostFactor * turboPitch;
            if (powerless) targetPitch *= 0.75f; // the engine sags while it has no power
            float targetVolume = Mathf.Lerp(idleVolume, fullVolume, Mathf.Max(speed01, throttle)) * (isPlayer ? 1f : opponentVolume);

            float k = 1f - Mathf.Exp(-response * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            volume = Mathf.Lerp(volume, targetVolume, k);
            source.pitch = pitch;
            source.volume = volume * SoundSettings.EffectsVolume;
        }
    }
}
