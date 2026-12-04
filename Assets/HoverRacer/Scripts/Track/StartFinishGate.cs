using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer
{
    /// <summary>
    /// Start/finish gate: places this object (your gate model, e.g. the "Cyberpunk Start Gate" prefab) on the lap line
    /// and lays a checkered line across the road below it. The line follows the road's shape (banking, half-pipes)
    /// and is rebuilt when the track changes. Laps are counted where the spline starts (t = 0), so that is where the
    /// gate goes by default. Design the gate freely: every child object is yours; this script only moves and scales the root.
    /// The gate has no colliders - bikes fly through it.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class StartFinishGate : MonoBehaviour
    {
        [Tooltip("Track to sit on. Empty = the first track in the scene")]
        public TrackGenerator track;
        [Tooltip("On = always sits on the lap line (spline start, t = 0). Off = stays where you put it; the line goes below it")]
        public bool followLapLine = true;
        [Tooltip("Height above the road centre (m)")]
        public float heightOffset = 0f;

        [Header("Size")]
        [Tooltip("Scale the whole gate evenly so its opening matches the road width (+ margin)")]
        public bool fitToTrackWidth = true;
        [Tooltip("Clear width of the gate model at scale 1 (m) - the distance between the inner sides of the pillars")]
        [Min(1f)] public float referenceWidth = 16f;
        [Tooltip("Extra space between the road edge and each pillar (m)")]
        [Min(0f)] public float sideMargin = 1.5f;

        [Header("Checkered line")]
        public bool showLine = true;
        [Tooltip("Material of the line (created by 'HoverRacer/Start Gate'). Empty = a plain checker made at runtime")]
        public Material lineMaterial;
        [Tooltip("Length of the line along the track (m)")]
        [Min(0.2f)] public float lineDepth = 3f;
        [Tooltip("Number of squares across the road")]
        [Range(2, 64)] public int squaresAcross = 12;
        [Tooltip("Height of the line above the road (m), so it doesn't flicker with the road surface")]
        [Range(0.005f, 0.2f)] public float lift = 0.03f;

        const string LineName = "Checkered Line (generated)";
        GameObject lineObject;
        Mesh lineMesh;
        Material fallbackMaterial;
        bool dirty = true;
        float nextEditorCheck;

        void OnEnable()
        {
            Spline.Changed += OnSplineChanged;
            dirty = true;
            Refresh();
        }

        void OnDisable()
        {
            Spline.Changed -= OnSplineChanged;
            // Only hidden here: destroying children while Unity disables the hierarchy (closing a scene) is not allowed
            if (lineObject != null) lineObject.SetActive(false);
        }

        void OnDestroy()
        {
            // The line object is a child and goes with this object; mesh and fallback material are freed here
            DestroySafe(lineMesh);
            DestroySafe(fallbackMaterial != null ? fallbackMaterial.mainTexture : null);
            DestroySafe(fallbackMaterial);
        }

        void OnValidate() => dirty = true;

        void OnSplineChanged(Spline changed, int knotIndex, SplineModification modification)
        {
            if (track != null && changed == track.Spline) dirty = true;
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                if (dirty) Refresh();
                return;
            }
            // In the editor the track can change through the Inspector (width, bank ...) without an event:
            // check a few times per second. Update only runs in edit mode when something in the scene changes.
            if (dirty || Time.realtimeSinceStartup > nextEditorCheck)
            {
                nextEditorCheck = Time.realtimeSinceStartup + 0.25f;
                Refresh();
            }
        }

        /// <summary>Moves the gate onto the track and rebuilds the line.</summary>
        [ContextMenu("Refresh Now")]
        public void Refresh()
        {
            dirty = false;
            if (track == null) track = FindFirstObjectByType<TrackGenerator>();
            if (track == null || track.Spline == null || track.Spline.Count < 2) return;

            float t = followLapLine ? 0f : track.GetNearestT(transform.position, out _);
            TrackFrame f = track.GetWorldFrame(t);

            if (followLapLine)
            {
                Vector3 pos = f.position + f.up * heightOffset;
                Quaternion rot = Quaternion.LookRotation(f.forward, f.up);
                if ((transform.position - pos).sqrMagnitude > 1e-6f || Quaternion.Angle(transform.rotation, rot) > 0.01f)
                    transform.SetPositionAndRotation(pos, rot);
            }
            if (fitToTrackWidth)
            {
                float s = (f.width + 2f * sideMargin) / referenceWidth;
                if (Mathf.Abs(transform.localScale.x - s) > 1e-4f || transform.localScale.y != transform.localScale.x)
                    transform.localScale = Vector3.one * s;
            }

            if (showLine) BuildLine(t);
            else if (lineObject != null) lineObject.SetActive(false);
        }

        void BuildLine(float t)
        {
            if (lineObject == null)
            {
                Transform existing = transform.Find(LineName);
                lineObject = existing != null ? existing.gameObject : new GameObject(LineName);
                // Rebuilt from the track every time, so it is never saved in the scene or the prefab
                lineObject.hideFlags = HideFlags.DontSave;
                lineObject.transform.SetParent(transform, false);
                if (!lineObject.TryGetComponent(out MeshFilter _)) lineObject.AddComponent<MeshFilter>();
                if (!lineObject.TryGetComponent(out MeshRenderer _)) lineObject.AddComponent<MeshRenderer>();
            }
            lineObject.SetActive(true);
            Transform lt = lineObject.transform;
            lt.localPosition = Vector3.zero;
            lt.localRotation = Quaternion.identity;
            lt.localScale = Vector3.one;

            if (lineMesh == null) lineMesh = new Mesh { name = "Checkered Line", hideFlags = HideFlags.DontSave };
            float length = Mathf.Max(1f, track.Length);
            float dt = lineDepth * 0.5f / length;
            TrackFrame back = track.GetWorldFrame(Wrap(t - dt));
            TrackFrame front = track.GetWorldFrame(Wrap(t + dt));
            float width = track.GetWorldFrame(t).width;
            int cols = Mathf.Max(squaresAcross * 2, track.crossSegments);
            float rows = lineDepth / Mathf.Max(0.01f, width / squaresAcross); // squares along the track

            var verts = new Vector3[(cols + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[cols * 6];
            for (int j = 0; j <= cols; j++)
            {
                float s = (float)j / cols - 0.5f;
                TrackGenerator.CrossSectionPoint(back, s, out Vector3 pb, out Vector3 nb);
                TrackGenerator.CrossSectionPoint(front, s, out Vector3 pf, out Vector3 nf);
                verts[j * 2] = lt.InverseTransformPoint(pb + nb * lift);
                verts[j * 2 + 1] = lt.InverseTransformPoint(pf + nf * lift);
                // The checker texture holds 2 x 2 squares, so one texture repeat = 2 squares
                float u = (float)j / cols * squaresAcross * 0.5f;
                uvs[j * 2] = new Vector2(u, 0f);
                uvs[j * 2 + 1] = new Vector2(u, rows * 0.5f);
            }
            for (int j = 0; j < cols; j++)
            {
                int b0 = j * 2, f0 = b0 + 1, b1 = b0 + 2, f1 = b0 + 3;
                // Front face points up (same winding as the road)
                tris[j * 6] = b0; tris[j * 6 + 1] = f0; tris[j * 6 + 2] = b1;
                tris[j * 6 + 3] = b1; tris[j * 6 + 4] = f0; tris[j * 6 + 5] = f1;
            }
            lineMesh.Clear();
            lineMesh.vertices = verts;
            lineMesh.uv = uvs;
            lineMesh.triangles = tris;
            lineMesh.RecalculateNormals();
            lineMesh.RecalculateBounds();

            lineObject.GetComponent<MeshFilter>().sharedMesh = lineMesh;
            var mr = lineObject.GetComponent<MeshRenderer>();
            mr.sharedMaterial = lineMaterial != null ? lineMaterial : FallbackMaterial();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        float Wrap(float t) => track.IsClosed ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);

        Material FallbackMaterial()
        {
            if (fallbackMaterial != null) return fallbackMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            fallbackMaterial = new Material(shader) { name = "Checker (runtime)", hideFlags = HideFlags.DontSave };
            Texture2D tex = CreateCheckerTexture();
            tex.hideFlags = HideFlags.DontSave;
            fallbackMaterial.mainTexture = tex;
            return fallbackMaterial;
        }

        /// <summary>A 2 x 2 black/white checker, repeated across the line (point filter = sharp edges).</summary>
        public static Texture2D CreateCheckerTexture()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "Checker",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            Color32 w = new Color32(235, 235, 235, 255), b = new Color32(15, 15, 18, 255);
            tex.SetPixels32(new[] { w, b, b, w });
            tex.Apply(false);
            return tex;
        }

        static void DestroySafe(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}
