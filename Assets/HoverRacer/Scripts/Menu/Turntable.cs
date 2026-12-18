using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Slowly spins the bike on the title screen around the world up axis. Like the track model
    /// (<see cref="TrackHologram"/>) the player can grab it and turn it (sideways drag) or tip it towards
    /// or away from them (up/down drag), see <see cref="MenuSpinner"/>. It turns around the middle of the
    /// bike model, not around the stand's origin (often at the nose or the rear), and the menu may swap the
    /// model at any time (bike choice), so the size is measured again every now and then.
    /// </summary>
    public class Turntable : MenuSpinner
    {
        [Header("Bike")]
        [Tooltip("Seconds between two measurements of the shown model (it changes with the bike choice)")]
        [Min(0.1f)] public float measureInterval = 0.5f;

        // Different defaults than the track model: the bike stands upright and settles back after a tip.
        // A constructor (not Reset) so scenes built before this keep these values for the new fields.
        public Turntable()
        {
            tilt = 0f;
            minTilt = -30f;
            maxTilt = 60f;
            tiltReturnTime = 1.5f;
        }

        float baseYaw;
        Vector3 localCentre;      // middle of the model in the stand's own space
        float localRadius = 0.5f; // half the longest side of the model's footprint, own space
        bool measured;
        float measureTimer;

        protected override Vector3 GrabCentre => transform.TransformPoint(localCentre);
        protected override float ModelRadius => localRadius * transform.lossyScale.x;
        protected override bool Grabbable => base.Grabbable && measured;

        protected override Vector3 ViewRight
        {
            get
            {
                // Level and square to the line from the viewer to the bike (not the head's own right, so looking
                // around does not tip the bike): sideways drags along it spin, it is also the axis the bike tips over
                Camera cam = Camera.main;
                if (cam == null) return Vector3.right;
                Vector3 toModel = Vector3.ProjectOnPlane(GrabCentre - cam.transform.position, Vector3.up);
                Vector3 right = Vector3.Cross(Vector3.up, toModel);
                return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            baseYaw = transform.eulerAngles.y;
        }

        void Update()
        {
            measureTimer -= Time.unscaledDeltaTime;
            if (measureTimer <= 0f)
            {
                measureTimer = measureInterval;
                Measure();
            }

            UpdateSpin();

            // Turn around the model's middle: remember where it is, turn, then move the stand so it stays there.
            // (On phones FlatMenuStage places the bike afterwards anyway, in LateUpdate.)
            Vector3 pivot = transform.TransformPoint(localCentre);
            transform.rotation = Quaternion.AngleAxis(-CurrentTilt, ViewRight) * Quaternion.Euler(0f, baseYaw + spin, 0f);
            transform.position += pivot - transform.TransformPoint(localCentre);
        }

        /// <summary>Middle and size of the bike (and rider) in the stand's own space, from the mesh bounds of all parts.</summary>
        void Measure()
        {
            bool any = false;
            var b = new Bounds();
            foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) Add(ref b, ref any, mf.transform, mf.sharedMesh.bounds);
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>())
                Add(ref b, ref any, smr.transform, smr.localBounds);
            measured = any;
            if (!any) return;
            localCentre = b.center;
            localRadius = Mathf.Max(0.05f, 0.5f * Mathf.Max(b.size.x, b.size.z));
        }

        void Add(ref Bounds b, ref bool any, Transform t, Bounds local)
        {
            // The 8 corners in the stand's own space, so the current spin and tilt do not change the result
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 p = transform.InverseTransformPoint(t.TransformPoint(corner));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
    }
}
