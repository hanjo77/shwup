using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Desktop and phones only, never in VR (in VR the player's own head decides where to look - no forced camera motion).
    /// Reads the road ahead of the player's bike: when it bends upwards (the start of a climb, a loop) the camera looks
    /// up a little and the field of view opens a little, so a loop shows more than the road right below you.
    /// When the road bends downwards (over a crest) it can look down too. Cockpit view and chase view have their own
    /// values in the Race Profile ("Slope look"); this component only works out the angles, the cameras use them:
    /// <see cref="BikeInput"/> (cockpit pitch), <see cref="FlatCameraFit"/> (phone cockpit field of view),
    /// <see cref="FlatChaseCamera"/> (chase view). On the desktop cockpit this component sets the field of view itself.
    /// Added by the <see cref="RaceManager"/> when <see cref="Allowed"/>.
    /// </summary>
    [DefaultExecutionOrder(-50)] // before BikeInput and the cameras read the angles
    public class SlopeLook : MonoBehaviour
    {
        public RaceManager race;

        /// <summary>No headset (desktop), or a phone/tablet: the same rule as the honour lap camera.</summary>
        public static bool Allowed => FlatMode.IsActive || !UnityEngine.XR.XRSettings.isDeviceActive;

        static SlopeLook active;

        /// <summary>Cockpit view: degrees the camera looks up (negative = down) on top of its normal pitch.</summary>
        public static float CockpitPitch => active != null ? active.cockpitPitch : 0f;
        /// <summary>Cockpit view: degrees added to the vertical field of view.</summary>
        public static float CockpitExtraFov => active != null ? active.cockpitFov : 0f;
        /// <summary>Chase view: degrees the camera looks up (negative = down).</summary>
        public static float ChasePitch => active != null ? active.chasePitch : 0f;
        /// <summary>Chase view: degrees added to the vertical field of view.</summary>
        public static float ChaseExtraFov => active != null ? active.chaseFov : 0f;

        /// <summary>Smoothed bend of the road ahead (degrees, + = up), for tuning and debugging.</summary>
        public float Bend => bend;

        float bend, cockpitPitch, cockpitFov, chasePitch, chaseFov;
        bool started;

        Camera desktopCockpit;   // desktop cockpit camera, whose field of view nobody else sets
        float desktopBaseFov;

        void OnEnable() => active = this;
        void OnDisable() { if (active == this) active = null; }

        void Start()
        {
            if (race == null || race.input == null || race.input.head == null) return;
            if (!race.input.head.TryGetComponent(out Camera cam)) return;
            // Phones set their cockpit field of view in FlatCameraFit, which adds CockpitExtraFov itself
            if (cam.TryGetComponent(out FlatCameraFit _) || cam.TryGetComponent(out FlatChaseCamera _)) return;
            desktopCockpit = cam;
            desktopBaseFov = cam.fieldOfView;
        }

        void Update()
        {
            RaceProfile p = race != null ? race.Profile : RaceProfile.Central;
            float target = 0f;
            if (race != null && race.track != null && race.bike != null && race.track.Length > 1f)
                target = ReadBendAhead(race.track, race.bike.transform, p.slopeLookAhead);

            float dt = Time.deltaTime;
            bend = started ? Mathf.Lerp(bend, target, 1f - Mathf.Exp(-p.slopeLookStiffness * dt)) : target;
            started = true;

            cockpitPitch = SlopeLookMath.LookPitch(bend, p.cockpitSlopeLook);
            cockpitFov = SlopeLookMath.ExtraFov(cockpitPitch, p.cockpitSlopeLook);
            chasePitch = SlopeLookMath.LookPitch(bend, p.chaseSlopeLook);
            chaseFov = SlopeLookMath.ExtraFov(chasePitch, p.chaseSlopeLook);
        }

        void LateUpdate()
        {
            if (desktopCockpit == null || !desktopCockpit.enabled) return;
            float fov = desktopBaseFov + cockpitFov;
            if (!Mathf.Approximately(desktopCockpit.fieldOfView, fov)) desktopCockpit.fieldOfView = fov;
        }

        /// <summary>
        /// How far the road bends up (+) or down (-) between the bike and <paramref name="metres"/> ahead, in degrees,
        /// measured in the bike's own pitch plane (so turns to the side and banking don't count).
        /// Added up in short steps, so even a tight loop (more than 180 degrees ahead) can't flip the sign.
        /// </summary>
        static float ReadBendAhead(TrackGenerator track, Transform bike, float metres)
        {
            float length = track.Length;
            float t = track.GetNearestT(bike.position, out _);
            Vector3 roadHere = track.GetWorldFrame(t).forward;
            bool reversed = Vector3.Dot(roadHere, bike.forward) < 0f; // driving the wrong way round
            if (reversed) roadHere = -roadHere;

            int steps = Mathf.Clamp(Mathf.CeilToInt(metres / SlopeLookMath.StepMetres), 1, 16);
            float stepMetres = metres / steps;
            float total = SlopeLookMath.Bend(bike.forward, bike.right, roadHere);
            Vector3 previous = roadHere;
            for (int i = 1; i <= steps; i++)
            {
                float ti = SlopeLookMath.AheadT(t, stepMetres * i, length, track.IsClosed, reversed);
                Vector3 road = track.GetWorldFrame(ti).forward;
                if (reversed) road = -road;
                total += SlopeLookMath.Bend(previous, bike.right, road);
                previous = road;
            }
            return total;
        }
    }

    /// <summary>Values for one camera view (cockpit or chase), shown as a group in the Race Profile.</summary>
    [System.Serializable]
    public class SlopeLookView
    {
        [Tooltip("Share of the road's upward bend that the camera follows (0 = off, 1 = looks straight along the road ahead)")]
        [Range(0f, 1f)] public float upShare;
        [Tooltip("Most the camera looks up (degrees)")]
        [Range(0f, 60f)] public float maxUp;
        [Tooltip("Share of the road's downward bend (over a crest) that the camera follows (0 = never looks down)")]
        [Range(0f, 1f)] public float downShare;
        [Tooltip("Most the camera looks down (degrees)")]
        [Range(0f, 45f)] public float maxDown;
        [Tooltip("Extra field of view per degree the camera looks up (0 = the view never widens)")]
        [Range(0f, 2f)] public float fovPerDegreeUp;
        [Tooltip("Extra field of view per degree the camera looks down")]
        [Range(0f, 2f)] public float fovPerDegreeDown;
        [Tooltip("Most extra field of view (degrees)")]
        [Range(0f, 40f)] public float maxExtraFov;

        public SlopeLookView() { }

        public SlopeLookView(float upShare, float maxUp, float downShare, float maxDown,
                             float fovPerDegreeUp, float fovPerDegreeDown, float maxExtraFov)
        {
            this.upShare = upShare;
            this.maxUp = maxUp;
            this.downShare = downShare;
            this.maxDown = maxDown;
            this.fovPerDegreeUp = fovPerDegreeUp;
            this.fovPerDegreeDown = fovPerDegreeDown;
            this.maxExtraFov = maxExtraFov;
        }
    }

    /// <summary>The slope look's math, kept apart so it can be tested in EditMode.</summary>
    public static class SlopeLookMath
    {
        /// <summary>The road ahead is read in steps of about this many metres.</summary>
        public const float StepMetres = 3f;

        /// <summary>
        /// Signed angle (degrees) from direction <paramref name="from"/> to <paramref name="to"/>, seen along the
        /// bike's <paramref name="right"/> axis: + = <paramref name="to"/> points more upwards (bike space).
        /// </summary>
        public static float Bend(Vector3 from, Vector3 right, Vector3 to)
        {
            Vector3 a = Vector3.ProjectOnPlane(from, right);
            Vector3 b = Vector3.ProjectOnPlane(to, right);
            if (a.sqrMagnitude < 1e-6f || b.sqrMagnitude < 1e-6f) return 0f;
            // Unity: rotating forward towards up around +right is a negative angle
            return -Vector3.SignedAngle(a, b, right);
        }

        /// <summary>Spline position <paramref name="metres"/> further along the driving direction (wraps on closed tracks).</summary>
        public static float AheadT(float t, float metres, float length, bool closed, bool reversed)
        {
            if (length <= 0f) return t;
            float ahead = t + (reversed ? -metres : metres) / length;
            return closed ? Mathf.Repeat(ahead, 1f) : Mathf.Clamp01(ahead);
        }

        /// <summary>Camera pitch (degrees, + = up) for a road bend of <paramref name="bend"/> degrees.</summary>
        public static float LookPitch(float bend, SlopeLookView v)
        {
            if (v == null) return 0f;
            return bend >= 0f ? Mathf.Min(bend * v.upShare, v.maxUp) : Mathf.Max(bend * v.downShare, -v.maxDown);
        }

        /// <summary>Extra field of view (degrees) for a camera pitch of <paramref name="pitch"/> degrees.</summary>
        public static float ExtraFov(float pitch, SlopeLookView v)
        {
            if (v == null) return 0f;
            float fov = pitch >= 0f ? pitch * v.fovPerDegreeUp : -pitch * v.fovPerDegreeDown;
            return Mathf.Min(fov, v.maxExtraFov);
        }
    }
}
