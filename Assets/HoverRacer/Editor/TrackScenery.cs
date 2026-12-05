using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Scenery of the preset tracks, built from Unity's basic shapes (no imported models, so no licence questions):
    /// neon palms by the lagoon, crystal spires in the canyon, glowing rings and dark pillars over the lava.
    /// Everything goes under one "Decoration" object, has no colliders and is marked for static batching,
    /// so each material costs only a few draw calls on Quest. Values below are starting points - change them freely.
    /// </summary>
    public static class TrackScenery
    {
        public struct Materials { public Material neon, neon2, body; }

        const float KeepClearAroundLapLine = 30f; // metres without scenery before/after the start gate

        public static void Build(TrackGenerator track, TrackTheme theme, Material groundMat, Materials mats)
        {
            foreach (string oldName in new[] { "Decoration", "Deko" })
            {
                GameObject old = GameObject.Find(oldName);
                if (old != null) Object.DestroyImmediate(old);
            }
            Transform root = new GameObject("Decoration").transform;
            var rng = new System.Random(track.Spline.Count * 7919 + (int)track.Length); // same scenery for the same track

            // Ground plane (sea, canyon floor or lava) below the lowest point of the track
            Bounds b = track.GetComponent<MeshRenderer>().bounds;
            float groundY = b.min.y - theme.groundDepth;
            Transform ground = Prop(PrimitiveType.Plane, root, "Ground", new Vector3(b.center.x, groundY, b.center.z),
                Quaternion.identity, new Vector3(300f, 1f, 300f), groundMat);

            switch (theme.props)
            {
                case TrackPropStyle.Palms: Palms(track, root, groundY, mats, rng); break;
                case TrackPropStyle.Crystals: Crystals(track, root, groundY, b, mats, rng); break;
                case TrackPropStyle.MagmaRings: MagmaRings(track, root, groundY, mats); break;
            }

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            ground.gameObject.name = "Ground";
        }

        // ======================================================================== Easy: palms

        /// <summary>Neon palm trees on both sides, growing out of the lagoon and leaning away from the road.</summary>
        static void Palms(TrackGenerator track, Transform root, float groundY, Materials mats, System.Random rng)
        {
            const float spacing = 38f;
            float length = track.Length;
            int count = Mathf.FloorToInt(length / spacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.25f) / count;
                if (NearLapLine(t, length) || !TryFrame(track, t, 30f, out TrackFrame f)) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                float offset = f.width * 0.5f + 7f + (float)rng.NextDouble() * 8f;
                Vector3 baseFlat = f.position + Flat(f.right) * (side * offset);
                var basePos = new Vector3(baseFlat.x, groundY, baseFlat.z);
                float height = (f.position.y - groundY) + 9f + (float)rng.NextDouble() * 6f;
                Vector3 lean = Flat(f.right) * side; // away from the road, so it never hangs over the riders
                if (!ClearOfTrack(track, basePos, height + 4f, 9f)) continue;
                Palm(root, $"Palm {i}", basePos, height, lean, rng, i % 3 == 0 ? mats.neon2 : mats.neon, mats.body);
            }
        }

        static void Palm(Transform root, string name, Vector3 basePos, float height, Vector3 lean, System.Random rng, Material leafMat, Material trunkMat)
        {
            Transform palm = new GameObject(name).transform;
            palm.SetParent(root, false);

            // Trunk: four cylinders, each bending a little further outwards
            const int pieces = 4;
            float pieceLength = height / pieces;
            Vector3 p = basePos;
            Vector3 dir = Vector3.up;
            Vector3 bendAxis = Vector3.Cross(Vector3.up, lean).normalized;
            for (int k = 0; k < pieces; k++)
            {
                dir = Quaternion.AngleAxis(5f + k * 3f, bendAxis) * dir;
                Vector3 centre = p + dir * (pieceLength * 0.5f);
                float thickness = Mathf.Lerp(1.1f, 0.6f, k / (float)(pieces - 1));
                Prop(PrimitiveType.Cylinder, palm, "Trunk", centre, Quaternion.FromToRotation(Vector3.up, dir),
                    new Vector3(thickness, pieceLength * 0.5f, thickness), trunkMat);
                p += dir * pieceLength;
            }

            // Crown: six glowing fronds hanging down
            float yaw0 = (float)rng.NextDouble() * 60f;
            for (int k = 0; k < 6; k++)
            {
                Quaternion rot = Quaternion.Euler(0f, yaw0 + k * 60f, 0f) * Quaternion.Euler(28f, 0f, 0f);
                Prop(PrimitiveType.Cube, palm, "Frond", p + rot * (Vector3.forward * 3f), rot, new Vector3(1.3f, 0.15f, 6f), leafMat);
            }
            Prop(PrimitiveType.Cube, palm, "Crown", p, Quaternion.Euler(0f, yaw0, 0f), Vector3.one * 1.2f, leafMat);
        }

        // ======================================================================== Medium: crystals + mesas

        /// <summary>Clusters of glowing crystal spires beside the road and a ring of dark mesas around the canyon.</summary>
        static void Crystals(TrackGenerator track, Transform root, float groundY, Bounds b, Materials mats, System.Random rng)
        {
            const float spacing = 55f;
            float length = track.Length;
            int count = Mathf.FloorToInt(length / spacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                if (NearLapLine(t, length) || !TryFrame(track, t, 130f, out TrackFrame f)) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 c = f.position + Flat(f.right) * (side * (f.width * 0.5f + 16f + (float)rng.NextDouble() * 16f));
                c.y = groundY;
                // Figure eight: skip clusters that would grow through the other pass of the road
                if (!ClearOfTrack(track, c, (f.position.y - groundY) * 1.5f + 12f, 12f)) continue;
                Transform cluster = new GameObject($"Crystals {i}").transform;
                cluster.SetParent(root, false);
                int spires = 3 + rng.Next(3);
                for (int k = 0; k < spires; k++)
                {
                    float h = (f.position.y - groundY) * (0.6f + (float)rng.NextDouble() * 0.9f) + 6f;
                    float w = 2f + (float)rng.NextDouble() * 2.5f;
                    Vector3 pos = c + new Vector3((float)rng.NextDouble() * 10f - 5f, 0f, (float)rng.NextDouble() * 10f - 5f);
                    Quaternion rot = Quaternion.Euler((float)rng.NextDouble() * 24f - 12f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 24f - 12f);
                    // A cube turned 45° reads as a sharp crystal; the tip is a smaller turned cube on top
                    Prop(PrimitiveType.Cube, cluster, "Spire", pos + rot * (Vector3.up * h * 0.5f), rot * Quaternion.Euler(0f, 45f, 0f),
                        new Vector3(w, h, w), k == 0 ? mats.neon2 : mats.neon);
                    Prop(PrimitiveType.Cube, cluster, "Tip", pos + rot * (Vector3.up * h), rot * Quaternion.Euler(45f, 45f, 0f),
                        Vector3.one * w * 0.7f, k == 0 ? mats.neon2 : mats.neon);
                }
            }

            // Mesas: big dark blocks with a glowing rim, far around the track (they frame the horizon)
            float radius = Mathf.Max(b.extents.x, b.extents.z) + 160f;
            const int mesas = 18;
            for (int i = 0; i < mesas; i++)
            {
                float a = (i + (float)rng.NextDouble() * 0.5f) / mesas * Mathf.PI * 2f;
                float r = radius + (float)rng.NextDouble() * 120f;
                float h = 70f + (float)rng.NextDouble() * 110f;
                float w = 60f + (float)rng.NextDouble() * 80f;
                var pos = new Vector3(b.center.x + Mathf.Cos(a) * r, groundY + h * 0.5f, b.center.z + Mathf.Sin(a) * r);
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f);
                Transform mesa = Prop(PrimitiveType.Cube, root, $"Mesa {i}", pos, rot, new Vector3(w, h, w * 0.7f), mats.body);
                Prop(PrimitiveType.Cube, mesa.parent, "Mesa Rim", pos + Vector3.up * (h * 0.5f), rot, new Vector3(w + 1f, 0.8f, w * 0.7f + 1f), mats.neon);
            }
        }

        // ======================================================================== Hard: rings + pillars

        /// <summary>Glowing rings around the road (it flies through them) and dark pillars that hold the road over the lava.</summary>
        static void MagmaRings(TrackGenerator track, Transform root, float groundY, Materials mats)
        {
            float length = track.Length;

            // Rings: VR comfort - well spaced, so they don't strobe at full speed
            const float ringSpacing = 70f;
            int rings = Mathf.FloorToInt(length / ringSpacing);
            for (int i = 0; i < rings; i++)
            {
                float t = (i + 0.5f) / rings;
                if (NearLapLine(t, length) || !TryFrame(track, t, 60f, out TrackFrame f)) continue;
                if (Vector3.Dot(f.up, Vector3.up) < 0.5f) continue; // not inside the loop or on steep banks
                Ring(root, $"Ring {i}", f, f.width * 0.5f + 3f, i % 2 == 0 ? mats.neon : mats.neon2, 20);
            }

            // Pillars from under the road down into the lava, with a glowing seam
            const float pillarSpacing = 45f;
            int pillars = Mathf.FloorToInt(length / pillarSpacing);
            for (int i = 0; i < pillars; i++)
            {
                float t = (float)i / pillars;
                if (!TryFrame(track, t, 330f, out TrackFrame f)) continue;
                if (Vector3.Dot(f.up, Vector3.up) < 0.8f) continue; // loop: nothing to stand on
                Vector3 top = f.position - Vector3.up * (f.arc > 100f ? f.width * 0.35f + 2f : 2f);
                float h = top.y - groundY;
                if (h < 4f) continue;
                Vector3 centre = new Vector3(top.x, groundY + h * 0.5f, top.z);
                Quaternion rot = Quaternion.LookRotation(Flat(f.forward), Vector3.up);
                Transform pillar = Prop(PrimitiveType.Cube, root, $"Pillar {i}", centre, rot, new Vector3(3f, h, 3f), mats.body);
                Prop(PrimitiveType.Cube, pillar.parent, "Pillar Seam", centre + rot * new Vector3(0f, 0f, -1.55f), rot, new Vector3(0.4f, h, 0.15f), mats.neon);
            }
        }

        static void Ring(Transform root, string name, TrackFrame f, float radius, Material mat, int segments)
        {
            Transform ring = new GameObject(name).transform;
            ring.SetParent(root, false);
            Vector3 centre = f.position + f.up * (radius * 0.35f); // the lower part dips under the road
            float chord = 2f * radius * Mathf.Sin(Mathf.PI / segments) + 0.3f;
            for (int k = 0; k < segments; k++)
            {
                float a = (k + 0.5f) / segments * Mathf.PI * 2f;
                Vector3 radial = f.right * Mathf.Cos(a) + f.up * Mathf.Sin(a);
                // z along the road, y pointing out of the ring centre, so the long x side follows the circle
                Prop(PrimitiveType.Cube, ring, "Segment", centre + radial * radius, Quaternion.LookRotation(f.forward, radial),
                    new Vector3(chord, 0.6f, 0.6f), mat);
            }
        }

        // ======================================================================== Helpers

        /// <summary>
        /// False when a vertical prop standing at <paramref name="bottom"/> with the given height would come closer
        /// than <paramref name="clearance"/> metres to any part of the road.
        /// </summary>
        static bool ClearOfTrack(TrackGenerator track, Vector3 bottom, float height, float clearance)
        {
            const int samples = 10;
            for (int i = 0; i <= samples; i++)
            {
                track.GetNearestT(bottom + Vector3.up * (height * i / samples), out float distance);
                if (distance < clearance + 6f) return false; // + about half the road width
            }
            return true;
        }

        static bool NearLapLine(float t, float length) => Mathf.Min(t, 1f - t) * length < KeepClearAroundLapLine;

        /// <summary>Track frame at t, false where the cross-section is curved more than <paramref name="maxArc"/>.</summary>
        static bool TryFrame(TrackGenerator track, float t, float maxArc, out TrackFrame f)
        {
            f = track.GetWorldFrame(t);
            return f.arc <= maxArc;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        static Transform Prop(PrimitiveType type, Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>()); // scenery never collides
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
