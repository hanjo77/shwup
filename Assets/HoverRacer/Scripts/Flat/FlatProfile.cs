using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoverRacer
{
    /// <summary>
    /// Tuning values for the flat (phone/tablet) mode, in one asset: chase camera, tilt and head steering ranges,
    /// performance. Lives at Resources/FlatProfile (create it with Assets > Create > HoverRacer > Flat Profile);
    /// without the asset the defaults below are used. Player choices (steering mode, sensitivity ...) are not here
    /// but in <see cref="FlatSettings"/>, because they belong to the player, not to the game design.
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Flat Profile", fileName = "FlatProfile")]
    public class FlatProfile : ScriptableObject
    {
        [Header("Chase camera")]
        [Tooltip("Distance behind the bike (m)")]
        public float chaseDistance = 4.2f;
        [Tooltip("Height above the bike (m), along the track's up direction")]
        public float chaseHeight = 1.5f;
        [Tooltip("The camera looks at this point: metres above the bike ...")]
        public float lookHeight = 0.8f;
        [Tooltip("... and this many metres ahead of it")]
        public float lookAhead = 6f;
        [Tooltip("How quickly the camera catches up with the bike's position (higher = stiffer)")]
        public float positionStiffness = 10f;
        [Tooltip("How quickly the camera turns with the bike and the track (higher = stiffer)")]
        public float rotationStiffness = 6f;
        [Tooltip("Field of view when standing still (degrees, vertical)")]
        [Range(40f, 100f)] public float baseFov = 62f;
        [Tooltip("Extra field of view at the speed below (speed feeling)")]
        [Range(0f, 30f)] public float speedFov = 12f;
        [Tooltip("Speed (km/h) at which the full extra field of view is reached")]
        public float speedFovAtKmh = 300f;

        [Header("Chase camera in portrait (blended in as the phone turns upright)")]
        [Tooltip("Field of view in portrait when standing still (degrees, vertical). Higher than in landscape, " +
                 "or the narrow screen only shows the bike and a slice of road")]
        [Range(50f, 110f)] public float portraitFov = 80f;
        [Tooltip("Extra field of view at full speed in portrait")]
        [Range(0f, 30f)] public float portraitSpeedFov = 10f;
        [Tooltip("Distance behind the bike in portrait (m)")]
        public float portraitChaseDistance = 5f;
        [Tooltip("Height above the bike in portrait (m): higher, so the bike sits in the lower third with more track ahead")]
        public float portraitChaseHeight = 2.6f;
        [Tooltip("Look point in portrait: metres above the bike ...")]
        public float portraitLookHeight = 1.2f;
        [Tooltip("... and this many metres ahead of it")]
        public float portraitLookAhead = 14f;

        [Header("Cockpit view")]
        [Tooltip("Camera pitch in the cockpit view (degrees down), so the cockpit HUD is visible")]
        [Range(0f, 40f)] public float cockpitPitch = 12f;

        [Header("Steering")]
        [Tooltip("Response curve for tilt and head steering: >1 = fine near the centre, strong at the edges")]
        [Range(1f, 3f)] public float responseExponent = 1.3f;

        [Header("Test drive (options)")]
        [Tooltip("Speed of the steering test drive in the options (a lap of the Starter Track), as a share of the bike's " +
                 "top speed (the bike turns as it would at this speed in a race; a finger on the picture brakes)")]
        [Range(0.2f, 1f)] public float testDriveSpeedShare = 0.7f;
        [Tooltip("Cockpit view in the test drive: eye position relative to the hovering bike (m; x right, y up, z forward). " +
                 "The race uses the bike's CameraRig instead")]
        public Vector3 testDriveCockpitEye = new Vector3(0f, 0.9f, -0.1f);

        [Header("Virtual stick (touch steering)")]
        [Tooltip("How far the thumb moves sideways for full lock (screen units; the short screen side is 1080)")]
        [Range(60f, 300f)] public float stickRadius = 140f;
        [Tooltip("Response curve of the stick: 1 = linear, >1 = fine near the centre, strong at the edges")]
        [Range(1f, 3f)] public float stickExponent = 1.2f;
        [Tooltip("The stick reacts to a thumb anywhere in this share of its screen half, from the bottom up (0..1). " +
                 "The stick then appears where the thumb lands")]
        [Range(0.3f, 1f)] public float stickZoneHeight = 0.7f;

        [Header("Performance")]
        [Tooltip("Frames per second on phones (60 is smooth; 30 saves battery)")]
        public int targetFrameRate = 60;
        [Tooltip("URP render scale on phones (1 = native resolution; 0.75 saves a lot of GPU on high-DPI screens)")]
        [Range(0.5f, 1f)] public float renderScale = 0.8f;

        static FlatProfile active;

        /// <summary>The asset from Resources/FlatProfile, or the defaults when there is none.</summary>
        public static FlatProfile Active
        {
            get
            {
                if (active != null) return active;
                active = Resources.Load<FlatProfile>("FlatProfile");
                if (active == null) active = CreateInstance<FlatProfile>();
                return active;
            }
        }

        /// <summary>Lowers the resolution the 3D view is rendered at (the UI stays sharp). Only on phones and tablets.</summary>
        public void ApplyRenderScale()
        {
            if (!Application.isMobilePlatform) return; // never touch the shared asset in the editor
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.renderScale = renderScale;
        }
    }
}
