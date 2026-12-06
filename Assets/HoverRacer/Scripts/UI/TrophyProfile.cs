using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// All tuning values of the spinning 3D trophy after the finish (<see cref="ResultTrophy"/>).
    /// The game reads Resources/TrophyProfile; without that asset the defaults below are used.
    /// Create the asset with "HoverRacer/Trophy Profile". Changes apply live while the trophy is shown
    /// (finish a race, then tweak the values in the Inspector and watch).
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Trophy Profile", fileName = "TrophyProfile")]
    public class TrophyProfile : ScriptableObject
    {
        public const string ResourcePath = "TrophyProfile";

        [Header("Which places get one")]
        [Tooltip("Places 1 to this get a trophy (1 = gold, 2 = silver, 3 = bronze, further places use the bronze colour)")]
        [Range(0, 8)] public int maxPlace = 3;

        [Header("Where (VR and desktop)")]
        [Tooltip("Position relative to the result panel's centre, in metres along the panel's own axes: " +
                 "x = right, y = up, z = away from you (negative = closer). The trophy stands on this point. " +
                 "Default: on top of the panel (its top edge is 0.43 m above the centre), a bit closer to you")]
        public Vector3 offsetFromPanel = new Vector3(0f, 0.47f, -0.1f);
        [Tooltip("Height of the trophy in metres")]
        [Range(0.05f, 1.5f)] public float height = 0.3f;

        [Header("Where (phone)")]
        [Tooltip("Phone: where it stands in front of the camera (x = right, y = up, z = forward, metres). " +
                 "The result text is a screen overlay drawn over it, so keep it above or below the text")]
        public Vector3 flatOffsetFromCamera = new Vector3(0f, 0.6f, 2.2f);
        [Tooltip("Phone: height of the trophy in metres")]
        [Range(0.05f, 1.5f)] public float flatHeight = 0.45f;

        [Header("Motion")]
        [Tooltip("Turns per second around its own up axis (degrees per second)")]
        public float spinSpeed = 60f;
        [Tooltip("Up and down floating (metres, 0 = off)")]
        [Range(0f, 0.2f)] public float bobAmount = 0.015f;
        [Tooltip("Floating speed (cycles per second)")]
        public float bobSpeed = 0.6f;
        [Tooltip("Tilt towards you (degrees), so you see a bit into the cup")]
        [Range(-30f, 30f)] public float tiltTowardsViewer = 8f;
        [Tooltip("Pop-in time when it appears (s)")]
        [Range(0f, 2f)] public float popInTime = 0.6f;

        [Header("Look")]
        public Color gold = new Color(1f, 0.74f, 0.18f);
        public Color silver = new Color(0.78f, 0.82f, 0.9f);
        public Color bronze = new Color(0.8f, 0.43f, 0.18f);
        [Tooltip("Metal look (0 = plastic, 1 = metal). Metal reflects the sky, so dark tracks make it darker")]
        [Range(0f, 1f)] public float metallic = 0.85f;
        [Range(0f, 1f)] public float smoothness = 0.8f;
        [Tooltip("Self-glow in its own colour, so it shines on dark tracks too (bloom makes it glow)")]
        [Range(0f, 3f)] public float glow = 0.45f;
        [Tooltip("Round segments of the cup (more = smoother, costs triangles)")]
        [Range(8, 64)] public int segments = 32;

        /// <summary>Colour for a finish place (1 gold, 2 silver, 3 and later bronze).</summary>
        public Color ColorFor(int place) => place <= 1 ? gold : place == 2 ? silver : bronze;

        static TrophyProfile cached;

        /// <summary>The profile from Resources, or an in-memory one with the default values.</summary>
        public static TrophyProfile Current
        {
            get
            {
                if (cached != null) return cached;
                cached = Resources.Load<TrophyProfile>(ResourcePath);
                if (cached == null)
                {
                    cached = CreateInstance<TrophyProfile>();
                    cached.hideFlags = HideFlags.DontSave;
                }
                return cached;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cached = null;
    }
}
