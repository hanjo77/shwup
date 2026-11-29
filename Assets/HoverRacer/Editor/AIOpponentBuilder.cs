using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Menu "HoverRacer/Add AI Opponents": puts three computer-driven hoverbikes into the open race scene.
    /// Works on an existing scene (your own track edits stay), running it again replaces the old opponents.
    /// Also called by "Build Starter Scene".
    /// </summary>
    public static class AIOpponentBuilder
    {
        const string RootName = "AI Opponents";
        const string MeshPath = StarterSceneBuilder.GenDir + "/AIBikeMesh.asset";

        /// <summary>Look and skill per opponent - change the values here or later on the AIDriver in the Inspector.</summary>
        struct OpponentSpec
        {
            public string name;
            public Color color;
            public float speedFactor;
            public float cornerMargin;
            public float preferredLane;
            public float launchDelay;
        }

        static readonly OpponentSpec[] Specs =
        {
            new OpponentSpec { name = "Magenta", color = new Color(1f, 0.15f, 0.75f), speedFactor = 0.95f, cornerMargin = 0.85f, preferredLane = -1.5f, launchDelay = 0.30f },
            new OpponentSpec { name = "Lime",    color = new Color(0.35f, 1f, 0.15f), speedFactor = 0.91f, cornerMargin = 0.80f, preferredLane = 1.5f,  launchDelay = 0.45f },
            new OpponentSpec { name = "Violet",  color = new Color(0.55f, 0.25f, 1f), speedFactor = 0.87f, cornerMargin = 0.75f, preferredLane = 0f,    launchDelay = 0.60f },
        };

        [MenuItem("HoverRacer/Add AI Opponents", priority = 10)]
        public static void AddOpponentsMenu()
        {
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            var race = Object.FindFirstObjectByType<RaceManager>();
            if (track == null || race == null)
            {
                EditorUtility.DisplayDialog("HoverRacer",
                    "This needs a scene with a track (TrackGenerator) and a RaceManager. Use 'HoverRacer/Build Starter Scene' first.", "OK");
                return;
            }
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            StarterSceneBuilder.EnsureFolder(StarterSceneBuilder.GenDir);
            AddOpponents(track, race, StarterSceneBuilder.GetOrCreateProfile(), StarterSceneBuilder.GetOrCreatePhysicsMaterial(), lit);
            EditorSceneManager.MarkSceneDirty(race.gameObject.scene);
            Selection.activeObject = GameObject.Find(RootName);
            Debug.Log("[HoverRacer] Added " + Specs.Length + " AI opponents. Tune them on the AIDriver components under '" + RootName + "'.");
        }

        internal static void AddOpponents(TrackGenerator track, RaceManager race, HoverbikeProfile profile, PhysicsMaterial physicsMaterial, Shader lit)
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            Mesh mesh = GetOrCreateBikeMesh();
            race.opponents = new List<AIDriver>();
            TrackFrame start = track.GetWorldFrame(race.startT);

            for (int i = 0; i < Specs.Length; i++)
            {
                OpponentSpec spec = Specs[i];
                Color dark = Color.Lerp(new Color(0.06f, 0.06f, 0.08f), spec.color, 0.25f);
                Material body = StarterSceneBuilder.GetOrCreateMaterial("AIBody_" + spec.name, lit, dark, Color.black, null, Vector2.one, 0.85f, 0.6f, false);
                Material glow = StarterSceneBuilder.GetOrCreateMaterial("AIGlow_" + spec.name, lit, spec.color * 0.4f, spec.color * 4f, null, Vector2.one, 0.5f, 0f, false);

                var go = new GameObject($"AI Bike {i + 1} ({spec.name})");
                go.transform.SetParent(root, false);
                // Temporary spot in front of the start line; the RaceManager puts everyone on the grid when the race starts
                go.transform.SetPositionAndRotation(
                    start.position + start.forward * (12f * (i + 1)) + start.up * profile.hoverHeight,
                    Quaternion.LookRotation(start.forward, start.up));

                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 200f;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.constraints = RigidbodyConstraints.FreezeRotation;

                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(0.8f, 0.6f, 2.2f);
                box.center = new Vector3(0f, 0.1f, 0f);
                box.sharedMaterial = physicsMaterial;

                // One combined mesh with two materials = 2 draw calls per bike instead of 7 (Quest budget)
                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = visual.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { body, glow };
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Controller first: AIDriver requires one and would otherwise add its own
                var controller = go.AddComponent<HoverbikeController>();
                controller.profile = profile;
                controller.visual = visual.transform;

                var driver = go.AddComponent<AIDriver>();
                driver.track = track;
                driver.race = race;
                driver.speedFactor = spec.speedFactor;
                driver.cornerMargin = spec.cornerMargin;
                driver.preferredLane = spec.preferredLane;
                driver.launchDelay = spec.launchDelay;
                controller.input = driver;

                race.opponents.Add(driver);
            }
            EditorUtility.SetDirty(race);
        }

        /// <summary>
        /// Builds the placeholder bike from primitives once and merges it into one mesh:
        /// submesh 0 = body, submesh 1 = glow. Shared by all opponents, only the materials differ.
        /// </summary>
        static Mesh GetOrCreateBikeMesh()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing != null) return existing;

            // Two marker materials so we can tell body and glow parts apart
            var bodyMarker = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var glowMarker = new Material(bodyMarker);
            var temp = new GameObject("temp bike");
            Transform visual = StarterSceneBuilder.CreateBikeVisual(temp.transform, bodyMarker, glowMarker);

            var body = new List<CombineInstance>();
            var glow = new List<CombineInstance>();
            Matrix4x4 toVisual = visual.worldToLocalMatrix;
            foreach (MeshFilter mf in visual.GetComponentsInChildren<MeshFilter>())
            {
                var ci = new CombineInstance { mesh = mf.sharedMesh, transform = toVisual * mf.transform.localToWorldMatrix };
                (mf.GetComponent<MeshRenderer>().sharedMaterial == glowMarker ? glow : body).Add(ci);
            }

            var bodyMesh = new Mesh();
            bodyMesh.CombineMeshes(body.ToArray(), true, true);
            var glowMesh = new Mesh();
            glowMesh.CombineMeshes(glow.ToArray(), true, true);

            var mesh = new Mesh { name = "AIBikeMesh" };
            mesh.CombineMeshes(new[]
            {
                new CombineInstance { mesh = bodyMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = glowMesh, transform = Matrix4x4.identity },
            }, false, false); // false = keep two submeshes
            mesh.RecalculateBounds();

            Object.DestroyImmediate(temp);
            Object.DestroyImmediate(bodyMesh);
            Object.DestroyImmediate(glowMesh);
            Object.DestroyImmediate(bodyMarker);
            Object.DestroyImmediate(glowMarker);

            AssetDatabase.CreateAsset(mesh, MeshPath);
            return mesh;
        }
    }
}
