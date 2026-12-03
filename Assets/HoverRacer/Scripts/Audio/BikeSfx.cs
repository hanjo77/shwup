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
    /// Clips, intervals, pitches and volumes come from the <see cref="SoundProfile"/> (one asset for all bikes).
    /// The player's sounds play in 2D; other bikes' in 3D at their position (beeps only for the player).
    /// Added to every bike by the <see cref="RaceManager"/>.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class BikeSfx : MonoBehaviour
    {
        [Tooltip("Own settings for this bike (empty = the game's Sound Profile)")]
        public SoundProfile profileOverride;

        SoundProfile Profile => profileOverride != null ? profileOverride : SoundProfile.Active;
        EffectSoundSettings S => Profile.effects;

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

            AudioClip engineClip = Profile.Engine;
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
            if (autopilotBeep.Tick(dt, autopilot, S.autopilotBeepInterval))
                Beep(S.autopilotBeepVolume, S.autopilotBeepPitch);

            bool incoming = SeekerMissile.IncomingFor(bike) > 0;
            if (missileBeep.Tick(dt, incoming, S.missileWarningInterval))
                Beep(S.missileWarningVolume, S.missileWarningPitch);

            bool low = energy != null && energy.enabled && !energy.IsFailed && energy.Fraction <= S.lowEnergyThreshold;
            if (lowEnergyBeep.Tick(dt, low, S.lowEnergyBeepInterval))
                Beep(S.lowEnergyBeepVolume, S.lowEnergyBeepPitch);
        }

        void UpdateHum(float dt)
        {
            if (hum == null) return;
            bool turbo = items.TurboTimeLeft > 0f;
            bool shield = items.ShieldActive;
            float target = turbo || shield ? 1f : 0f;
            humLevel = Mathf.MoveTowards(humLevel, target, dt / Mathf.Max(0.01f, S.humFade));
            if (turbo) hum.pitch = S.turboHumPitch;           // Turbo wins when both run at once
            else if (shield) hum.pitch = S.shieldHumPitch;

            hum.volume = humLevel * S.humVolume * SoundSettings.EffectsVolume * (isPlayer ? 1f : S.opponentVolume);
            if (humLevel > 0f && !hum.isPlaying) hum.Play();
            else if (humLevel <= 0f && hum.isPlaying) hum.Stop();
        }

        void OnDamaged(float amount, Vector3 point)
        {
            float hard = amount / Mathf.Max(1f, S.loudCrashDamage);
            float variation = Random.Range(0.95f, 1.05f); // the same hit never sounds exactly twice the same
            AudioClip scratch = energy.LastSource == DamageSource.Collision && !energy.LastHitWasBike
                ? Profile.Scratch : null;
            if (scratch != null)
                Play(scratch, Mathf.Lerp(S.wallScratchMinVolume, S.wallScratchMaxVolume, hard), S.wallScratchPitch * variation, point);
            else
                Play(Profile.Jingle, Mathf.Lerp(0.4f, 1f, hard), S.crashPitch * variation, point);
        }
        void OnBlocked(float amount, Vector3 point) => Play(Profile.Jingle, 0.7f, S.shieldBlockPitch, point);
        void OnFailure() => Play(Profile.Jingle, 1f, S.failurePitch, transform.position);
        void OnPicked(ItemDefinition item) => Play(Profile.Jingle, 0.7f, S.pickupPitch, transform.position);
        void OnConverted(ItemDefinition item, float gained) => Play(Profile.Jingle, 0.7f, S.convertPitch, transform.position);

        void OnUsed(ItemDefinition item)
        {
            switch (item.type)
            {
                case ItemType.Missile:
                    AudioClip rocket = Profile.Rocket;
                    if (rocket != null) Play(rocket, S.missileLaunchVolume, S.missileLaunchPitch, transform.position);
                    else Play(Profile.Boom, S.missileLaunchVolume, S.missileLaunchPitch * S.missileFallbackPitch, transform.position);
                    break;
                case ItemType.Shockwave:
                    Play(Profile.Boom, S.shockwaveVolume, S.shockwavePitch, transform.position, S.shockwaveLowPass);
                    break;
                // Turbo and Shield hum while they last (UpdateHum), Autopilot beeps (Update)
            }
        }

        void Beep(float volume, float pitch) => GameAudio.PlayEffect(Profile.Beep, volume, pitch);

        void Play(AudioClip clip, float volume, float pitch, Vector3 position, float lowPassHz = 0f)
        {
            if (isPlayer) GameAudio.PlayEffect(clip, volume, pitch, null, lowPassHz);
            else GameAudio.PlayEffect(clip, volume * S.opponentVolume, pitch, position, lowPassHz);
        }
    }
}
