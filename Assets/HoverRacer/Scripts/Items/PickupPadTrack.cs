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
        [Tooltip("Extra of each pad, from left to right. A pad without an entry gets a random extra at race start")]
        public List<ItemType> items = new List<ItemType>();

        /// <summary>The extra set for pad <paramref name="index"/>; false when none is set (or it doesn't work yet).</summary>
        public bool TryGetItem(int index, out ItemType type)
        {
            type = index < items.Count ? items[index] : ItemType.Turbo;
            return index < items.Count && ItemDefinition.IsImplementedType(type);
        }
    }

    /// <summary>
    /// Pickup pads of a track. Only the rows (position along the spline + sideways offset) are saved; the pads
    /// themselves are built when the race starts and sit on the road surface found by a raycast. So they follow
    /// the track when you edit it, also in banked turns, half-pipes and loops.
    /// Every pad holds one fixed extra and glows in its colour, so riders can aim for the one they want.
    /// Place rows and choose the extras with "HoverRacer/Pad Tool". An empty (refilling) pad is dark.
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
        [Tooltip("Show the extra's icon floating above each pad, turned towards the camera (one extra draw call per pad). " +
                 "Falls back to a turning diamond if the extra has no icon")]
        public bool hoverDiamonds = true;
        [Tooltip("Height of the floating icon above the road (m)")]
        public float iconHeight = 1.9f;
        [Tooltip("Size of the floating icon (m)")]
        public float iconSize = 1.3f;
        [Tooltip("Also paint the icon onto the pad itself, pointing in the driving direction")]
        public bool padDecals = true;
        [Tooltip("Colour of the painted icon on the glowing pad (white reads best on the coloured plate)")]
        public Color decalColor = new Color(1f, 1f, 1f, 0.9f);

        [Header("Look (created by the Pad Tool; fallbacks are made at runtime)")]
        public Material padMaterial;
        [Tooltip("Given to every bike's shield bubble")]
        public Material shieldMaterial;
        [Tooltip("Glow pulses per second")]
        public float pulseSpeed = 1.5f;
        [Tooltip("How much the glow pulses (0 = steady)")]
        [Range(0f, 1f)] public float pulseAmount = 0.3f;
        [Range(0f, 1f)] public float emptyBrightness = 0.15f;

        TrackGenerator track;
        Material emptyMaterial;
        // One glowing material per extra, so all pads of the same extra share it (fewer state changes)
        readonly Dictionary<ItemDefinition, Material> itemMaterials = new Dictionary<ItemDefinition, Material>();

        static readonly RaycastHit[] HitBuffer = new RaycastHit[8];

        public TrackGenerator Track => track != null ? track : (track = GetComponent<TrackGenerator>());
        public float RefillTime => refillTime;
        public Material EmptyMaterial => emptyMaterial;

        void Start()
        {
            var race = FindFirstObjectByType<RaceManager>();
            if (race == null || !race.itemsEnabled || race.Items.Count == 0) return; // no extras in this race: no pads
            Material template = padMaterial != null ? padMaterial : MakeFallbackMaterial();
            emptyMaterial = new Material(template);
            emptyMaterial.SetColor("_BaseColor", Color.white * emptyBrightness);
            BuildPads(race, template);
        }

        void Update()
        {
            // A gentle pulse, so the pads read as "alive" without changing colour
            float k = 1f - pulseAmount * 0.5f * (1f + Mathf.Sin(Time.time * pulseSpeed * 2f * Mathf.PI));
            foreach (KeyValuePair<ItemDefinition, Material> pair in itemMaterials)
                pair.Value.SetColor("_BaseColor", pair.Key.color * k);
        }

        void BuildPads(RaceManager race, Material template)
        {
            if (Track == null) return;
            var root = new GameObject("Pickup Pads").transform;
            root.SetParent(transform, false);
            foreach (PadRow row in rows)
            {
                int n = Mathf.Clamp(row.count, 1, 4);
                for (int i = 0; i < n; i++)
                {
                    // The pad's own extra; pads without one (or with an extra this race doesn't have) get a random one
                    ItemDefinition item = row.TryGetItem(i, out ItemType type) ? race.FindItem(type) : null;
                    if (item == null) item = race.RandomItem();
                    if (item == null) continue;

                    Pose pose = PadPose(Track, row, i, padSize.x + padGap);
                    PickupPad.Create(this, root, pose, item, MaterialFor(item, template));
                }
            }
        }

        Material MaterialFor(ItemDefinition item, Material template)
        {
            if (itemMaterials.TryGetValue(item, out Material m)) return m;
            m = new Material(template) { name = "Pickup Pad " + item.name };
            m.SetColor("_BaseColor", item.color);
            itemMaterials.Add(item, m);
            return m;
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
                    DrawPadGizmo(PadPose(Track, row, i, spacing), padSize, GizmoColor(row, i));
        }

        /// <summary>Colour of the pad's extra, grey when it is chosen at random.</summary>
        public static Color GizmoColor(PadRow row, int index) =>
            row.TryGetItem(index, out ItemType type) ? ItemDefinition.DefaultColor(type) : new Color(0.7f, 0.7f, 0.7f, 0.8f);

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
