using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer
{
    /// <summary>Einstellungen pro Spline-Knoten. Zwischen den Knoten wird weich überblendet.</summary>
    [Serializable]
    public class TrackSection
    {
        [Tooltip("Streckenbreite in Metern (bei Wölbung = Bogenlänge des Querschnitts)")]
        [Min(2f)] public float width = 14f;
        [Tooltip("Neigung in Grad. Positiv = rechte Kante tiefer (für Rechtskurven), negativ für Linkskurven")]
        [Range(-90f, 90f)] public float bank = 0f;
        [Tooltip("Wölbung des Querschnitts in Grad: 0 = flach, 180 = Halfpipe, 360 = geschlossene Röhre")]
        [Range(0f, 360f)] public float arc = 0f;
        [Tooltip("Höhe der Leuchtbanden (werden bei starker Wölbung automatisch flacher)")]
        [Min(0f)] public float wallHeight = 1.2f;

        public TrackSection Clone() => (TrackSection)MemberwiseClone();
    }

    /// <summary>Lage und Querschnitt der Strecke an einer Stelle.</summary>
    public struct TrackFrame
    {
        public Vector3 position; // Mitte der Fahrbahn (tiefster Punkt bei Wölbung)
        public Vector3 forward;
        public Vector3 up;       // Fahrbahn-Normale in der Mitte (inkl. Neigung)
        public Vector3 right;
        public float width;
        public float arc;
        public float wallHeight;
    }

    /// <summary>
    /// Erzeugt aus einer Spline ein Streckenmesh mit Leuchtbanden + Collider - live im Editor.
    /// Bedienung: Knoten der Spline in der Szene verschieben (Spline-Werkzeug),
    /// pro Knoten unter "Sections" Breite, Neigung, Wölbung und Bandenhöhe einstellen.
    /// Submesh 0 = Fahrbahn, Submesh 1 = Banden (zwei Materialien im MeshRenderer).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SplineContainer), typeof(MeshFilter), typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshCollider))]
    public class TrackGenerator : MonoBehaviour
    {
        [Tooltip("Länge eines Mesh-Abschnitts entlang der Strecke (m). Kleiner = runder, aber mehr Polygone")]
        [Range(0.5f, 10f)] public float segmentLength = 2f;
        [Tooltip("Unterteilungen quer zur Fahrbahn")]
        [Range(2, 64)] public int crossSegments = 24;
        [Tooltip("UV-Länge entlang der Strecke (m pro Texturwiederholung)")]
        public float uvLength = 8f;
        [Tooltip("Eine Einstellung pro Spline-Knoten (wird automatisch angepasst)")]
        public List<TrackSection> sections = new List<TrackSection>();

        SplineContainer container;
        Mesh mesh;
        bool rebuildQueued;

        public SplineContainer Container => container != null ? container : (container = GetComponent<SplineContainer>());
        public Spline Spline => Container != null ? Container.Spline : null;
        public float Length => Spline != null ? Spline.GetLength() * transform.lossyScale.x : 0f;
        public bool IsClosed => Spline != null && Spline.Closed;

        void OnEnable()
        {
            UnityEngine.Splines.Spline.Changed += OnSplineChanged;
            Rebuild();
        }

        void OnDisable()
        {
            UnityEngine.Splines.Spline.Changed -= OnSplineChanged;
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        void OnSplineChanged(Spline changed, int knotIndex, SplineModification modification)
        {
            if (changed == Spline) QueueRebuild();
        }

        void OnValidate() => QueueRebuild();

        void QueueRebuild()
        {
#if UNITY_EDITOR
            // Meshes/Collider dürfen nicht direkt in OnValidate verändert werden -> kurz verzögern
            if (rebuildQueued) return;
            rebuildQueued = true;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                rebuildQueued = false;
                if (this != null && isActiveAndEnabled) Rebuild();
            };
#else
            Rebuild();
#endif
        }

        /// <summary>Sorgt dafür, dass es genau eine Section pro Knoten gibt.</summary>
        public void SyncSections()
        {
            Spline s = Spline;
            int count = s != null ? s.Count : 0;
            while (sections.Count < count)
                sections.Add(sections.Count > 0 ? sections[sections.Count - 1].Clone() : new TrackSection());
            while (sections.Count > count && sections.Count > 0)
                sections.RemoveAt(sections.Count - 1);
        }

        // ---------------------------------------------------------------- Abfragen

        /// <summary>Streckenlage bei t (0..1) im lokalen Raum des Track-Objekts.</summary>
        public TrackFrame GetLocalFrame(float t)
        {
            Spline s = Spline;
            var f = new TrackFrame();
            s.Evaluate(t, out float3 p, out float3 tan, out float3 upv);

            Vector3 fwd = ((Vector3)tan).normalized;
            if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;
            Vector3 up = ((Vector3)upv).sqrMagnitude > 1e-6f ? (Vector3)upv : Vector3.up;
            Vector3 right = Vector3.Cross(up, fwd);
            if (right.sqrMagnitude < 1e-6f) right = Vector3.Cross(Vector3.up, fwd);
            right.Normalize();
            up = Vector3.Cross(fwd, right).normalized;

            SampleSection(t, out float width, out float bank, out float arc, out float wall);
            Quaternion bankRot = Quaternion.AngleAxis(-bank, fwd);

            f.position = p;
            f.forward = fwd;
            f.up = bankRot * up;
            f.right = bankRot * right;
            f.width = width;
            f.arc = arc;
            f.wallHeight = wall * Mathf.Clamp01(1f - arc / 180f);
            return f;
        }

        /// <summary>Streckenlage bei t (0..1) in Weltkoordinaten.</summary>
        public TrackFrame GetWorldFrame(float t)
        {
            TrackFrame f = GetLocalFrame(t);
            f.position = transform.TransformPoint(f.position);
            f.forward = transform.TransformDirection(f.forward);
            f.up = transform.TransformDirection(f.up);
            f.right = transform.TransformDirection(f.right);
            return f;
        }

        /// <summary>Nächstgelegene Stelle (t 0..1) auf der Strecke zu einem Weltpunkt.</summary>
        public float GetNearestT(Vector3 worldPos, out float distance)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            SplineUtility.GetNearestPoint(Spline, (float3)local, out float3 nearest, out float t);
            distance = Vector3.Distance(transform.TransformPoint((Vector3)nearest), worldPos);
            return t;
        }

        void SampleSection(float t, out float width, out float bank, out float arc, out float wall)
        {
            SyncSections();
            Spline s = Spline;
            int count = sections.Count;
            if (count == 0)
            {
                var d = new TrackSection();
                width = d.width; bank = d.bank; arc = d.arc; wall = d.wallHeight;
                return;
            }

            float k = s.ConvertIndexUnit(t, PathIndexUnit.Normalized, PathIndexUnit.Knot);
            int i0 = Mathf.FloorToInt(k);
            float frac = Mathf.SmoothStep(0f, 1f, k - i0);
            int i1;
            if (s.Closed)
            {
                i0 = ((i0 % count) + count) % count;
                i1 = (i0 + 1) % count;
            }
            else
            {
                i0 = Mathf.Clamp(i0, 0, count - 1);
                i1 = Mathf.Min(i0 + 1, count - 1);
            }

            TrackSection a = sections[i0], b = sections[i1];
            width = Mathf.Lerp(a.width, b.width, frac);
            bank = Mathf.Lerp(a.bank, b.bank, frac);
            arc = Mathf.Lerp(a.arc, b.arc, frac);
            wall = Mathf.Lerp(a.wallHeight, b.wallHeight, frac);
        }

        /// <summary>Punkt + Normale auf dem Querschnitt. s = -0.5 (linker Rand) .. 0.5 (rechter Rand).</summary>
        static void CrossSectionPoint(in TrackFrame f, float s, out Vector3 point, out Vector3 normal)
        {
            if (f.arc < 1f)
            {
                point = f.position + f.right * (s * f.width);
                normal = f.up;
                return;
            }
            // Kreisbogen mit konstanter Bogenlänge = Breite. Mittelpunkt liegt über der Fahrbahn.
            float arcRad = f.arc * Mathf.Deg2Rad;
            float radius = f.width / arcRad;
            Vector3 center = f.position + f.up * radius;
            float a = s * arcRad;
            point = center + (-f.up * Mathf.Cos(a) + f.right * Mathf.Sin(a)) * radius;
            normal = (center - point) / radius;
        }

        // ---------------------------------------------------------------- Mesh bauen

        public void Rebuild()
        {
            Spline s = Spline;
            var filter = GetComponent<MeshFilter>();
            var collider = GetComponent<MeshCollider>();

            if (mesh == null)
            {
                mesh = new Mesh { name = "Track (generiert)", hideFlags = HideFlags.DontSave };
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.Clear();

            if (s == null || s.Count < 2)
            {
                filter.sharedMesh = mesh;
                return;
            }
            SyncSections();

            float length = s.GetLength();
            int rings = Mathf.Max(8, Mathf.CeilToInt(length / segmentLength));
            int cols = crossSegments;

            var verts = new List<Vector3>((rings + 1) * (cols + 5));
            var uvs = new List<Vector2>(verts.Capacity);
            var roadTris = new List<int>(rings * cols * 6);
            var wallTris = new List<int>(rings * 12);

            // Fahrbahn: Gitter (rings+1) x (cols+1)
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                TrackFrame f = GetLocalFrame(t);
                float v = t * length / uvLength;
                for (int j = 0; j <= cols; j++)
                {
                    float sCross = (float)j / cols - 0.5f;
                    CrossSectionPoint(f, sCross, out Vector3 p, out _);
                    verts.Add(p);
                    uvs.Add(new Vector2((float)j / cols, v));
                }
            }
            int row = cols + 1;
            for (int i = 0; i < rings; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    int v00 = i * row + j, v01 = v00 + 1, v10 = v00 + row, v11 = v10 + 1;
                    // Wicklung so, dass die Vorderseite zur Fahrbahn-Oberseite zeigt (wichtig für Raycasts)
                    roadTris.Add(v00); roadTris.Add(v10); roadTris.Add(v01);
                    roadTris.Add(v01); roadTris.Add(v10); roadTris.Add(v11);
                }
            }

            // Banden: links und rechts je 2 Vertices pro Ring (unten, oben)
            int wallStart = verts.Count;
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                TrackFrame f = GetLocalFrame(t);
                float v = t * length / uvLength;
                CrossSectionPoint(f, -0.5f, out Vector3 pl, out Vector3 nl);
                CrossSectionPoint(f, 0.5f, out Vector3 pr, out Vector3 nr);
                verts.Add(pl); uvs.Add(new Vector2(0f, v));
                verts.Add(pl + nl * f.wallHeight); uvs.Add(new Vector2(1f, v));
                verts.Add(pr); uvs.Add(new Vector2(0f, v));
                verts.Add(pr + nr * f.wallHeight); uvs.Add(new Vector2(1f, v));
            }
            for (int i = 0; i < rings; i++)
            {
                int b = wallStart + i * 4, n = b + 4;
                // links: Vorderseite zeigt nach innen (zur Fahrbahn)
                wallTris.Add(b); wallTris.Add(b + 1); wallTris.Add(n);
                wallTris.Add(n); wallTris.Add(b + 1); wallTris.Add(n + 1);
                // rechts: umgekehrte Wicklung
                wallTris.Add(b + 2); wallTris.Add(n + 2); wallTris.Add(b + 3);
                wallTris.Add(n + 2); wallTris.Add(n + 3); wallTris.Add(b + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(roadTris, 0);
            mesh.SetTriangles(wallTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            filter.sharedMesh = mesh;
            collider.sharedMesh = null; // erzwingt neues "Cooking" des Colliders
            collider.sharedMesh = mesh;
        }

        void OnDrawGizmosSelected()
        {
            Spline s = Spline;
            if (s == null || s.Count < 2) return;
            // Pfeile zeigen Fahrtrichtung und "oben" der Strecke
            for (int i = 0; i < 40; i++)
            {
                TrackFrame f = GetWorldFrame(i / 40f);
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(f.position, f.position + f.forward * 4f);
                Gizmos.color = Color.green;
                Gizmos.DrawLine(f.position, f.position + f.up * 3f);
            }
        }
    }
}
