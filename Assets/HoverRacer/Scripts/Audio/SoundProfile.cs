using System;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// All sounds of the game in one place: which file plays for what, and how (pitch, volume, beep intervals).
    /// The game uses <c>Resources/SoundProfile</c>; without that asset it runs on the built-in defaults.
    /// An empty clip slot falls back to the file of the same name in a Resources folder (e.g. "beep").
    /// Open (or create) it with HoverRacer > Sound Profile.
    /// A scene can still pick its own background music with a <see cref="SceneMusic"/> component.
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Sound Profile", fileName = "SoundProfile")]
    public class SoundProfile : ScriptableObject
    {
        public const string ResourcePath = "SoundProfile";

        [Header("Music (a SceneMusic component in a scene wins)")]
        [Tooltip("Title screen")]
        public AudioClip menuMusic;
        [Tooltip("During a race (empty = menu music runs on)")]
        public AudioClip raceMusic;
        [Tooltip("Seconds to fade from one track to the next when the scene changes")]
        public float musicFade = 0.8f;

        [Header("Effect clips (empty = file of that name in Resources)")]
        public AudioClip engine;
        public AudioClip jingle;
        public AudioClip beep;
        [Tooltip("Missile launch (empty and no file = boom, pitched up)")]
        public AudioClip rocket;
        public AudioClip boom;
        [Tooltip("Wall collisions (empty and no file = jingle)")]
        public AudioClip scratch;

        [Header("How they play")]
        public EngineSoundSettings engineSound = new EngineSoundSettings();
        public EffectSoundSettings effects = new EffectSoundSettings();

        public AudioClip MenuMusic => Pick(menuMusic, GameAudio.Music, true);
        public AudioClip RaceMusic => raceMusic != null ? raceMusic : GameAudio.Clip(GameAudio.RaceMusic, false);
        public AudioClip Engine => Pick(engine, GameAudio.Engine, true);
        public AudioClip Jingle => Pick(jingle, GameAudio.Jingle, true);
        public AudioClip Beep => Pick(beep, GameAudio.Beep, true);
        public AudioClip Rocket => Pick(rocket, GameAudio.Rocket, false);
        public AudioClip Boom => Pick(boom, GameAudio.Boom, true);
        public AudioClip Scratch => Pick(scratch, GameAudio.Scratch, false);

        static AudioClip Pick(AudioClip assigned, string fileName, bool warnIfMissing) =>
            assigned != null ? assigned : GameAudio.Clip(fileName, warnIfMissing);

        static SoundProfile active;

        /// <summary>The profile in use: Resources/SoundProfile, or the built-in defaults.</summary>
        public static SoundProfile Active
        {
            get
            {
                if (active == null) active = Resources.Load<SoundProfile>(ResourcePath);
                if (active == null)
                {
                    active = CreateInstance<SoundProfile>();
                    active.name = "Default Sound Profile";
                }
                return active;
            }
        }
    }

    /// <summary>How the engine loop follows the bike.</summary>
    [Serializable]
    public class EngineSoundSettings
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

        [Header("Honour lap")]
        [Tooltip("How much quieter all engines get once you cross the finish line (your honour lap, or rolling out), " +
                 "so the track music comes through. " +
                 "(0.5 = half volume, 0 = no change, 1 = silent)")]
        [Range(0f, 1f)] public float honourLapDuck = 0.5f;
        [Tooltip("Seconds the engines take to fade down after the finish")]
        [Min(0f)] public float honourLapFadeSeconds = 2f;
    }

    /// <summary>Pitch, volume and timing of every effect.</summary>
    [Serializable]
    public class EffectSoundSettings
    {
        [Tooltip("Opponents' effects relative to your own")]
        [Range(0f, 1f)] public float opponentVolume = 0.6f;
        [Tooltip("Damage that plays a crash at full volume")]
        public float loudCrashDamage = 25f;

        [Header("Jingle: pitch per event (1 = original)")]
        public float pickupPitch = 1.25f;
        public float convertPitch = 1.5f;
        [Tooltip("Bike-on-bike crash")]
        public float crashPitch = 0.55f;
        public float shieldBlockPitch = 1.8f;
        public float failurePitch = 0.4f;
        [Tooltip("Menu buttons")]
        public float menuClickPitch = 1f;

        [Header("Wall collision (scratch)")]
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
        [Tooltip("Without a rocket clip the boom is used, pitched up by this")]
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

        [Header("Start countdown")]
        [Tooltip("Volume of the recorded calls (Resources/Countdown/<language>/ready, set, go)")]
        [Range(0f, 1f)] public float countdownVoiceVolume = 1f;
        [Tooltip("Music volume during the countdown, as a share of the normal volume (0.35 = 35 %), so the calls stand out. " +
                 "The music comes back up when \"Go\" has faded. 1 = no change")]
        [Range(0f, 1f)] public float countdownMusicVolume = 0.35f;
        [Tooltip("Without a recording for the chosen language the countdown beeps instead")]
        [Range(0f, 1f)] public float countdownBeepVolume = 0.8f;
        [Tooltip("Beep pitch for 'Ready' and 'Set'")]
        public float countdownBeepPitch = 1f;
        [Tooltip("Beep pitch for 'Go' (higher = the classic start signal)")]
        public float countdownGoPitch = 2f;

        [Header("Announcer (track name, Bravo / Pfui)")]
        [Tooltip("Volume of the announcer recordings (Resources/Announcer/<language>/<line>)")]
        [Range(0f, 1f)] public float announcerVolume = 1f;
        [Tooltip("Say the track name at the start of a race (VR: the countdown waits until it is said)")]
        public bool announceTrackAtStart = true;
        [Tooltip("Say the track name in the track selection when you pick a track")]
        public bool announceTrackInMenu = true;
        [Tooltip("Pause before the track name in the track selection (s), so paging through tracks only says the one you stop on")]
        [Range(0f, 2f)] public float announcerMenuDelay = 0.35f;
        [Tooltip("Say \"Bravo!\" or \"Pfui!\" when the result panel appears")]
        public bool announceResult = true;
        [Tooltip("Pause between the end of the track name and the first countdown call when there is no intro flight (VR), in s")]
        [Range(0f, 2f)] public float announcerCountdownGap = 0.4f;

        [Header("Low energy: periodic beep")]
        [Tooltip("Beeps below this share of the energy (0.25 = 25 %, where the HUD bar turns red)")]
        [Range(0f, 1f)] public float lowEnergyThreshold = 0.25f;
        public float lowEnergyBeepInterval = 1f;
        [Range(0f, 1f)] public float lowEnergyBeepVolume = 0.25f;
        public float lowEnergyBeepPitch = 0.8f;
    }
}
