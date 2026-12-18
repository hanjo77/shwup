using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Small glowing model of the chosen track in the menu, turning slowly like the bike on its turntable.
    /// Drawn from the <see cref="TrackLayout"/> baked into each <see cref="TrackDefinition"/>
    /// ("HoverRacer/Bake Track Models for Menu"), so no track scene has to be loaded - cheap on Quest.
    /// When the track changes, the old model fades out while the new one fades in.
    /// The player can turn and tip it by hand, see <see cref="MenuSpinner"/>.
    /// </summary>
    public class TrackHologram : MenuSpinner
    {
        [Header("Look")]
        [Tooltip("Size of the longest side of the model (m)")]
        [Min(0.1f)] public float size = 1.6f;
        [Tooltip("Road surface (see-through)")]
        public Color roadColor = new Color(0.1f, 0.9f, 1f, 0.3f);
        [Tooltip("Side walls")]
        public Color edgeColor = new Color(1f, 0.15f, 0.75f, 0.9f);
        [Tooltip("Height of the side walls in track metres (before shrinking)")]
        public float wallHeight = 2.5f;
        [Tooltip("Heights are stretched by this, so flat tracks still show their hills and crossings")]
        [Range(1f, 4f)] public float heightBoost = 1.5f;
        [Tooltip("Opacity of the model while the chosen track is locked")]
        [Range(0f, 1f)] public float lockedAlpha = 0.35f;

        [Header("Track model")]
        [Tooltip("Cross-fade time when the track changes (s)")]
        [Range(0.05f, 2f)] public float fadeTime = 0.4f;

        class Model
        {
            public Transform transform;
            public Material road, edge;
            public float alpha, target;
            public Mesh mesh;
        }

        readonly List<Model> models = new List<Model>();
        TrackDefinition shown;
        bool shownLocked;

        protected override Vector3 GrabCentre => transform.position;
        protected override float ModelRadius => size * 0.5f * transform.lossyScale.x;
        protected override Vector3 ViewRight => transform.right; // the model always faces the viewer
        protected override bool Grabbable => base.Grabbable && shown != null && models.Count > 0 && models[models.Count - 1].target > 0f;

        /// <summary>Shows this track (cross-fades from the one shown before). Null hides the model.</summary>
        public void Show(TrackDefinition track, bool locked)
        {
            if (track == shown && locked == shownLocked && models.Count > 0 && models[models.Count - 1].target > 0f) return;
            foreach (Model m in models) m.target = 0f; // fade out what is there
            shown = track;
            shownLocked = locked;
            if (track == null || track.layout == null || !track.layout.IsValid) return;
            Model model = Build(track.layout);
            model.target = locked ? lockedAlpha : 1f;
            models.Add(model);
        }

        /// <summary>Fades the model out (other menu pages).</summary>
        public void Hide()
        {
            foreach (Model m in models) m.target = 0f;
            shown = null;
        }

        void Update()
        {
            // Face the viewer, tilted back so the far side rises; the model turns around its own up axis
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 toViewer = Vector3.ProjectOnPlane(cam.transform.position - transform.position, Vector3.up);
                if (toViewer.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(-toViewer, Vector3.up) * Quaternion.Euler(-CurrentTilt, 0f, 0f);
            }
            UpdateSpin();

            float step = Time.deltaTime / Mathf.Max(0.01f, fadeTime);
            for (int i = models.Count - 1; i >= 0; i--)
            {
                Model m = models[i];
                m.alpha = Mathf.MoveTowards(m.alpha, m.target, step);
                if (m.alpha <= 0f && m.target <= 0f)
                {
                    Destroy(m.transform.gameObject);
                    Destroy(m.road);
                    Destroy(m.edge);
                    Destroy(m.mesh);
                    models.RemoveAt(i);
                    continue;
                }
                SetAlpha(m.road, roadColor, m.alpha);
                SetAlpha(m.edge, edgeColor, m.alpha);
                m.transform.localRotation = Quaternion.Euler(0f, spin, 0f);
                // Grows in while fading in, shrinks a little while fading out
                m.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(m.alpha / Mathf.Max(0.01f, m.target > 0f ? m.target : 1f)));
            }
        }

        static void SetAlpha(Material material, Color color, float alpha)
        {
            color.a *= alpha;
            material.SetColor("_BaseColor", color);
            material.color = color;
        }

        Model Build(TrackLayout layout)
        {
            var go = new GameObject("Track Model", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            Mesh mesh = TrackHologramMesh.Build(layout, size, wallHeight, heightBoost);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            Material road = MakeMaterial(roadColor);
            Material edge = MakeMaterial(edgeColor);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { road, edge };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var model = new Model { transform = go.transform, road = road, edge = edge, mesh = mesh, alpha = 0f };
            SetAlpha(road, roadColor, 0f);
            SetAlpha(edge, edgeColor, 0f);
            return model;
        }

        static Material MakeMaterial(Color color)
        {
            // Same see-through URP Unlit as the ghost (Resources/GhostMaterial keeps the shader in the Quest build)
            Material m = GhostRace.CreateGhostMaterial(color);
            m.name = "Track Model (runtime)";
            m.SetFloat("_Cull", 0f); // both sides: the model turns
            return m;
        }

        void OnDestroy()
        {
            foreach (Model m in models)
            {
                if (m.road != null) Destroy(m.road);
                if (m.edge != null) Destroy(m.edge);
                if (m.mesh != null) Destroy(m.mesh);
            }
        }
    }

    /// <summary>Builds the model mesh from a <see cref="TrackLayout"/>: submesh 0 = road surface, submesh 1 = side walls.</summary>
    public static class TrackHologramMesh
    {
        public static Mesh Build(TrackLayout layout, float size, float wallHeight, float heightBoost)
        {
            int n = layout.centre.Length;
            // Centre the model and shrink it so its longest side is 'size'
            Bounds bounds = new Bounds(layout.centre[0], Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                bounds.Encapsulate(layout.centre[i] + layout.right[i]);
                bounds.Encapsulate(layout.centre[i] - layout.right[i]);
            }
            float longest = Mathf.Max(bounds.size.x, bounds.size.z, bounds.size.y * heightBoost, 1f);
            float scale = size / longest;
            Vector3 Map(Vector3 p)
            {
                Vector3 local = p - bounds.center;
                local.y *= heightBoost;
                return local * scale;
            }

            var vertices = new List<Vector3>();
            var roadTris = new List<int>();
            var edgeTris = new List<int>();
            int segments = layout.closed ? n : n - 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = layout.centre[i], r = layout.right[i], u = layout.up[i].normalized * wallHeight;
                vertices.Add(Map(c - r));     // 0 left edge
                vertices.Add(Map(c + r));     // 1 right edge
                vertices.Add(Map(c - r + u)); // 2 left wall top
                vertices.Add(Map(c + r + u)); // 3 right wall top
            }
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % n;
                if (!layout.road[i] || !layout.road[j]) continue; // jump gap: no road
                int a = i * 4, b = j * 4;
                Quad(roadTris, a + 0, a + 1, b + 1, b + 0);
                Quad(edgeTris, a + 0, a + 2, b + 2, b + 0);
                Quad(edgeTris, a + 1, b + 1, b + 3, a + 3);
            }
            var mesh = new Mesh { name = "Track Model" };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(roadTris, 0);
            mesh.SetTriangles(edgeTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Quad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }
    }
}
