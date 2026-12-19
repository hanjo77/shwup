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
        [Tooltip("After the finish bikes are slow and would fall into jump gaps: instead they float over them at hover height, " +
                 "as if the road were still there (player and opponents)")]
        public bool glideOverGapsAfterFinish = true;
        [Tooltip("Floating over a gap, a bike moves at least this fast (m/s), so a bike that is rolling out never stops in mid-air")]
        [Range(0f, 60f)] public float gapGlideMinSpeed = 20f;

        [Header("Honour lap camera (desktop and phones only, never in VR)")]
        [Tooltip("When you win, a camera circles around your bike during the honour lap (and after it). " +
                 "It never goes through walls: it comes closer when something is in the way. Off = your normal view stays")]
        public bool honourLapOrbit = true;
        [Tooltip("The camera also circles your bike when you did not win (while it rolls out and stands after the line). " +
                 "Off = only the winner's honour lap gets it")]
        public bool orbitForEveryPlace = true;
        [Tooltip("Seconds in which your rider fades in once the camera has left the cockpit (also when 'My body' is off in the " +
                 "options: then the rider is added just for this view). 0 = appears at once")]
        [Range(0f, 3f)] public float orbitRiderFadeSeconds = 0.6f;
        [Tooltip("Distance from the bike, measured flat along the road (m)")]
        [Range(2f, 15f)] public float orbitDistance = 7f;
        [Tooltip("Height of the camera above the bike (m, along the track's up direction)")]
        [Range(0f, 8f)] public float orbitHeight = 2.6f;
        [Tooltip("Height of the point the camera looks at above the bike (m)")]
        [Range(0f, 3f)] public float orbitLookHeight = 0.7f;
        [Tooltip("The camera looks this many degrees above the bike, so the bike sits in the lower part of the picture " +
                 "and the result panel and trophy above it don't cover it")]
        [Range(0f, 25f)] public float orbitAimRaise = 10f;
        [Tooltip("How fast the camera circles (degrees per second; negative = the other way round)")]
        [Range(-90f, 90f)] public float orbitDegreesPerSecond = 20f;
        [Tooltip("Seconds the view takes to glide from your normal view out onto the circle")]
        [Range(0f, 6f)] public float orbitBlendSeconds = 2.5f;
        [Tooltip("Vertical field of view of the orbit camera (degrees)")]
        [Range(30f, 90f)] public float orbitFov = 55f;
        [Tooltip("The view is never narrower than this from side to side (degrees), so upright phones still show the bike whole. 0 = off")]
        [Range(0f, 90f)] public float orbitMinHorizontalFov = 50f;
        [Tooltip("How quickly the circle follows the bike's turns and the track's tilt (higher = tighter)")]
        [Range(0.5f, 10f)] public float orbitRotationStiffness = 3f;
        [Tooltip("Thickness of the camera for the wall check (m): it keeps at least this far from walls and the track")]
        [Range(0.05f, 1f)] public float orbitCollisionRadius = 0.3f;
        [Tooltip("The camera never comes closer to the bike than this, even when a wall is very near (m)")]
        [Range(0.3f, 3f)] public float orbitMinDistance = 1.2f;
        [Tooltip("After a wall pushed the camera in: how fast it moves back out once the way is clear (m/s)")]
        [Range(0.5f, 10f)] public float orbitReturnSpeed = 2.5f;
        [Tooltip("Size of the result panel while the camera circles, as a share of its normal size (smaller = more of the bike)")]
        [Range(0.3f, 1f)] public float orbitPanelScale = 0.6f;
        [Tooltip("Desktop: the panel sits this many degrees above the middle of the view while the camera circles")]
        [Range(-10f, 25f)] public float orbitDesktopPanelRaise = 6f;
        [Tooltip("Phones, landscape: height of the panel's centre above the middle of the screen (canvas units, the screen is 1080 high)")]
        public float orbitFlatPanelY = 110f;
        [Tooltip("Phones, portrait: height of the panel's centre above the middle of the screen (canvas units, the screen is about 1920 high)")]
        public float orbitFlatPanelYPortrait = 480f;

        [Header("Slope look (desktop and phones only, never in VR)")]
        [Tooltip("How far ahead the camera reads the road (m). Where the road bends up (a climb starts, a loop) the camera " +
                 "looks up and the view widens; over a crest it can look down. Longer = reacts earlier and more")]
        [Range(3f, 40f)] public float slopeLookAhead = 15f;
        [Tooltip("How quickly the camera follows a change of the road ahead (higher = quicker, lower = calmer)")]
        [Range(0.5f, 10f)] public float slopeLookStiffness = 3f;
        [Tooltip("Cockpit view (desktop without headset, and phones in cockpit view). Its normal down tilt stays " +
                 "(BikeInput 'Desktop Pitch' on the desktop, FlatProfile 'Cockpit Pitch' on phones); this adds to it")]
        public SlopeLookView cockpitSlopeLook = new SlopeLookView(0.6f, 30f, 0.3f, 12f, 0.5f, 0f, 15f);
        [Tooltip("Chase view (phones). Looking up moves the bike down in the picture, so keep it smaller than in the cockpit")]
        public SlopeLookView chaseSlopeLook = new SlopeLookView(0.35f, 14f, 0.2f, 8f, 0.6f, 0f, 10f);

        [Header("Bike lights (switched on/off by the player in Options > General)")]
        [Tooltip("Opponents get lights too (off = only your own bike: cheaper, fewer lights on the track)")]
        public bool bikeLightsOpponents = true;
        [Tooltip("Colour of the two headlights")]
        public Color headlightColor = new Color(0.85f, 0.95f, 1f);
        [Tooltip("Brightness of each headlight")]
        [Range(0f, 20f)] public float headlightIntensity = 3f;
        [Tooltip("How far the headlights reach (m)")]
        [Range(5f, 100f)] public float headlightRange = 40f;
        [Tooltip("Width of each headlight cone (degrees)")]
        [Range(10f, 150f)] public float headlightAngle = 60f;
        [Tooltip("Degrees the headlights point down onto the road")]
        [Range(0f, 45f)] public float headlightTilt = 8f;
        [Tooltip("Colour of the two tail lights")]
        public Color taillightColor = new Color(1f, 0.08f, 0.05f);
        [Tooltip("Brightness of each tail light")]
        [Range(0f, 20f)] public float taillightIntensity = 2f;
        [Tooltip("Reach of the tail lights (m): short, a red glow on the bike's tail and the road behind it")]
        [Range(0.5f, 20f)] public float taillightRange = 5f;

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

        [Header("Online race (no AI opponents, no extras, no ghost; the central profile counts, track overrides are ignored for the lobby)")]
        [Tooltip("Most players in one online race (the scene needs this many - 1 opponent bikes, they become the other players)")]
        [Range(2, 8)] public int onlineMaxPlayers = 4;
        [Tooltip("Seconds the race waits on the grid for players who are still loading the track (slow devices) before it starts without them")]
        [Min(3f)] public float onlineWaitSeconds = 20f;
        [Tooltip("Seconds between 'everybody is on the grid' and 'Go!' - every player's countdown ends at the same moment")]
        [Min(3f)] public float onlineStartDelay = 6f;
        [Tooltip("Other players are shown this many seconds in the past, so there are always two updates to blend between. " +
                 "More = smoother but further behind")]
        [Range(0.05f, 0.5f)] public float onlineInterpolationDelay = 0.15f;
        [Tooltip("Off = the other players' bikes are ghosts you drive through (recommended: a bump over the network " +
                 "can only push you, never them)")]
        public bool onlineBikeCollisions = false;
        [Tooltip("When everyone else has crossed the line, the last player's race ends this many seconds later " +
                 "(result screen with Pfui, nobody waits for them). Negative = the last player drives to the line")]
        public float onlineLastPlaceDelay = 2f;
        [Tooltip("Height of the other players' name tags above their bikes (m)")]
        public float nameTagHeight = 2.2f;
        [Tooltip("Letter height of the name tags up close (m); they grow a little with distance so they stay readable")]
        [Min(0.05f)] public float nameTagSize = 0.3f;
        [Tooltip("Name tags fade out towards this distance (m). 0 = always visible")]
        [Min(0f)] public float nameTagMaxDistance = 200f;

        [Header("Wrong way warning")]
        [Tooltip("Seconds of driving (or standing) against the race direction before 'WRONG WAY!' blinks in the HUD")]
        [Min(0.1f)] public float wrongWaySeconds = 1f;
        [Tooltip("Below this speed (m/s) the bike's nose decides the direction instead of its movement")]
        [Min(0f)] public float wrongWayMinSpeed = 3f;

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
