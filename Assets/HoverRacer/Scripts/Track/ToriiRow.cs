using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// A row of simple neon torii gates over the track, like the gate tunnels of Fushimi Inari in Kyoto.
    /// The gates are built from basic shapes as children of this object ("Rebuild Gates" in the component menu,
    /// or HoverRacer › Torii Gates). They have no colliders and are combined by static batching, so a long row
    /// costs only a few draw calls. Each gate is about 250 triangles.
    /// </summary>
    [DisallowMultipleComponent]
    public class ToriiRow : MonoBehaviour
    {
        [Tooltip("Track to follow. Empty = the first track in the scene")]
        public TrackGenerator track;

        [Header("Placement")]
        [Tooltip("Distance between two gates along the track (m). Very small values flash past quickly at full speed - " +
                 "keep it above ~15 m for VR comfort")]
        [Min(5f)] public float spacing = 30f;
        [Tooltip("No gates this close to the lap line (m), so the start gate stands alone")]
        [Min(0f)] public float keepClearAroundLapLine = 25f;
        [Tooltip("Skip track parts that are curved more than this (degrees): half-pipes and tubes get no gates")]
        [Range(0f, 180f)] public float maxArc = 60f;

        [Header("Shape")]
        [Tooltip("Space between the road edge and each pillar (m)")]
        [Min(0f)] public float sideMargin = 2f;
        [Tooltip("Height of the top beam above the road (m)")]
        [Min(3f)] public float height = 9f;
        [Tooltip("How far the pillars reach below the road (m) - the road floats, so the pillars go down a bit")]
        [Min(0f)] public float pillarDepth = 4f;
        [Tooltip("Thickness of the pillars (m)")]
        [Min(0.1f)] public float pillarThickness = 0.8f;

        [Header("Materials")]
        [Tooltip("Body of the gates (e.g. Content/Gates/Gate_Lacquer)")]
        public Material bodyMaterial;
        [Tooltip("Glowing edges (e.g. Generated/Pylon, the neon of the pylons)")]
        public Material neonMaterial;

        /// <summary>Removes the old gates and builds a new row along the whole track.</summary>
        [ContextMenu("Rebuild Gates")]
        public void Rebuild()
        {
            if (track == null) track = FindFirstObjectByType<TrackGenerator>();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            if (track == null || track.Spline == null || track.Spline.Count < 2) return;

            float length = track.Length;
            int count = Mathf.Max(1, Mathf.FloorToInt(length / spacing));
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float distToLine = Mathf.Min(t * length, track.IsClosed ? (1f - t) * length : float.MaxValue);
                if (distToLine < keepClearAroundLapLine) continue;
                if (track.IsGap(t)) continue; // no gate standing on thin air
                TrackFrame f = track.GetWorldFrame(t);
                if (f.arc > maxArc) continue;
                BuildGate(i, f);
            }
        }

        void BuildGate(int index, TrackFrame f)
        {
            var gate = new GameObject("Torii " + index).transform;
            gate.SetParent(transform, false);
            gate.SetPositionAndRotation(f.position, Quaternion.LookRotation(f.forward, f.up));

            float w = f.width * 0.5f + sideMargin + pillarThickness * 0.5f; // pillar centre from the road centre
            float p = pillarThickness;
            float pillarLength = height + pillarDepth;
            float pillarCentre = (height - pillarDepth) * 0.5f;
            var parts = new List<GameObject>();

            for (int side = -1; side <= 1; side += 2)
            {
                parts.Add(Part(gate, PrimitiveType.Cylinder, "Pillar", new Vector3(side * w, pillarCentre, 0f),
                    new Vector3(p, pillarLength * 0.5f, p), bodyMaterial));
                // Neon strip on the inner side of the pillar, facing the road
                parts.Add(Part(gate, PrimitiveType.Cube, "Neon Pillar", new Vector3(side * (w - p * 0.5f - 0.05f), height * 0.5f, 0f),
                    new Vector3(0.12f, height - 1f, 0.12f), neonMaterial));
            }
            // Kasagi (top beam, wider than the pillars) and nuki (tie beam)
            parts.Add(Part(gate, PrimitiveType.Cube, "Top Beam", new Vector3(0f, height + 0.3f, 0f),
                new Vector3(2f * w + 3f, 0.6f, 1f), bodyMaterial));
            parts.Add(Part(gate, PrimitiveType.Cube, "Tie Beam", new Vector3(0f, height - 1.6f, 0f),
                new Vector3(2f * w + 1.2f, 0.4f, 0.45f), bodyMaterial));
            // Neon along the top beam (front and back) and under the tie beam
            parts.Add(Part(gate, PrimitiveType.Cube, "Neon Top Front", new Vector3(0f, height + 0.65f, -0.55f),
                new Vector3(2f * w + 3f, 0.12f, 0.12f), neonMaterial));
            parts.Add(Part(gate, PrimitiveType.Cube, "Neon Top Back", new Vector3(0f, height + 0.65f, 0.55f),
                new Vector3(2f * w + 3f, 0.12f, 0.12f), neonMaterial));
            parts.Add(Part(gate, PrimitiveType.Cube, "Neon Tie Beam", new Vector3(0f, height - 1.85f, 0f),
                new Vector3(2f * w - p, 0.12f, 0.12f), neonMaterial));

#if UNITY_EDITOR
            // The gates never move: static batching draws all gates with the same material together
            foreach (GameObject part in parts)
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(part, UnityEditor.StaticEditorFlags.BatchingStatic);
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(gate.gameObject, UnityEditor.StaticEditorFlags.BatchingStatic);
#endif
        }

        static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider c = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
