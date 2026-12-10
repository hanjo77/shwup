using System.Collections.Generic;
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
        const float MaxSpireTipOffset = 8f;      // metres a crystal tip may lean away from its base
        const float CrystalRoadMargin = 8f;      // metres between a crystal and the road edge (bikes hover above the road too)
        const float RoofRoadMargin = 6f;         // metres around the road where a roof must stay under it
        const float CliffRoadMargin = 4f;        // metres around the road where a canyon cliff must stay under it
        const float OwnRoadStretch = 40f;        // metres of road (either way) that count as a building's own road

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
                case TrackPropStyle.Crystals:
                    Crystals(track, root, groundY, mats, rng);
                    Mesas(root, b, groundY, mats, rng, theme.mountainPeaks);
                    break;
                case TrackPropStyle.MagmaRings: MagmaRings(track, root, groundY, mats); break;
                case TrackPropStyle.Desert:
                    Desert(track, root, groundY, mats, rng);
                    Mesas(root, b, groundY, mats, rng, false);
                    break;
                case TrackPropStyle.Skyline: Skyline(track, root, groundY, b, mats, rng); break;
                case TrackPropStyle.Dunes:
                    Dunes(track, root, groundY, mats, rng);
                    Mesas(root, b, groundY, mats, rng, false);
                    break;
                case TrackPropStyle.Rooftops:
                    Rooftops(track, root, groundY, mats, rng);
                    HorizonTowers(root, groundY, b, mats, rng);
                    break;
                case TrackPropStyle.Canyon:
                    Canyon(track, root, groundY, mats, rng);
                    Mesas(root, b, groundY, mats, rng, false);
                    break;
            }
            GapMarkers(track, root, mats);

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
        static void Crystals(TrackGenerator track, Transform root, float groundY, Materials mats, System.Random rng)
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
                    // Tall spires lean less, so their tips stay within a few metres of their base
                    float maxTilt = Mathf.Min(12f, Mathf.Rad2Deg * Mathf.Atan2(MaxSpireTipOffset, h));
                    Quaternion rot = Quaternion.Euler(((float)rng.NextDouble() * 2f - 1f) * maxTilt, (float)rng.NextDouble() * 90f,
                        ((float)rng.NextDouble() * 2f - 1f) * maxTilt);
                    // Every spire is checked along its whole length (tip included) against the road it is closest to
                    Vector3 tip = pos + rot * (Vector3.up * (h + w * 0.6f));
                    if (!SegmentClearOfRoad(track, pos, tip, w * 0.75f + CrystalRoadMargin)) continue;
                    // A cube turned 45° reads as a sharp crystal; the tip is a smaller turned cube on top
                    Prop(PrimitiveType.Cube, cluster, "Spire", pos + rot * (Vector3.up * h * 0.5f), rot * Quaternion.Euler(0f, 45f, 0f),
                        new Vector3(w, h, w), k == 0 ? mats.neon2 : mats.neon);
                    Prop(PrimitiveType.Cube, cluster, "Tip", pos + rot * (Vector3.up * h), rot * Quaternion.Euler(45f, 45f, 0f),
                        Vector3.one * w * 0.7f, k == 0 ? mats.neon2 : mats.neon);
                }
                if (cluster.childCount == 0) Object.DestroyImmediate(cluster.gameObject);
            }
        }

        /// <summary>
        /// Big blocks with a glowing rim far around the track that frame the horizon - flat-topped mesas,
        /// or (<paramref name="peaks"/>) cubes standing on a corner, half sunk into the ground, that read as mountain peaks.
        /// </summary>
        static void Mesas(Transform root, Bounds b, float groundY, Materials mats, System.Random rng, bool peaks)
        {
            float radius = Mathf.Max(b.extents.x, b.extents.z) + 160f;
            const int mesas = 18;
            for (int i = 0; i < mesas; i++)
            {
                float a = (i + (float)rng.NextDouble() * 0.5f) / mesas * Mathf.PI * 2f;
                float r = radius + (float)rng.NextDouble() * 120f;
                float h = 70f + (float)rng.NextDouble() * 110f;
                float w = 60f + (float)rng.NextDouble() * 80f;
                Quaternion turn = Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f);
                if (peaks)
                {
                    // A cube on its corner: the visible top half is a pyramid. Neon tip on top
                    float size = h * 1.1f;
                    var centre = new Vector3(b.center.x + Mathf.Cos(a) * r, groundY, b.center.z + Mathf.Sin(a) * r);
                    Quaternion rot = turn * Quaternion.Euler(45f, 0f, 35.26f);
                    Prop(PrimitiveType.Cube, root, $"Peak {i}", centre, rot, Vector3.one * size, mats.body);
                    Prop(PrimitiveType.Cube, root, "Peak Snow", centre + Vector3.up * (size * 0.866f - size * 0.15f), rot, Vector3.one * size * 0.3f, mats.neon2);
                    continue;
                }
                var pos = new Vector3(b.center.x + Mathf.Cos(a) * r, groundY + h * 0.5f, b.center.z + Mathf.Sin(a) * r);
                Transform mesa = Prop(PrimitiveType.Cube, root, $"Mesa {i}", pos, turn, new Vector3(w, h, w * 0.7f), mats.body);
                Prop(PrimitiveType.Cube, mesa.parent, "Mesa Rim", pos + Vector3.up * (h * 0.5f), turn, new Vector3(w + 1f, 0.8f, w * 0.7f + 1f), mats.neon);
            }
        }

        // ======================================================================== Desert: obelisks + cacti

        /// <summary>Sandstone obelisks with a glowing cap and neon cacti beside the road.</summary>
        static void Desert(TrackGenerator track, Transform root, float groundY, Materials mats, System.Random rng)
        {
            const float spacing = 45f;
            float length = track.Length;
            int count = Mathf.FloorToInt(length / spacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.3f) / count;
                if (NearLapLine(t, length) || !TryFrame(track, t, 40f, out TrackFrame f)) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 p = f.position + Flat(f.right) * (side * (f.width * 0.5f + 9f + (float)rng.NextDouble() * 10f));
                p.y = groundY;
                float roadHeight = f.position.y - groundY;
                if (i % 3 == 0)
                {
                    // Obelisk: tall thin block, a turned cube as glowing tip
                    float h = roadHeight + 14f + (float)rng.NextDouble() * 10f;
                    if (!ClearOfTrack(track, p, h + 3f, 8f)) continue;
                    Quaternion yaw = Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f);
                    Transform o = Prop(PrimitiveType.Cube, root, $"Obelisk {i}", p + Vector3.up * (h * 0.5f), yaw, new Vector3(2.6f, h, 2.6f), mats.body);
                    Prop(PrimitiveType.Cube, o.parent, "Obelisk Tip", p + Vector3.up * (h + 0.6f), yaw * Quaternion.Euler(45f, 0f, 35.26f), Vector3.one * 2f, mats.neon);
                }
                else
                {
                    // Cactus: trunk and two arms, all glowing (they stand in the dark below the road)
                    float h = roadHeight + 5f + (float)rng.NextDouble() * 5f;
                    if (!ClearOfTrack(track, p, h + 1f, 8f)) continue;
                    Transform cactus = new GameObject($"Cactus {i}").transform;
                    cactus.SetParent(root, false);
                    Quaternion yaw = Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f);
                    Prop(PrimitiveType.Cylinder, cactus, "Trunk", p + Vector3.up * (h * 0.5f), yaw, new Vector3(1.6f, h * 0.5f, 1.6f), mats.neon2);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float armY = h * (k < 0 ? 0.55f : 0.7f);
                        Vector3 outDir = yaw * Vector3.right * k;
                        Prop(PrimitiveType.Cylinder, cactus, "Arm", p + Vector3.up * armY + outDir * 1.6f, yaw * Quaternion.Euler(0f, 0f, 90f),
                            new Vector3(1f, 1.4f, 1f), mats.neon2);
                        Prop(PrimitiveType.Cylinder, cactus, "Arm Up", p + Vector3.up * (armY + 2f) + outDir * 3f, yaw,
                            new Vector3(1f, 2.2f, 1f), mats.neon2);
                    }
                }
            }
        }

        // ======================================================================== City: towers

        /// <summary>Dark towers with neon edges on both sides of the road and inside the loops, kept clear of every pass.</summary>
        static void Skyline(TrackGenerator track, Transform root, float groundY, Bounds b, Materials mats, System.Random rng)
        {
            const float spacing = 40f;
            float length = track.Length;
            int count = Mathf.FloorToInt(length / spacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                if (NearLapLine(t, length) || !TryFrame(track, t, 90f, out TrackFrame f)) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (rng.NextDouble() < 0.35) continue; // gaps, so it doesn't look like a wall
                    float w = 16f + (float)rng.NextDouble() * 18f;
                    float d = 16f + (float)rng.NextDouble() * 18f;
                    float h = (f.position.y - groundY) + 20f + (float)rng.NextDouble() * 70f;
                    Vector3 p = f.position + Flat(f.right) * (side * (f.width * 0.5f + 10f + Mathf.Max(w, d) * 0.5f + (float)rng.NextDouble() * 25f));
                    p.y = groundY;
                    if (!ClearOfTrack(track, p, h, Mathf.Max(w, d) * 0.75f + 4f)) continue;
                    Tower(root, $"Tower {i}{(side < 0 ? "L" : "R")}", p, w, d, h, Quaternion.LookRotation(Flat(f.forward)), mats, rng);
                }
            }

            HorizonTowers(root, groundY, b, mats, rng);
        }

        /// <summary>A few very tall towers further out make the skyline on the horizon.</summary>
        static void HorizonTowers(Transform root, float groundY, Bounds b, Materials mats, System.Random rng)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
                float r = Mathf.Max(b.extents.x, b.extents.z) + 120f + (float)rng.NextDouble() * 200f;
                var p = new Vector3(b.center.x + Mathf.Cos(a) * r, groundY, b.center.z + Mathf.Sin(a) * r);
                Tower(root, $"Skyline {i}", p, 30f + (float)rng.NextDouble() * 30f, 30f + (float)rng.NextDouble() * 30f,
                    120f + (float)rng.NextDouble() * 160f, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f), mats, rng);
            }
        }

        static void Tower(Transform root, string name, Vector3 basePos, float w, float d, float h, Quaternion rot, Materials mats, System.Random rng)
        {
            Transform tower = new GameObject(name).transform;
            tower.SetParent(root, false);
            Prop(PrimitiveType.Cube, tower, "Body", basePos + Vector3.up * (h * 0.5f), rot, new Vector3(w, h, d), mats.body);
            Material edge = rng.NextDouble() < 0.5 ? mats.neon : mats.neon2;
            // Glowing corner edges and a roof rim
            for (int cx = -1; cx <= 1; cx += 2)
            for (int cz = -1; cz <= 1; cz += 2)
                Prop(PrimitiveType.Cube, tower, "Edge", basePos + rot * new Vector3(cx * w * 0.5f, h * 0.5f, cz * d * 0.5f), rot,
                    new Vector3(0.6f, h, 0.6f), edge);
            Prop(PrimitiveType.Cube, tower, "Roof", basePos + Vector3.up * h, rot, new Vector3(w + 0.6f, 0.6f, d + 0.6f), edge);
            // A few glowing floor bands
            int bands = 1 + rng.Next(3);
            for (int k = 0; k < bands; k++)
            {
                float y = h * (0.3f + 0.6f * (float)rng.NextDouble());
                Prop(PrimitiveType.Cube, tower, "Band", basePos + Vector3.up * y, rot, new Vector3(w + 0.3f, 0.5f, d + 0.3f), edge == mats.neon ? mats.neon2 : mats.neon);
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

        // ======================================================================== Jumps: dunes, rooftops, canyon

        /// <summary>Low sand dunes around the road and neon flag poles along it (Dune Hopper).</summary>
        static void Dunes(TrackGenerator track, Transform root, float groundY, Materials mats, System.Random rng)
        {
            float length = track.Length;
            const float duneSpacing = 55f;
            int count = Mathf.FloorToInt(length / duneSpacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                if (!TryFrame(track, t, 90f, out TrackFrame f)) continue;
                float side = rng.NextDouble() < 0.5 ? 1f : -1f;
                float lengthAlong = 60f + (float)rng.NextDouble() * 70f;
                float height = 8f + (float)rng.NextDouble() * 18f;
                float across = 30f + (float)rng.NextDouble() * 30f;
                Vector3 c = f.position + Flat(f.right) * (side * (f.width * 0.5f + across * 0.5f + 12f + (float)rng.NextDouble() * 40f));
                c.y = groundY;
                if (!ClearOfTrack(track, c, height * 0.5f, across * 0.5f + 4f)) continue;
                Quaternion rot = Quaternion.LookRotation(Flat(f.forward)) * Quaternion.Euler(0f, (float)rng.NextDouble() * 40f - 20f, 0f);
                Prop(PrimitiveType.Sphere, root, $"Dune {i}", c, rot, new Vector3(across, height, lengthAlong), mats.body);
            }

            // Flag poles: VR comfort - far enough apart that they don't strobe
            const float flagSpacing = 60f;
            int flags = Mathf.FloorToInt(length / flagSpacing);
            for (int i = 0; i < flags; i++)
            {
                float t = (i + 0.5f) / flags;
                if (NearLapLine(t, length) || !TryFrame(track, t, 30f, out TrackFrame f)) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 baseFlat = f.position + Flat(f.right) * (side * (f.width * 0.5f + 5f));
                var basePos = new Vector3(baseFlat.x, groundY, baseFlat.z);
                float h = f.position.y - groundY + 7f;
                if (!ClearOfTrack(track, basePos, h, 3f)) continue;
                Transform pole = Prop(PrimitiveType.Cylinder, root, $"Flag {i}", basePos + Vector3.up * (h * 0.5f), Quaternion.identity,
                    new Vector3(0.3f, h * 0.5f, 0.3f), mats.body);
                Quaternion along = Quaternion.LookRotation(Flat(f.forward));
                Prop(PrimitiveType.Cube, pole.parent, "Flag Cloth", basePos + Vector3.up * (h - 0.9f) + along * new Vector3(0f, 0f, -1.3f),
                    along, new Vector3(0.1f, 1.4f, 2.4f), i % 4 < 2 ? mats.neon : mats.neon2);
            }
        }

        /// <summary>
        /// The road runs over the roofs: a building under every piece of road, so the jump gaps become the alleys
        /// between two buildings (Rooftop Run).
        /// </summary>
        static void Rooftops(TrackGenerator track, Transform root, float groundY, Materials mats, System.Random rng)
        {
            float length = track.Length;
            const float depth = 22f, spacing = 25f;
            int count = Mathf.FloorToInt(length / spacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float half = depth * 0.5f / length;
                if (track.IsGap(t) || track.IsGap(Mathf.Repeat(t - half, 1f)) || track.IsGap(Mathf.Repeat(t + half, 1f))) continue;
                if (!TryFrame(track, t, 30f, out TrackFrame f)) continue;
                Building(root, $"Building {i}", track, t, f, groundY, depth, mats, rng);
            }

            // One building ending exactly at every lip and one starting exactly at every landing
            foreach (Vector2 gap in track.GetGapRanges())
            {
                float back = 10f / length;
                float tLip = Mathf.Repeat(gap.x - back, 1f), tLanding = Mathf.Repeat(gap.y + back, 1f);
                if (TryFrame(track, tLip, 30f, out TrackFrame lip))
                    Building(root, "Building Lip", track, tLip, lip, groundY, 20f, mats, rng);
                if (TryFrame(track, tLanding, 30f, out TrackFrame landing))
                    Building(root, "Building Landing", track, tLanding, landing, groundY, 20f, mats, rng);
            }
        }

        static void Building(Transform root, string name, TrackGenerator track, float t, TrackFrame f, float groundY, float depth, Materials mats, System.Random rng)
        {
            // Roof just under the lowest edge of the (banked, sloped) road
            float edgeDrop = Mathf.Abs(f.right.y) * f.width * 0.5f;
            float slopeDrop = Mathf.Abs(f.forward.y) * depth * 0.5f;
            float top = f.position.y - edgeDrop - slopeDrop - 0.8f;
            float width = f.width + 4f;
            Quaternion rot = Quaternion.LookRotation(Flat(f.forward));
            Vector3 basePos = new Vector3(f.position.x, groundY, f.position.z);
            if (!FitRoofUnderRoad(track, t, basePos, rot, width, depth, ref top)) return;
            float h = top - groundY;
            if (h < 4f) return;
            Tower(root, name, basePos, width, depth, h, rot, mats, rng);
        }

        /// <summary>
        /// Checks points all over the roof: where the building's own stretch of road curves or dips, the roof is lowered
        /// to stay under it; if another pass of the road is near the roof, the building is dropped (returns false).
        /// </summary>
        static bool FitRoofUnderRoad(TrackGenerator track, float t, Vector3 basePos, Quaternion rot, float width, float depth, ref float top)
        {
            float length = Mathf.Max(1f, track.Length);
            for (int ix = -2; ix <= 2; ix++)
            for (int iz = -2; iz <= 2; iz++)
            {
                Vector3 p = basePos + rot * new Vector3(ix * width * 0.25f, 0f, iz * depth * 0.25f);
                p.y = top;
                float tn = track.GetNearestT(p, out _);
                TrackFrame n = track.GetWorldFrame(tn);
                float along = Mathf.Abs(Mathf.Repeat(tn - t + 0.5f, 1f) - 0.5f) * length;
                float halfWidth = n.width * 0.5f;
                Vector3 flat = p - n.position; flat.y = 0f;
                bool besideRoad = flat.magnitude < halfWidth + RoofRoadMargin;
                if (along <= OwnRoadStretch)
                {
                    // Own road: keep the roof below its lowest edge here
                    if (besideRoad) top = Mathf.Min(top, n.position.y - Mathf.Abs(n.right.y) * halfWidth - 0.8f);
                }
                else if (besideRoad && p.y > n.position.y - 12f)
                    return false; // another pass of the road runs through the building or less than 12 m over its roof
            }
            return true;
        }

        /// <summary>Rock needles beside the road and cliffs under every lip and landing, so each gap reads as a canyon (Canyon Leap).</summary>
        static void Canyon(TrackGenerator track, Transform root, float groundY, Materials mats, System.Random rng)
        {
            float length = track.Length;
            const float spacing = 38f;
            int count = Mathf.FloorToInt(length / spacing);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                if (NearLapLine(t, length) || !TryFrame(track, t, 60f, out TrackFrame f)) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                float w = 8f + (float)rng.NextDouble() * 14f;
                float h = (f.position.y - groundY) + (float)rng.NextDouble() * 35f - 5f;
                Vector3 p = f.position + Flat(f.right) * (side * (f.width * 0.5f + w * 0.5f + 8f + (float)rng.NextDouble() * 30f));
                p.y = groundY;
                if (!ClearOfTrack(track, p, h, w * 0.75f + 3f)) continue;
                Quaternion rot = Quaternion.Euler((float)rng.NextDouble() * 6f - 3f, (float)rng.NextDouble() * 90f, (float)rng.NextDouble() * 6f - 3f);
                Transform rock = Prop(PrimitiveType.Cube, root, $"Rock {i}", p + Vector3.up * (h * 0.5f), rot, new Vector3(w, h, w * 0.8f), mats.body);
                if (i % 3 == 0) // some needles get a glowing seam on top
                    Prop(PrimitiveType.Cube, rock.parent, "Rock Seam", p + Vector3.up * h, rot, new Vector3(w + 0.4f, 0.6f, w * 0.8f + 0.4f), mats.neon2);
            }

            foreach (Vector2 gap in track.GetGapRanges())
            {
                Cliff(root, "Cliff Lip", track, Mathf.Repeat(gap.x - 35f / length, 1f), groundY, mats);
                Cliff(root, "Cliff Landing", track, Mathf.Repeat(gap.y + 35f / length, 1f), groundY, mats);
            }
        }

        static void Cliff(Transform root, string name, TrackGenerator track, float t, float groundY, Materials mats)
        {
            TrackFrame f = track.GetWorldFrame(t);
            const float depth = 70f; // 70 m along the road, centred 35 m before the lip / after the landing
            float top = f.position.y - Mathf.Abs(f.forward.y) * depth * 0.5f - 1.5f;
            float h = top - groundY;
            if (h < 4f) return;
            Quaternion rot = Quaternion.LookRotation(Flat(f.forward));
            float footprint = f.width + 90f;
            top = Mathf.Min(top, LowestRoadOver(track, new Vector3(f.position.x, 0f, f.position.z), rot, footprint, depth, CliffRoadMargin));
            h = top - groundY;
            if (h < 4f) return;
            var centre = new Vector3(f.position.x, groundY + h * 0.5f, f.position.z);
            Transform cliff = Prop(PrimitiveType.Cube, root, name, centre, rot, new Vector3(footprint, h, depth), mats.body);
            Prop(PrimitiveType.Cube, cliff.parent, name + " Rim", centre + Vector3.up * (h * 0.5f), rot, new Vector3(f.width + 90.5f, 0.5f, depth + 0.5f), mats.neon2);
        }

        /// <summary>
        /// Lowest underside of the road anywhere above a box footprint (centre, rotation, size across x / along z,
        /// grown by <paramref name="margin"/>), minus a little air. Walks the whole road, so curves, banks and other
        /// passes of the track are all seen. Gaps have no road and are skipped.
        /// </summary>
        static float LowestRoadOver(TrackGenerator track, Vector3 centre, Quaternion rot, float sizeX, float sizeZ, float margin)
        {
            float length = Mathf.Max(1f, track.Length);
            List<Vector2> gaps = track.GetGapRanges();
            Quaternion inv = Quaternion.Inverse(rot);
            float lowest = float.PositiveInfinity;
            int samples = Mathf.CeilToInt(length / 2f);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                bool inGap = false;
                foreach (Vector2 g in gaps) inGap |= t > g.x && t < g.y;
                if (inGap) continue;
                TrackFrame f = track.GetWorldFrame(t);
                Vector3 local = inv * new Vector3(f.position.x - centre.x, 0f, f.position.z - centre.z);
                float reach = f.width * 0.5f + margin;
                if (Mathf.Abs(local.x) > sizeX * 0.5f + reach || Mathf.Abs(local.z) > sizeZ * 0.5f + reach) continue;
                float underside = f.position.y - Mathf.Abs(f.right.y) * f.width * 0.5f - 1.5f;
                lowest = Mathf.Min(lowest, underside);
            }
            return lowest;
        }

        /// <summary>
        /// A glowing bar across the road at every lip (where you take off) and landing (where the road starts again),
        /// so a gap is easy to read from far away.
        /// </summary>
        static void GapMarkers(TrackGenerator track, Transform root, Materials mats)
        {
            float length = Mathf.Max(1f, track.Length);
            int n = 0;
            foreach (Vector2 gap in track.GetGapRanges())
            {
                Bar(track, root, $"Gap {n} Lip", Mathf.Repeat(gap.x - 0.6f / length, 1f), mats.neon2);
                Bar(track, root, $"Gap {n} Landing", Mathf.Repeat(gap.y + 0.6f / length, 1f), mats.neon);
                n++;
            }
        }

        static void Bar(TrackGenerator track, Transform root, string name, float t, Material mat)
        {
            TrackFrame f = track.GetWorldFrame(t);
            Quaternion rot = Quaternion.LookRotation(f.forward, f.up);
            Prop(PrimitiveType.Cube, root, name, f.position + f.up * 0.02f, rot, new Vector3(f.width, 0.08f, 1.2f), mat);
            for (int side = -1; side <= 1; side += 2) // posts at both edges
                Prop(PrimitiveType.Cube, root, name + " Post", f.position + f.right * (side * (f.width * 0.5f + 0.4f)) + f.up * 1.5f, rot,
                    new Vector3(0.5f, 3f, 0.5f), mat);
        }

        // ======================================================================== Helpers

        /// <summary>
        /// False when a vertical prop standing at <paramref name="bottom"/> with the given height would come closer
        /// than <paramref name="clearance"/> metres to any part of the road.
        /// </summary>
        static bool ClearOfTrack(TrackGenerator track, Vector3 bottom, float height, float clearance)
            => SegmentClearOfRoad(track, bottom, bottom + Vector3.up * height, clearance);

        /// <summary>
        /// True when every point of the line a-b keeps <paramref name="clearance"/> metres from the edge of the road nearest to it.
        /// Uses the real road width there (wide tubes and landings included), sampled every 4 m along the line.
        /// </summary>
        static bool SegmentClearOfRoad(TrackGenerator track, Vector3 a, Vector3 b, float clearance)
        {
            int samples = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / 4f));
            for (int i = 0; i <= samples; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)samples);
                float t = track.GetNearestT(p, out float distance);
                float halfWidth = track.GetWorldFrame(t).width * 0.5f;
                if (distance < halfWidth + clearance) return false;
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
