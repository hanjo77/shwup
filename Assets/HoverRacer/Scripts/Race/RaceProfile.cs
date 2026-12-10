using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The race rules and tuning values that are the same on every track (start grid, countdown, intro flyover,
    /// finish, energy, respawn ...). Read by the <see cref="RaceManager"/>, which only keeps the scene references
    /// and the track's own start point.
    /// The central profile is Resources/RaceProfile (menu "HoverRacer/Race Profile"); without that asset the defaults
    /// below are used. A track can use its own profile instead: TrackDefinition "Race Override"
    /// (menu "HoverRacer/Race Profile Override for Open Track" makes a copy of the central one to change).
    /// </summary>
    /// <summary>What the intro flyover starts above (and looks at).</summary>
    public enum IntroAnchor
    {
        /// <summary>The player's bike on the start grid.</summary>
        Player,
        /// <summary>The middle of the whole track.</summary>
        TrackCentre,
    }

    [CreateAssetMenu(menuName = "HoverRacer/Race Profile", fileName = "RaceProfile")]
    public class RaceProfile : ScriptableObject
    {
        public const string ResourcePath = "RaceProfile";

        [Header("Race")]
        [Tooltip("Seconds after the finish before 'confirm' restarts the race (avoids restarting by accident)")]
        public float restartLockTime = 1.5f;

        [Header("Start grid")]
        [Tooltip("Distance between two grid rows (m)")]
        public float gridRowSpacing = 12f;
        [Tooltip("Sideways distance of a grid slot from the track centre (m)")]
        public float gridLaneOffset = 3.5f;
        [Tooltip("The front row starts this many metres before the lap line (the start gate), so everyone sees the gate " +
                 "at the start and lap 1 is a whole lap; its time starts when you cross the line. 0 = grid from Start T forward")]
        [Min(0f)] public float gridDistanceBeforeLine = 8f;
        [Tooltip("Off = opponents drive through you like ghosts (no bumps, calmer in VR)")]
        public bool bikeCollisions = true;

        [Header("Intro flyover (desktop and phones only, never in VR)")]
        [Tooltip("Before the countdown the view flies from high above the track down to the player's camera " +
                 "(behind the bike or into the cockpit) while the track name is shown. Off = the countdown starts at once")]
        public bool introFlyover = true;
        [Tooltip("What the start point is above and looks at: the player's bike on the grid, or the middle of the track")]
        public IntroAnchor introAnchor = IntroAnchor.Player;
        [Tooltip("Start height: 1 = the whole track just fits into the picture (when centred on it), more = higher")]
        [Range(0.3f, 3f)] public float introHeight = 1.2f;
        [Tooltip("How far the start point lies behind the anchor (against the race direction), " +
                 "as a share of the track's size. 0 = straight above the anchor, looking down; " +
                 "more = further back, looking at the anchor at a slant")]
        [Range(0f, 2f)] public float introBackShare = 0.6f;
        [Tooltip("Seconds the overview of the whole track is shown before the flight starts")]
        [Range(0f, 5f)] public float introHold = 1.2f;
        [Tooltip("Seconds of the flight down to the bike")]
        [Range(0.5f, 10f)] public float introFlight = 3.5f;
        [Tooltip("Seconds the track name stays fully visible (the race HUD is hidden until it fades out)")]
        [Range(0f, 15f)] public float introTitleTime = 5f;
        [Tooltip("Seconds of the title fade-in, and of the cross-fade from the title to the race HUD")]
        [Range(0.1f, 3f)] public float introTitleFade = 0.8f;

        [Header("Start countdown")]
        [Tooltip("\"Ready - Set - Go\" before the race (voice per language, see CountdownVoice). " +
                 "All bikes wait on the grid until \"Go\". Off = the race starts at once")]
        public bool startCountdown = true;
        [Tooltip("Seconds of calm before \"Ready\" (the scene settles, you can look around)")]
        [Min(0f)] public float countdownLeadIn = 1.5f;
        [Tooltip("Seconds between \"Ready\", \"Set\" and \"Go\"")]
        [Range(0.5f, 2f)] public float countdownStep = 1f;
        [Tooltip("Seconds \"Go\" stays on the HUD after the release")]
        [Range(0f, 3f)] public float countdownGoShown = 1f;

        [Header("After the finish")]
        [Tooltip("Every bike slows down by this much (m/s², on top of its drag) after its last lap until it stands still. " +
                 "Gentle values (2-4) are easiest on the stomach in VR. 0 = bikes only roll out")]
        [Min(0f)] public float stopDeceleration = 3f;
        [Tooltip("The winner drives one more calm lap (no timing, no extras) before it stops")]
        public bool winnerHonourLap = true;
        [Tooltip("If you won, the autopilot drives your honour lap (also in VR, like an autopilot extra) and you just enjoy the view. " +
                 "Off = you drive it yourself at the capped speed")]
        public bool honourLapAutopilot = true;
        [Tooltip("Top speed on the honour lap, as a share of the bike's top speed")]
        [Range(0.2f, 1f)] public float honourLapSpeed = 0.55f;
        [Tooltip("Bikes that finished drive through all others like ghosts, so nobody crashes into a bike standing after the line")]
        public bool finishedBikesPassThrough = true;

        [Header("Energy")]
        [Tooltip("Collisions cost energy (values per bike in the Hoverbike Profile). Off = no energy rules at all")]
        public bool energyEnabled = true;
        [Tooltip("Seconds without thrust when a bike's energy reaches 0 (it rolls out, then restarts)")]
        public float failureDuration = 3f;
        [Tooltip("Energy after the restart, as a share of the maximum (0.3 = 30 %)")]
        [Range(0f, 1f)] public float restartEnergy = 0.3f;
        [Tooltip("Energy lost when a bike falls off the track and is put back (also when resetting by hand, " +
                 "so pressing reset in mid-air doesn't avoid it). 0 = free")]
        [Min(0f)] public float respawnEnergyCost = 20f;

        [Header("Ghost")]
        [Tooltip("Records your laps and shows your best lap on this track as a see-through ghost bike (see GhostRace)")]
        public bool bestLapGhost = true;

        [Header("Extras")]
        [Tooltip("Pickup pads hand out extras (Turbo, Shield ...). Off = pads stay dark")]
        public bool itemsEnabled = true;

        [Header("Respawn")]
        [Tooltip("Reset after this many seconds in the air")]
        public float respawnAirTime = 2.5f;
        [Tooltip("Air time allowed on tracks with jump gaps (a long jump at top speed can take more than 2.5 s). " +
                 "Falling into a gap still resets quickly through the distance check below")]
        public float jumpAirTime = 4f;
        [Tooltip("Maximum distance from the track centre before a reset (m)")]
        public float maxDistanceFromTrack = 40f;

        [Header("Engine")]
        [Tooltip("Physics rate. 90 Hz matches VR and is more stable at high speed than Unity's default (50 Hz)")]
        public float physicsRate = 90f;
        [Tooltip("Scene loaded when the menu button is pressed (must be in File > Build Profiles)")]
        public string menuScene = "MainMenu";

        static RaceProfile central;

        /// <summary>The central profile from Resources, or an in-memory one with the default values.</summary>
        public static RaceProfile Central
        {
            get
            {
                if (central != null) return central;
                central = Resources.Load<RaceProfile>(ResourcePath);
                if (central == null)
                {
                    central = CreateInstance<RaceProfile>();
                    central.hideFlags = HideFlags.DontSave;
                }
                return central;
            }
        }

        /// <summary>The track's own profile when it has one, else the central one.</summary>
        public static RaceProfile For(TrackDefinition track) =>
            track != null && track.raceOverride != null ? track.raceOverride : Central;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => central = null;
    }
}
