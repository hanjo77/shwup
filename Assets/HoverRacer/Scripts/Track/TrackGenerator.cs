using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer
{
    /// <summary>Settings per spline knot. Values are blended smoothly between knots.</summary>
    [Serializable]
    public class TrackSection
    {
        [Tooltip("Track width in metres (with arc = arc length of the cross-section)")]
        [Min(2f)] public float width = 14f;
        [Tooltip("Bank angle in degrees. Positive = right edge lower (for right turns), negative for left turns")]
        [Range(-90f, 90f)] public float bank = 0f;
        [Tooltip("Cross-section arc in degrees: 0 = flat, 180 = half-pipe, 360 = closed tube")]
        [Range(0f, 360f)] public float arc = 0f;
        [Tooltip("Height of the glowing side walls (automatically lower on strongly arched sections)")]
        [Min(0f)] public float wallHeight = 1.2f;
        [Tooltip("Jump gap: no road from this knot to the next one. Shape the knots before it as a ramp and the ones after it " +
                 "as a downhill landing; bikes that come up short are put back behind the gap")]
        public bool gap = false;

        public TrackSection Clone() => (TrackSection)MemberwiseClone();
    }

    /// <summary>Position and cross-section of the track at one point.</summary>
    public struct TrackFrame
    {
        public Vector3 position; // centre of the road (lowest point when curved)
        public Vector3 forward;
        public Vector3 up;       // road normal at the centre (including bank)
        public Vector3 right;
        public float width;
        public float arc;
        public float wallHeight;
    }

    /// <summary>
    /// Builds a track mesh with glowing side walls + collider from a spline - live in the editor.
    /// Usage: move the spline knots in the scene (spline tool),
    /// and set width, bank, arc and wall height per knot under "Sections".
    /// Submesh 0 = road, submesh 1 = walls (two materials in the MeshRenderer).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SplineContainer), typeof(MeshFilter), typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshCollider))]
    public class TrackGenerator : MonoBehaviour
    {
        [Tooltip("Length of one mesh segment along the track (m). Smaller = smoother, but more polygons")]
        [Range(0.5f, 10f)] public float segmentLength = 2f;
        [Tooltip("Subdivisions across the track")]
        [Range(2, 64)] public int crossSegments = 24;
        [Tooltip("UV length along the track (m per texture repeat)")]
        public float uvLength = 8f;
        [Tooltip("One setting per spline knot (kept in sync automatically)")]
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
            // Meshes/colliders must not be changed directly in OnValidate -> delay briefly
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

        /// <summary>Makes sure there is exactly one section per knot.</summary>
        public void SyncSections()
        {
            Spline s = Spline;
            int count = s != null ? s.Count : 0;
            while (sections.Count < count)
                sections.Add(sections.Count > 0 ? sections[sections.Count - 1].Clone() : new TrackSection());
            while (sections.Count > count && sections.Count > 0)
                sections.RemoveAt(sections.Count - 1);
        }

        // ---------------------------------------------------------------- Queries

        /// <summary>Track frame at t (0..1) in the local space of the track object.</summary>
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

        /// <summary>Track frame at t (0..1) in world space.</summary>
        public TrackFrame GetWorldFrame(float t)
        {
            TrackFrame f = GetLocalFrame(t);
            f.position = transform.TransformPoint(f.position);
            f.forward = transform.TransformDirection(f.forward);
            f.up = transform.TransformDirection(f.up);
            f.right = transform.TransformDirection(f.right);
            return f;
        }

        /// <summary>Closest point (t 0..1) on the track to a world position.</summary>
        public float GetNearestT(Vector3 worldPos, out float distance)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            SplineUtility.GetNearestPoint(Spline, (float3)local, out float3 nearest, out float t);
            distance = Vector3.Distance(transform.TransformPoint((Vector3)nearest), worldPos);
            return t;
        }

        /// <summary>True when t lies in a jump gap (between a knot with <see cref="TrackSection.gap"/> and the next knot).</summary>
        public bool IsGap(float t)
        {
            Spline s = Spline;
            if (s == null || sections.Count == 0) return false;
            int count = sections.Count;
            int i = Mathf.FloorToInt(s.ConvertIndexUnit(Mathf.Clamp01(t), PathIndexUnit.Normalized, PathIndexUnit.Knot));
            i = s.Closed ? ((i % count) + count) % count : Mathf.Clamp(i, 0, count - 1);
            return sections[i].gap;
        }

        /// <summary>Start and end t (x, y) of every jump gap, in driving order.</summary>
        public List<Vector2> GetGapRanges()
        {
            var result = new List<Vector2>();
            Spline s = Spline;
            if (s == null) return result;
            SyncSections();
            int count = Mathf.Min(sections.Count, s.Count);
            for (int i = 0; i < count; i++)
            {
                if (!sections[i].gap || (!s.Closed && i == count - 1)) continue;
                float start = s.ConvertIndexUnit(i, PathIndexUnit.Knot, PathIndexUnit.Normalized);
                float end = i + 1 >= count ? 1f : s.ConvertIndexUnit(i + 1, PathIndexUnit.Knot, PathIndexUnit.Normalized);
                result.Add(new Vector2(start, end));
            }
            return result;
        }

        /// <summary>True when any section has a jump gap.</summary>
        public bool HasGaps
        {
            get
            {
                foreach (TrackSection sec in sections) if (sec.gap) return true;
                return false;
            }
        }

        /// <summary>
        /// Where to put a bike back after a fall: t itself, or - when a jump gap starts within <paramref name="lookAhead"/> metres
        /// ahead (or t is inside one) - a little behind the far end of that gap, so nobody has to jump again from a standstill.
        /// </summary>
        public float SafeRespawnT(float t, float lookAhead = 120f, float afterGap = 15f)
        {
            if (!HasGaps) return t;
            float length = Mathf.Max(1f, Length);
            const float step = 2f;
            bool inGap = false;
            for (float d = 0f; d <= lookAhead + 400f; d += step)
            {
                float tt = Wrap(t + d / length);
                bool gapHere = IsGap(tt);
                if (gapHere) inGap = true;
                else if (inGap) return Wrap(tt + afterGap / length);
                else if (d > lookAhead) break; // no gap close enough ahead
            }
            return t;
        }

        float Wrap(float t) => IsClosed ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);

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

        /// <summary>Point + normal on the cross-section. s = -0.5 (left edge) .. 0.5 (right edge).</summary>
        public static void CrossSectionPoint(in TrackFrame f, float s, out Vector3 point, out Vector3 normal)
        {
            if (f.arc < 1f)
            {
                point = f.position + f.right * (s * f.width);
                normal = f.up;
                return;
            }
            // Circular arc whose arc length = width. The centre lies above the road.
            float arcRad = f.arc * Mathf.Deg2Rad;
            float radius = f.width / arcRad;
            Vector3 center = f.position + f.up * radius;
            float a = s * arcRad;
            point = center + (-f.up * Mathf.Cos(a) + f.right * Mathf.Sin(a)) * radius;
            normal = (center - point) / radius;
        }

        // ---------------------------------------------------------------- Mesh building

        int roadTriangleCount = -1;

        /// <summary>
        /// True when a raycast hit on this track's collider (<see cref="RaycastHit.triangleIndex"/>) lies on the road,
        /// false for the side walls. The road is submesh 0, so its triangles come first in the collider.
        /// </summary>
        public bool IsRoadTriangle(int triangleIndex)
        {
            if (roadTriangleCount < 0)
            {
                Mesh m = GetComponent<MeshFilter>().sharedMesh;
                roadTriangleCount = m != null && m.subMeshCount > 0 ? (int)(m.GetSubMesh(0).indexCount / 3) : int.MaxValue;
            }
            return triangleIndex < roadTriangleCount;
        }

        public void Rebuild()
        {
            Spline s = Spline;
            var filter = GetComponent<MeshFilter>();
            var collider = GetComponent<MeshCollider>();

            if (mesh == null)
            {
                mesh = new Mesh { name = "Track (generated)", hideFlags = HideFlags.DontSave };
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

            // Road: grid of (rings+1) x (cols+1)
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
            // Rings that lie in a jump gap get no road and no walls
            var skip = new bool[rings];
            for (int i = 0; i < rings; i++) skip[i] = IsGap((i + 0.5f) / rings);

            int row = cols + 1;
            for (int i = 0; i < rings; i++)
            {
                if (skip[i]) continue;
                for (int j = 0; j < cols; j++)
                {
                    int v00 = i * row + j, v01 = v00 + 1, v10 = v00 + row, v11 = v10 + 1;
                    // Winding so the front face points to the top of the road (important for raycasts)
                    roadTris.Add(v00); roadTris.Add(v10); roadTris.Add(v01);
                    roadTris.Add(v01); roadTris.Add(v10); roadTris.Add(v11);
                }
            }

            // Walls: 2 vertices per ring on each side (bottom, top)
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
                if (skip[i]) continue;
                int b = wallStart + i * 4, n = b + 4;
                // left: front face points inwards (towards the road)
                wallTris.Add(b); wallTris.Add(b + 1); wallTris.Add(n);
                wallTris.Add(n); wallTris.Add(b + 1); wallTris.Add(n + 1);
                // right: reversed winding
                wallTris.Add(b + 2); wallTris.Add(n + 2); wallTris.Add(b + 3);
                wallTris.Add(n + 2); wallTris.Add(n + 3); wallTris.Add(b + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(roadTris, 0);
            mesh.SetTriangles(wallTris, 1);
            roadTriangleCount = roadTris.Count / 3;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            filter.sharedMesh = mesh;
            collider.sharedMesh = null; // forces the collider to be "cooked" again
            collider.sharedMesh = mesh;
        }

        void OnDrawGizmosSelected()
        {
            Spline s = Spline;
            if (s == null || s.Count < 2) return;
            // Arrows show the driving direction and the track's "up"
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
