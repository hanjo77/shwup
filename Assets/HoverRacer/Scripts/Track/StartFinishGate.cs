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

        [Header("Neon glow on the road")]
        [Tooltip("A soft glow pool on the road under the gate, so the neon seems to light the track. " +
                 "Real lights or baked lighting can't do this cheaply: the road mesh is built at runtime")]
        public bool showRoadGlow = true;
        [Tooltip("Additive material with a soft gradient (created by 'HoverRacer/Start Gate'). Empty = no glow")]
        public Material roadGlowMaterial;
        [Tooltip("Length of the glow pool along the track (m)")]
        [Min(1f)] public float roadGlowLength = 26f;

        const string LineName = "Checkered Line (generated)";
        const string GlowName = "Road Glow (generated)";
        GameObject lineObject, glowObject;
        Mesh lineMesh, glowMesh;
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
            if (glowObject != null) glowObject.SetActive(false);
        }

        void OnDestroy()
        {
            // The line object is a child and goes with this object; mesh and fallback material are freed here
            DestroySafe(lineMesh);
            DestroySafe(glowMesh);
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
            if (showRoadGlow) BuildGlow(t);
            else if (glowObject != null) glowObject.SetActive(false);
        }

        void BuildLine(float t)
        {
            float width = track.GetWorldFrame(t).width;
            int cols = Mathf.Max(squaresAcross * 2, track.crossSegments);
            float squaresAlong = lineDepth / Mathf.Max(0.01f, width / squaresAcross);
            // The checker texture holds 2 x 2 squares, so one texture repeat = 2 squares
            BuildStrip(ref lineObject, ref lineMesh, LineName, t, lineDepth, 1, cols, lift,
                new Vector2(squaresAcross * 0.5f, squaresAlong * 0.5f),
                lineMaterial != null ? lineMaterial : FallbackMaterial());
        }

        void BuildGlow(float t)
        {
            if (roadGlowMaterial == null) { if (glowObject != null) glowObject.SetActive(false); return; }
            // Several rows along the track, so the strip follows curves; the texture fades out towards all edges
            BuildStrip(ref glowObject, ref glowMesh, GlowName, t, roadGlowLength, 12, track.crossSegments, lift + 0.03f,
                Vector2.one, roadGlowMaterial);
        }

        /// <summary>
        /// Builds a strip lying on the road around t: <paramref name="depth"/> metres long (centred on t), as wide as the road,
        /// following its cross-section (banking, arc). UV: u across (0 .. uvScale.x), v along (0 .. uvScale.y).
        /// </summary>
        void BuildStrip(ref GameObject obj, ref Mesh mesh, string objName, float t, float depth, int rows, int cols,
            float height, Vector2 uvScale, Material material)
        {
            if (obj == null)
            {
                Transform existing = transform.Find(objName);
                obj = existing != null ? existing.gameObject : new GameObject(objName);
                // Rebuilt from the track every time, so it is never saved in the scene or the prefab
                obj.hideFlags = HideFlags.DontSave;
                obj.transform.SetParent(transform, false);
                if (!obj.TryGetComponent(out MeshFilter _)) obj.AddComponent<MeshFilter>();
                if (!obj.TryGetComponent(out MeshRenderer _)) obj.AddComponent<MeshRenderer>();
            }
            obj.SetActive(true);
            Transform lt = obj.transform;
            lt.localPosition = Vector3.zero;
            lt.localRotation = Quaternion.identity;
            lt.localScale = Vector3.one;

            if (mesh == null) mesh = new Mesh { name = objName, hideFlags = HideFlags.DontSave };
            float length = Mathf.Max(1f, track.Length);
            int stride = cols + 1;
            var verts = new Vector3[stride * (rows + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[cols * rows * 6];
            for (int i = 0; i <= rows; i++)
            {
                float along = (float)i / rows;                       // 0 = back edge, 1 = front edge
                TrackFrame f = track.GetWorldFrame(Wrap(t + (along - 0.5f) * depth / length));
                for (int j = 0; j <= cols; j++)
                {
                    float across = (float)j / cols;
                    TrackGenerator.CrossSectionPoint(f, across - 0.5f, out Vector3 p, out Vector3 n);
                    verts[i * stride + j] = lt.InverseTransformPoint(p + n * height);
                    uvs[i * stride + j] = new Vector2(across * uvScale.x, along * uvScale.y);
                }
            }
            int k = 0;
            for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
            {
                int b0 = i * stride + j, b1 = b0 + 1, f0 = b0 + stride, f1 = f0 + 1;
                // Front face points up (same winding as the road)
                tris[k++] = b0; tris[k++] = f0; tris[k++] = b1;
                tris[k++] = b1; tris[k++] = f0; tris[k++] = f1;
            }
            mesh.Clear();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = obj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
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

        /// <summary>
        /// Soft glow texture: white in the middle, fading to black towards all four edges (smooth falloff).
        /// Used with additive blending, so black adds nothing and the road shows through.
        /// </summary>
        public static Texture2D CreateGlowTexture(int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Road Glow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // 0 at the edges, 1 in the middle; across the road it stays bright longer (lights the whole width)
                float u = 1f - Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                float v = 1f - Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 2.5f)) * v * v;
                byte b = (byte)Mathf.RoundToInt(k * 255f);
                pixels[y * size + x] = new Color32(b, b, b, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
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
