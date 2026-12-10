using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// All values of the intro flyover before the countdown (desktop and phones only, see <see cref="IntroFlyover"/>).
    /// The central profile is Resources/IntroProfile (menu "HoverRacer/Intro Profile"); without that asset the defaults
    /// below are used. A track can use its own profile instead: TrackDefinition "Intro Override"
    /// (menu "HoverRacer/Intro Profile Override for Open Track" makes a copy of the central one).
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Intro Profile", fileName = "IntroProfile")]
    public class IntroProfile : ScriptableObject
    {
        public const string ResourcePath = "IntroProfile";

        [Tooltip("Off = no flyover, the countdown starts at once (VR never gets one)")]
        public bool flyover = true;

        [Header("Start position")]
        [Tooltip("Start height: 1 = the whole track just fits into the picture, more = higher")]
        [Range(0.3f, 3f)] public float height = 1.2f;
        [Tooltip("How far the start point lies behind the track centre (against the race direction), " +
                 "as a share of the track's size. 0 = straight above the centre, looking down; " +
                 "more = further back, looking at the centre at a slant")]
        [Range(0f, 2f)] public float backShare = 0.6f;

        [Header("Timing (seconds)")]
        [Tooltip("The overview of the whole track is shown this long before the flight starts")]
        [Range(0f, 5f)] public float hold = 1.2f;
        [Tooltip("Duration of the flight down to the bike")]
        [Range(0.5f, 10f)] public float flight = 3.5f;
        [Tooltip("The track name stays fully visible this long (the race HUD is hidden until it fades out)")]
        [Range(0f, 15f)] public float titleTime = 5f;
        [Tooltip("Title fade-in, and the cross-fade from the title to the race HUD")]
        [Range(0.1f, 3f)] public float titleFade = 0.8f;

        static IntroProfile central;

        /// <summary>The central profile from Resources, or an in-memory one with the default values.</summary>
        public static IntroProfile Central
        {
            get
            {
                if (central != null) return central;
                central = Resources.Load<IntroProfile>(ResourcePath);
                if (central == null)
                {
                    central = CreateInstance<IntroProfile>();
                    central.hideFlags = HideFlags.DontSave;
                }
                return central;
            }
        }

        /// <summary>The track's own profile when it has one, else the central one.</summary>
        public static IntroProfile For(TrackDefinition track) =>
            track != null && track.introOverride != null ? track.introOverride : Central;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => central = null;
    }
}
