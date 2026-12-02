using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>One row of pickup pads across the road.</summary>
    [System.Serializable]
    public class PadRow
    {
        [Tooltip("Position along the track (0..1, like the race start)")]
        [Range(0f, 1f)] public float t;
        [Tooltip("Pads side by side")]
        [Range(1, 4)] public int count = 3;
        [Tooltip("Sideways shift of the whole row (m, + = right)")]
        public float lateral;
    }

    /// <summary>
    /// Pickup pads of a track. Only the rows (position along the spline + sideways offset) are saved; the pads
    /// themselves are built when the race starts and sit on the road surface found by a raycast. So they follow
    /// the track when you edit it, also in banked turns, half-pipes and loops.
    /// Place rows with "HoverRacer/Pad Tool". Pads cycle through the ZX Spectrum colours; an empty pad is dark.
    /// </summary>
    [RequireComponent(typeof(TrackGenerator))]
    public class PickupPadTrack : MonoBehaviour
    {
        public List<PadRow> rows = new List<PadRow>();

        [Header("Pads")]
        [Tooltip("Size of one pad (m): width across the road, length along it")]
        public Vector2 padSize = new Vector2(2.4f, 2.4f);
        [Tooltip("Gap between two pads of a row (m)")]
        public float padGap = 1.2f;
        [Tooltip("Seconds a pad stays empty after a bike took its extra")]
        public float refillTime = 3f;
        [Tooltip("Height of the trigger zone above the road (m) - must reach the hovering bike")]
        public float triggerHeight = 3f;
        [Tooltip("Show a turning diamond above each pad (one extra draw call per pad)")]
        public bool hoverDiamonds = true;

        [Header("Look (created by the Pad Tool; fallbacks are made at runtime)")]
        public Material padMaterial;
        [Tooltip("Given to every bike's shield bubble")]
        public Material shieldMaterial;
        [Tooltip("Colour changes per second")]
        public float colourCycleSpeed = 2f;
        [Range(0f, 1f)] public float emptyBrightness = 0.15f;

        TrackGenerator track;
        RaceManager race;
        Material activeMaterial, emptyMaterial;
        readonly List<PickupPad> pads = new List<PickupPad>();

        static readonly RaycastHit[] HitBuffer = new RaycastHit[8];
        static readonly SpectrumColor[] Cycle =
            { SpectrumColor.Magenta, SpectrumColor.Cyan, SpectrumColor.Yellow, SpectrumColor.Green, SpectrumColor.Red, SpectrumColor.Blue };

        public TrackGenerator Track => track != null ? track : (track = GetComponent<TrackGenerator>());
        public float RefillTime => refillTime;
        public Material ActiveMaterial => activeMaterial;
        public Material EmptyMaterial => emptyMaterial;

        void Start()
        {
            race = FindFirstObjectByType<RaceManager>();
            activeMaterial = padMaterial != null ? new Material(padMaterial) : MakeFallbackMaterial();
            emptyMaterial = new Material(activeMaterial);
            emptyMaterial.SetColor("_BaseColor", Color.white * emptyBrightness);
            BuildPads();
        }

        void Update()
        {
            if (activeMaterial == null) return;
            // Step through the palette like an old 8-bit attract screen
            float f = Time.time * colourCycleSpeed;
            int i = Mathf.FloorToInt(f);
            Color a = SpectrumPalette.ToColor(Cycle[i % Cycle.Length], true);
            Color b = SpectrumPalette.ToColor(Cycle[(i + 1) % Cycle.Length], true);
            activeMaterial.SetColor("_BaseColor", Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, f - i)));
        }

        /// <summary>Hands out an extra for this bike, chosen by its race position. Null when there are no extras.</summary>
        public ItemDefinition PickItemFor(HoverbikeController bike)
        {
            if (race == null) return null;
            return race.PickItemFor(bike);
        }

        void BuildPads()
        {
            if (Track == null) return;
            var root = new GameObject("Pickup Pads").transform;
            root.SetParent(transform, false);
            foreach (PadRow row in rows)
            {
                int n = Mathf.Clamp(row.count, 1, 4);
                for (int i = 0; i < n; i++)
                {
                    Pose pose = PadPose(Track, row, i, padSize.x + padGap);
                    pads.Add(PickupPad.Create(this, root, pose));
                }
            }
        }

        /// <summary>Lateral offset of pad i in a row of <paramref name="count"/> pads.</summary>
        public static float PadOffset(PadRow row, int index, float spacing) =>
            row.lateral + (index - (Mathf.Clamp(row.count, 1, 4) - 1) * 0.5f) * spacing;

        /// <summary>
        /// Where pad <paramref name="index"/> of a row sits: on the road surface (raycast), facing along the track.
        /// Works in edit mode too (for the gizmos and the Pad Tool preview).
        /// </summary>
        public static Pose PadPose(TrackGenerator track, PadRow row, int index, float spacing)
        {
            TrackFrame f = track.GetWorldFrame(Mathf.Repeat(row.t, 1f));
            float offset = PadOffset(row, index, spacing);
            Vector3 guess = f.position + f.right * offset;
            Vector3 up = f.up;
            // Curved roads (arc > 0) rise towards the edges: look for the real surface from above
            Vector3 from = guess + up * 4f;
            int n = Physics.RaycastNonAlloc(from, -up, HitBuffer, 12f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = HitBuffer[i];
                if (hit.rigidbody != null || hit.distance >= best) continue; // skip bikes standing on the grid
                best = hit.distance;
                guess = hit.point;
                up = hit.normal;
            }
            Vector3 forward = Vector3.ProjectOnPlane(f.forward, up).normalized;
            if (forward.sqrMagnitude < 1e-4f) forward = f.forward;
            return new Pose(guess, Quaternion.LookRotation(forward, up));
        }

        Material MakeFallbackMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = "Pickup Pad (runtime)" };
            m.SetColor("_BaseColor", Color.magenta);
            return m;
        }

        void OnDrawGizmos()
        {
            if (Track == null || Track.Spline == null) return;
            float spacing = padSize.x + padGap;
            foreach (PadRow row in rows)
                for (int i = 0; i < Mathf.Clamp(row.count, 1, 4); i++)
                    DrawPadGizmo(PadPose(Track, row, i, spacing), padSize, new Color(1f, 0f, 1f, 0.8f));
        }

        /// <summary>Outline of one pad (also used by the Pad Tool preview).</summary>
        public static void DrawPadGizmo(Pose pose, Vector2 size, Color color)
        {
            Gizmos.color = color;
            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(pose.position + pose.up * 0.1f, pose.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 0.05f, size.y));
            Gizmos.DrawLine(new Vector3(0f, 0f, -size.y * 0.3f), new Vector3(0f, 0f, size.y * 0.3f)); // driving direction
            Gizmos.matrix = old;
        }
    }
}
