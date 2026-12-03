using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Sound effects of one bike, from the events of its energy and extra slot:
    /// <list type="bullet">
    /// <item>Turbo / Shield: the engine clip hums on top while it lasts, pitched up (Turbo) or down (Shield).</item>
    /// <item>Autopilot: a beep every second while it steers.</item>
    /// <item>Missile: "rocket" on launch; a quiet beep while one is coming at you.</item>
    /// <item>Shockwave: "boom", pitched down and muffled.</item>
    /// <item>Low energy: a dimmed beep every second.</item>
    /// <item>Wall collision: "scratch", louder for harder hits.</item>
    /// <item>Pick up, convert, bike-on-bike crash, shield block, system failure: "jingle" at different pitches.</item>
    /// </list>
    /// Intervals, pitches and volumes are all set here in the Inspector.
    /// The player's sounds play in 2D; other bikes' in 3D at their position (beeps only for the player).
    /// Added to every bike by the <see cref="RaceManager"/>.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class BikeSfx : MonoBehaviour
    {
        [Tooltip("Opponents' effects relative to your own")]
        [Range(0f, 1f)] public float opponentVolume = 0.6f;
        [Tooltip("Damage that plays the crash at full volume")]
        public float loudCrashDamage = 25f;

        [Header("Jingle: pitch per event (1 = original)")]
        public float pickupPitch = 1.25f;
        public float convertPitch = 1.5f;
        public float crashPitch = 0.55f;
        public float shieldBlockPitch = 1.8f;
        public float failurePitch = 0.4f;

        [Header("Wall collision")]
        [Tooltip("Volume of the lightest and of a hard (loudCrashDamage) wall hit")]
        [Range(0f, 1f)] public float wallScratchMinVolume = 0.4f;
        [Range(0f, 1f)] public float wallScratchMaxVolume = 1f;
        public float wallScratchPitch = 1f;

        [Header("Turbo and Shield: engine hum on top")]
        public float turboHumPitch = 1.8f;
        public float shieldHumPitch = 0.5f;
        [Range(0f, 1f)] public float humVolume = 0.5f;
        [Tooltip("Seconds to fade the hum in and out")]
        public float humFade = 0.25f;

        [Header("Autopilot: periodic beep")]
        public float autopilotBeepInterval = 1f;
        [Range(0f, 1f)] public float autopilotBeepVolume = 0.6f;
        public float autopilotBeepPitch = 1f;

        [Header("Missile")]
        [Range(0f, 1f)] public float missileLaunchVolume = 1f;
        public float missileLaunchPitch = 1f;
        [Tooltip("Without a rocket file the boom is used, pitched up by this")]
        public float missileFallbackPitch = 1.6f;
        [Tooltip("Beep interval while a missile is coming at you")]
        public float missileWarningInterval = 1f;
        [Range(0f, 1f)] public float missileWarningVolume = 0.3f;
        public float missileWarningPitch = 1.3f;

        [Header("Shockwave")]
        [Range(0f, 1f)] public float shockwaveVolume = 0.9f;
        public float shockwavePitch = 0.6f;
        [Tooltip("Muffles the boom: highs above this frequency are cut (Hz)")]
        public float shockwaveLowPass = 1200f;

        [Header("Low energy: periodic beep")]
        [Tooltip("Beeps below this share of the energy (0.25 = 25 %, where the HUD bar turns red)")]
        [Range(0f, 1f)] public float lowEnergyThreshold = 0.25f;
        public float lowEnergyBeepInterval = 1f;
        [Range(0f, 1f)] public float lowEnergyBeepVolume = 0.25f;
        public float lowEnergyBeepPitch = 0.8f;

        HoverbikeController bike;
        BikeEnergy energy;
        ItemHolder items;
        bool isPlayer;
        AudioSource hum;
        float humLevel;
        BeepPulse autopilotBeep, missileBeep, lowEnergyBeep;

        void Start()
        {
            bike = GetComponent<HoverbikeController>();
            isPlayer = bike.input is BikeInput;
            energy = bike.Energy;
            items = bike.Items;
            if (energy != null)
            {
                energy.Damaged += OnDamaged;
                energy.Blocked += OnBlocked;
                energy.FailureStarted += OnFailure;
            }
            if (items != null)
            {
                items.Picked += OnPicked;
                items.Used += OnUsed;
                items.Converted += OnConverted;
            }

            AudioClip engineClip = GameAudio.Clip(GameAudio.Engine);
            if (engineClip != null && items != null)
            {
                hum = gameObject.AddComponent<AudioSource>();
                hum.clip = engineClip;
                hum.loop = true;
                hum.playOnAwake = false;
                hum.spatialBlend = isPlayer ? 0f : 1f;
                hum.rolloffMode = AudioRolloffMode.Linear;
                hum.minDistance = 6f;
                hum.maxDistance = 90f;
                hum.dopplerLevel = 0f;
                hum.volume = 0f;
            }
        }

        void OnDestroy()
        {
            if (energy != null)
            {
                energy.Damaged -= OnDamaged;
                energy.Blocked -= OnBlocked;
                energy.FailureStarted -= OnFailure;
            }
            if (items != null)
            {
                items.Picked -= OnPicked;
                items.Used -= OnUsed;
                items.Converted -= OnConverted;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateHum(dt);
            if (!isPlayer) return;

            bool autopilot = items != null && items.AutopilotTimeLeft > 0f;
            if (autopilotBeep.Tick(dt, autopilot, autopilotBeepInterval))
                Beep(autopilotBeepVolume, autopilotBeepPitch);

            bool incoming = SeekerMissile.IncomingFor(bike) > 0;
            if (missileBeep.Tick(dt, incoming, missileWarningInterval))
                Beep(missileWarningVolume, missileWarningPitch);

            bool low = energy != null && energy.enabled && !energy.IsFailed && energy.Fraction <= lowEnergyThreshold;
            if (lowEnergyBeep.Tick(dt, low, lowEnergyBeepInterval))
                Beep(lowEnergyBeepVolume, lowEnergyBeepPitch);
        }

        void UpdateHum(float dt)
        {
            if (hum == null) return;
            bool turbo = items.TurboTimeLeft > 0f;
            bool shield = items.ShieldActive;
            float target = turbo || shield ? 1f : 0f;
            humLevel = Mathf.MoveTowards(humLevel, target, dt / Mathf.Max(0.01f, humFade));
            if (turbo) hum.pitch = turboHumPitch;           // Turbo wins when both run at once
            else if (shield) hum.pitch = shieldHumPitch;

            hum.volume = humLevel * humVolume * SoundSettings.EffectsVolume * (isPlayer ? 1f : opponentVolume);
            if (humLevel > 0f && !hum.isPlaying) hum.Play();
            else if (humLevel <= 0f && hum.isPlaying) hum.Stop();
        }

        void OnDamaged(float amount, Vector3 point)
        {
            float hard = amount / Mathf.Max(1f, loudCrashDamage);
            float variation = Random.Range(0.95f, 1.05f); // the same hit never sounds exactly twice the same
            AudioClip scratch = energy.LastSource == DamageSource.Collision && !energy.LastHitWasBike
                ? GameAudio.Clip(GameAudio.Scratch, false) : null;
            if (scratch != null)
                Play(scratch, Mathf.Lerp(wallScratchMinVolume, wallScratchMaxVolume, hard), wallScratchPitch * variation, point);
            else
                Play(GameAudio.Jingle, Mathf.Lerp(0.4f, 1f, hard), crashPitch * variation, point);
        }
        void OnBlocked(float amount, Vector3 point) => Play(GameAudio.Jingle, 0.7f, shieldBlockPitch, point);
        void OnFailure() => Play(GameAudio.Jingle, 1f, failurePitch, transform.position);
        void OnPicked(ItemDefinition item) => Play(GameAudio.Jingle, 0.7f, pickupPitch, transform.position);
        void OnConverted(ItemDefinition item, float gained) => Play(GameAudio.Jingle, 0.7f, convertPitch, transform.position);

        void OnUsed(ItemDefinition item)
        {
            switch (item.type)
            {
                case ItemType.Missile:
                    AudioClip rocket = GameAudio.Clip(GameAudio.Rocket, false);
                    if (rocket != null) Play(rocket, missileLaunchVolume, missileLaunchPitch, transform.position);
                    else Play(GameAudio.Clip(GameAudio.Boom), missileLaunchVolume, missileLaunchPitch * missileFallbackPitch, transform.position);
                    break;
                case ItemType.Shockwave:
                    Play(GameAudio.Clip(GameAudio.Boom), shockwaveVolume, shockwavePitch, transform.position, shockwaveLowPass);
                    break;
                // Turbo and Shield hum while they last (UpdateHum), Autopilot beeps (Update)
            }
        }

        void Beep(float volume, float pitch) => GameAudio.PlayEffect(GameAudio.Beep, volume, pitch);

        void Play(string clip, float volume, float pitch, Vector3 position) => Play(GameAudio.Clip(clip), volume, pitch, position);

        void Play(AudioClip clip, float volume, float pitch, Vector3 position, float lowPassHz = 0f)
        {
            if (isPlayer) GameAudio.PlayEffect(clip, volume, pitch, null, lowPassHz);
            else GameAudio.PlayEffect(clip, volume * opponentVolume, pitch, position, lowPassHz);
        }
    }
}
