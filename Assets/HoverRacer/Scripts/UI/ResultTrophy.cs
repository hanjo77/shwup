using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The spinning gold / silver / bronze trophy after the finish. Built in code (no model file):
    /// <see cref="TrophyMesh"/> turns a side profile around the up axis ("lathe", like a potter's wheel)
    /// and adds two handles. Only the trophy moves - never the camera (VR comfort).
    /// All values come from <see cref="TrophyProfile"/> and are read every frame, so tuning works live.
    /// </summary>
    [DefaultExecutionOrder(300)] // after every camera script (chase, honour lap orbit), or it trails one frame behind and shakes
    public class ResultTrophy : MonoBehaviour
    {
        /// <summary>The result panel it floats in front of (VR, desktop). Null on phones: it follows the camera.</summary>
        public Transform panel;
        /// <summary>Phones: the result panel on the screen canvas. In the honour lap view the trophy stands on its top edge.</summary>
        public RectTransform screenPanel;
        public int place = 1;

        Material material;
        Transform model;
        float shownAt;
        float spin;
        int builtSegments;

        /// <summary>Creates the trophy for a finish place (nothing when the place gets none). <paramref name="panel"/> = null on phones.</summary>
        public static ResultTrophy Show(Transform panel, int place)
        {
            TrophyProfile profile = TrophyProfile.Current;
            if (place < 1 || place > profile.maxPlace) return null;
            var go = new GameObject("Result Trophy");
            var trophy = go.AddComponent<ResultTrophy>();
            trophy.panel = panel;
            trophy.place = place;
            return trophy;
        }

        void Start()
        {
            shownAt = Time.time;
            var modelGO = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            model = modelGO.transform;
            model.SetParent(transform, false);
            var renderer = modelGO.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            material = CreateMaterial();
            renderer.sharedMaterial = material;
            Rebuild();
            // Desktop and phone: drawn over the world like the result panel (VR: stays a real object in the scene)
            DrawOnTop.Apply(gameObject);
            LateUpdate();
        }

        void Rebuild()
        {
            TrophyProfile p = TrophyProfile.Current;
            builtSegments = p.segments;
            var filter = model.GetComponent<MeshFilter>();
            if (filter.sharedMesh != null) Destroy(filter.sharedMesh);
            filter.sharedMesh = TrophyMesh.Build(builtSegments);
        }

        void LateUpdate()
        {
            if (model == null) return;
            TrophyProfile p = TrophyProfile.Current;
            if (p.segments != builtSegments) Rebuild();
            UpdateMaterial(p);

            // Where: in front of the result panel (VR, desktop) or in front of the camera (phone)
            Transform anchor = panel;
            Vector3 offset = p.offsetFromPanel;
            float height = p.height;
            if (panel == null)
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                anchor = cam.transform;
                offset = p.flatOffsetFromCamera;
                height = p.flatHeight;
            }
            // A world-space canvas and the camera both have their forward (+z) pointing away from the viewer
            Vector3 position = anchor.position + anchor.right * offset.x + anchor.up * offset.y + anchor.forward * offset.z;
            if (panel == null && screenPanel != null && RaceResultScreen.OrbitView)
            {
                // Honour lap view on phones: the panel moved up, so stand on the middle of its top edge (seen from the camera)
                var corners = new Vector3[4];
                screenPanel.GetWorldCorners(corners); // screen-space overlay: these are screen pixels
                Ray ray = Camera.main.ScreenPointToRay((corners[1] + corners[2]) * 0.5f);
                position = ray.GetPoint(offset.z) + anchor.up * 0.03f;
            }
            float age = Time.time - shownAt;
            position += anchor.up * (p.bobAmount * Mathf.Sin(age * p.bobSpeed * 2f * Mathf.PI));
            transform.position = position;

            // Upright along the anchor's up, tilted a little towards the viewer, spinning around its own axis
            Quaternion upright = Quaternion.LookRotation(-anchor.forward, anchor.up);
            spin += p.spinSpeed * Time.deltaTime;
            transform.rotation = upright * Quaternion.Euler(p.tiltTowardsViewer, 0f, 0f);
            model.localRotation = Quaternion.Euler(0f, spin, 0f);

            // Pop in: grows with a small overshoot
            float pop = p.popInTime > 0f ? Mathf.Clamp01(age / p.popInTime) : 1f;
            float scale = pop >= 1f ? 1f : 1f + 0.25f * Mathf.Sin(pop * Mathf.PI) - (1f - pop) * (1f - pop);
            transform.localScale = Vector3.one * (height * Mathf.Max(0.01f, scale));
        }

        Material CreateMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = "Trophy (runtime)" };
            m.EnableKeyword("_EMISSION");
            // Unity 6.3 URP: emission only shows with a GI flag other than None (see EmissionKeywordGuard)
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return m;
        }

        void UpdateMaterial(TrophyProfile p)
        {
            Color c = p.ColorFor(place);
            material.SetColor("_BaseColor", c);
            material.SetColor("_Color", c);
            material.SetFloat("_Metallic", p.metallic);
            material.SetFloat("_Smoothness", p.smoothness);
            material.SetFloat("_Glossiness", p.smoothness);
            material.SetColor("_EmissionColor", c * p.glow);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (model != null)
            {
                var filter = model.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
            }
        }
    }

    /// <summary>
    /// Builds the trophy mesh, 1 unit high, standing on y = 0. Kept free of scene objects so it can be tested.
    /// </summary>
    public static class TrophyMesh
    {
        /// <summary>
        /// Side profile (radius, height) from the bottom centre up the outside, over the rim and down the
        /// inside of the cup. Turning it around the y axis gives base, stem and cup in one go.
        /// </summary>
        static readonly Vector2[] Profile =
        {
            new Vector2(0f, 0f), new Vector2(0.30f, 0f), new Vector2(0.30f, 0.07f), new Vector2(0.24f, 0.09f),
            new Vector2(0.22f, 0.14f), new Vector2(0.10f, 0.17f), new Vector2(0.055f, 0.21f), new Vector2(0.045f, 0.33f),
            new Vector2(0.075f, 0.37f), new Vector2(0.13f, 0.40f), new Vector2(0.21f, 0.47f), new Vector2(0.27f, 0.58f),
            new Vector2(0.30f, 0.71f), new Vector2(0.31f, 0.84f), new Vector2(0.335f, 0.88f), new Vector2(0.30f, 0.885f),
            new Vector2(0.27f, 0.80f), new Vector2(0.23f, 0.66f), new Vector2(0.15f, 0.55f), new Vector2(0f, 0.52f),
        };

        public static Mesh Build(int segments)
        {
            segments = Mathf.Clamp(segments, 6, 128);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Lathe(vertices, triangles, segments);
            // Handles: half rings on both sides of the cup
            Handle(vertices, triangles, new Vector3(0.31f, 0.70f, 0f), 1f);
            Handle(vertices, triangles, new Vector3(-0.31f, 0.70f, 0f), -1f);

            var mesh = new Mesh { name = "Trophy" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Lathe(List<Vector3> vertices, List<int> triangles, int segments)
        {
            int start = vertices.Count;
            int rows = Profile.Length;
            for (int s = 0; s <= segments; s++) // the seam is doubled so every column has its own vertices
            {
                float a = s * 2f * Mathf.PI / segments;
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                foreach (Vector2 p in Profile) vertices.Add(new Vector3(p.x * cos, p.y, p.x * sin));
            }
            for (int s = 0; s < segments; s++)
            {
                for (int r = 0; r < rows - 1; r++)
                {
                    int a = start + s * rows + r, b = a + rows;
                    // Outward facing (profile runs upward on the outside)
                    triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                    triangles.Add(b); triangles.Add(a + 1); triangles.Add(b + 1);
                }
            }
        }

        /// <summary>A tube along a half circle in the x/y plane, bulging to the side <paramref name="side"/> (+1 right, -1 left).</summary>
        static void Handle(List<Vector3> vertices, List<int> triangles, Vector3 centre, float side)
        {
            const int along = 14, around = 8;
            const float bend = 0.12f, tube = 0.022f;
            int start = vertices.Count;
            for (int i = 0; i <= along; i++)
            {
                // From the top attachment (+90°) out to the side and back to the lower attachment (-90°)
                float t = Mathf.Lerp(90f, -90f, i / (float)along) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(t) * side, Mathf.Sin(t), 0f);
                Vector3 c = centre + dir * bend;
                for (int j = 0; j <= around; j++)
                {
                    float u = j * 2f * Mathf.PI / around;
                    vertices.Add(c + (dir * Mathf.Cos(u) + Vector3.forward * Mathf.Sin(u)) * tube);
                }
            }
            for (int i = 0; i < along; i++)
            {
                for (int j = 0; j < around; j++)
                {
                    int a = start + i * (around + 1) + j, b = a + around + 1;
                    // Mirroring the handle to the left flips the winding, so the two sides list their corners in opposite order
                    if (side > 0f) { triangles.Add(a); triangles.Add(a + 1); triangles.Add(b); triangles.Add(a + 1); triangles.Add(b + 1); triangles.Add(b); }
                    else { triangles.Add(a); triangles.Add(b); triangles.Add(a + 1); triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1); }
                }
            }
        }
    }
}
