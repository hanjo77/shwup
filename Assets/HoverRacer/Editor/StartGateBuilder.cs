using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HoverRacer.EditorTools.StarterSceneBuilder;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Builds the "Cyberpunk Start Gate" prefab (a neon torii made of simple shapes, with a checkered line) and puts it
    /// into track scenes. The prefab and its materials live in Content/Gates and are yours to change: replace parts,
    /// swap materials, put a texture with kanji on the sign. The builder only creates them when they are missing.
    /// </summary>
    public static class StartGateBuilder
    {
        internal const string GateDir = ContentTools.ContentDir + "/Gates";
        internal const string PrefabPath = GateDir + "/CyberpunkStartGate.prefab";
        const float InnerWidth = 16f; // clear width between the pillars at scale 1 (= StartFinishGate.referenceWidth)

        [MenuItem("HoverRacer/Start Gate/Select Gate Prefab (create if missing)", priority = 40)]
        static void SelectPrefab()
        {
            GameObject prefab = GetOrCreatePrefab();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }

        [MenuItem("HoverRacer/Start Gate/Rebuild Gate Prefab (overwrites your changes)", priority = 43)]
        static void RebuildPrefab()
        {
            if (!EditorUtility.DisplayDialog("Start Gate",
                    "Builds the gate prefab and its Gate_ materials again with the current builder settings (neon magenta).\n" +
                    "Your changes to the prefab and those materials are lost. Gates in the scenes update automatically.",
                    "Rebuild", "Cancel")) return;
            overwrite = true;
            try { Selection.activeObject = BuildPrefab(); }
            finally { overwrite = false; }
        }

        static bool overwrite; // set while "Rebuild" runs: existing prefab and materials get the builder's values again

        [MenuItem("HoverRacer/Start Gate/Add to Open Scene", priority = 41)]
        static void AddToOpenScene()
        {
            if (Object.FindFirstObjectByType<TrackGenerator>() == null)
            {
                EditorUtility.DisplayDialog("Start Gate", "The open scene has no track (TrackGenerator).", "OK");
                return;
            }
            StartFinishGate gate = AddToScene();
            Selection.activeGameObject = gate.gameObject;
            EditorSceneManager.MarkSceneDirty(gate.gameObject.scene);
        }

        [MenuItem("HoverRacer/Start Gate/Add to All Track Scenes", priority = 42)]
        static void AddToAllTracks()
        {
            ContentCatalog catalog = ContentTools.GetOrCreateCatalog();
            if (!EditorUtility.DisplayDialog("Start Gate",
                    "Adds the start gate to every track scene in the Content Catalog that has none yet, and saves those scenes.",
                    "Add", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string current = EditorSceneManager.GetActiveScene().path;
            int added = 0;
            foreach (TrackDefinition track in catalog.tracks)
            {
                if (track == null || string.IsNullOrEmpty(track.sceneName)) continue;
                string path = FindScenePath(track.sceneName);
                if (path == null) { Debug.LogWarning($"Scene '{track.sceneName}' not found"); continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (Object.FindFirstObjectByType<StartFinishGate>() != null || Object.FindFirstObjectByType<TrackGenerator>() == null) continue;
                AddToScene();
                EditorSceneManager.SaveScene(scene);
                added++;
            }
            if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            Debug.Log($"Start gate added to {added} track scene(s).");
        }

        // ======================================================================== Torii row (Fushimi Inari)

        [MenuItem("HoverRacer/Torii Gates/Add or Rebuild Torii Row (hides pylons)", priority = 45)]
        static void AddToriiRow()
        {
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (track == null)
            {
                EditorUtility.DisplayDialog("Torii Gates", "The open scene has no track (TrackGenerator).", "OK");
                return;
            }
            var row = Object.FindFirstObjectByType<ToriiRow>();
            if (row == null)
            {
                var go = new GameObject("Torii Row");
                Undo.RegisterCreatedObjectUndo(go, "Add Torii Row");
                row = go.AddComponent<ToriiRow>();
                row.track = track;
            }
            if (row.bodyMaterial == null) row.bodyMaterial = LacquerMaterial();
            if (row.neonMaterial == null) row.neonMaterial = NeonMaterial();
            row.Rebuild();
            SetPylonsActive(false);
            Selection.activeGameObject = row.gameObject;
            EditorSceneManager.MarkSceneDirty(row.gameObject.scene);
            Debug.Log($"Torii row: {row.transform.childCount} gates. Change spacing and size on 'Torii Row', then use this menu again.");
        }

        [MenuItem("HoverRacer/Torii Gates/Remove Torii Row (shows pylons)", priority = 46)]
        static void RemoveToriiRow()
        {
            var row = Object.FindFirstObjectByType<ToriiRow>();
            if (row != null) Undo.DestroyObjectImmediate(row.gameObject);
            SetPylonsActive(true);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>Shows or hides the neon pylons of "HoverRacer/Rebuild Decoration" (they are only hidden, never deleted).</summary>
        static void SetPylonsActive(bool active)
        {
            foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!tr.name.StartsWith("Pylon ") || tr.parent == null || tr.parent.name != "Decoration") continue;
                if (tr.gameObject.activeSelf == active) continue;
                Undo.RecordObject(tr.gameObject, "Toggle Pylons");
                tr.gameObject.SetActive(active);
            }
        }

        static StartFinishGate AddToScene()
        {
            var existing = Object.FindFirstObjectByType<StartFinishGate>();
            if (existing != null) return existing;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(GetOrCreatePrefab());
            Undo.RegisterCreatedObjectUndo(go, "Add Start Gate");
            var gate = go.GetComponent<StartFinishGate>();
            gate.Refresh();
            return gate;
        }

        internal static string FindScenePath(string sceneName)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Scene " + sceneName))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName) return path;
            }
            return null;
        }

        // ======================================================================== Prefab

        internal static GameObject GetOrCreatePrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            return prefab != null ? prefab : BuildPrefab();
        }

        static GameObject BuildPrefab()
        {
            EnsureFolder(GateDir);
            var magenta = new Color(1f, 0.1f, 0.75f);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            // The lacquer glows a little magenta itself, so the whole gate reads as neon, not only the tubes
            Material lacquer = LacquerMaterial();
            Material metal = GetOrCreate("Gate_DarkMetal", lit, new Color(0.08f, 0.08f, 0.1f), Color.black, 0.6f, 0.8f);
            // All glowing parts use the same material as the neon pylons of the track (Generated/Pylon), which glows
            // reliably on every platform. Change its colour there, or give single parts your own material in the prefab.
            Material neonMagenta = NeonMaterial();
            Material lantern = neonMagenta, sign = neonMagenta, banner = neonMagenta;
            Material line = GetOrCreateLineMaterial(lit);
            Material roadGlow = GetOrCreateRoadGlowMaterial(magenta);

            var root = new GameObject("Cyberpunk Start Gate");
            var gate = root.AddComponent<StartFinishGate>();
            gate.referenceWidth = InnerWidth;
            gate.lineMaterial = line;
            gate.roadGlowMaterial = roadGlow;

            // Everything visible sits under "Model": replace or edit it as you like
            Transform model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);

            const float pillarX = InnerWidth * 0.5f + 0.7f; // pillar radius 0.7 outside the clear width
            const float height = 12f;
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? "Left" : "Right";
                Part(PrimitiveType.Cylinder, model, $"Pillar {s}", new Vector3(side * pillarX, height * 0.5f, 0f), Vector3.zero, new Vector3(1.4f, height * 0.5f, 1.4f), lacquer);
                Part(PrimitiveType.Cube, model, $"Pillar Base {s}", new Vector3(side * pillarX, 0.4f, 0f), Vector3.zero, new Vector3(2.2f, 0.8f, 2.2f), metal);
                // Neon tubes on the inner and outer side of the pillar, facing the riders (thick enough to read from afar)
                Part(PrimitiveType.Cube, model, $"Neon Pillar Inner {s}", new Vector3(side * (pillarX - 0.62f), height * 0.5f, -0.45f), Vector3.zero, new Vector3(0.2f, height - 1f, 0.2f), neonMagenta);
                Part(PrimitiveType.Cube, model, $"Neon Pillar Outer {s}", new Vector3(side * (pillarX + 0.62f), height * 0.5f, -0.45f), Vector3.zero, new Vector3(0.2f, height - 1f, 0.2f), neonMagenta);
                // Upturned end of the top beam
                Part(PrimitiveType.Cube, model, $"Top Beam End {s}", new Vector3(side * 13.3f, 12.75f, 0f), new Vector3(0f, 0f, side * 10f), new Vector3(3f, 0.9f, 1.8f), lacquer);
                // Hanging lantern with its cord
                Part(PrimitiveType.Cube, model, $"Lantern Cord {s}", new Vector3(side * 4.5f, 8.3f, 0f), Vector3.zero, new Vector3(0.04f, 0.7f, 0.04f), metal);
                Part(PrimitiveType.Capsule, model, $"Lantern {s}", new Vector3(side * 4.5f, 7.4f, 0f), Vector3.zero, new Vector3(0.7f, 0.5f, 0.7f), lantern);
                // Glowing banner on the outside of the pillar
                Part(PrimitiveType.Cube, model, $"Banner {s}", new Vector3(side * (pillarX + 0.75f), 7f, 0f), Vector3.zero, new Vector3(0.1f, 4.5f, 1.4f), banner);
            }

            // Kasagi (top beam), shimaki (beam below it), nuki (lower tie beam)
            Part(PrimitiveType.Cube, model, "Top Beam", new Vector3(0f, 12.4f, 0f), Vector3.zero, new Vector3(24f, 0.9f, 1.8f), lacquer);
            Part(PrimitiveType.Cube, model, "Second Beam", new Vector3(0f, 11.65f, 0f), Vector3.zero, new Vector3(22.5f, 0.6f, 1.4f), metal);
            Part(PrimitiveType.Cube, model, "Tie Beam", new Vector3(0f, 9f, 0f), Vector3.zero, new Vector3(22f, 0.7f, 0.7f), lacquer);
            Part(PrimitiveType.Cube, model, "Neon Top Edge", new Vector3(0f, 12.85f, -0.95f), Vector3.zero, new Vector3(24f, 0.2f, 0.2f), neonMagenta);
            Part(PrimitiveType.Cube, model, "Neon Top", new Vector3(0f, 11.3f, -0.75f), Vector3.zero, new Vector3(22.5f, 0.2f, 0.2f), neonMagenta);
            Part(PrimitiveType.Cube, model, "Neon Tie Beam", new Vector3(0f, 8.55f, -0.42f), Vector3.zero, new Vector3(22f, 0.2f, 0.2f), neonMagenta);

            // Gakuzuka: the plaque between the beams. Give "Gate_Sign" a texture with your kanji (e.g. スタート)
            Part(PrimitiveType.Cube, model, "Sign Frame", new Vector3(0f, 10.35f, 0f), Vector3.zero, new Vector3(2.4f, 2.6f, 0.35f), metal);
            Part(PrimitiveType.Quad, model, "Sign Front", new Vector3(0f, 10.35f, -0.18f), Vector3.zero, new Vector3(2f, 2.2f, 1f), sign);
            Part(PrimitiveType.Quad, model, "Sign Back", new Vector3(0f, 10.35f, 0.18f), new Vector3(0f, 180f, 0f), new Vector3(2f, 2.2f, 1f), sign);

            // The gate never moves during the race: static batching draws parts with the same material together
            foreach (Transform child in model.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {PrefabPath}. Edit it freely - only 'Rebuild Gate Prefab' overwrites it.");
            return prefab;
        }

        /// <summary>The glowing neon material shared with the track's pylons (Generated/Pylon.mat).</summary>
        internal static Material NeonMaterial()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            return GetOrCreateMaterial("Pylon", lit, NeonMagenta * 0.3f, NeonMagenta * 3f, null, Vector2.one, 0.5f, 0f, false);
        }

        /// <summary>The lacquer of the gates (Content/Gates/Gate_Lacquer.mat), created when missing.</summary>
        internal static Material LacquerMaterial()
        {
            EnsureFolder(GateDir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            return GetOrCreate("Gate_Lacquer", lit, new Color(0.35f, 0.02f, 0.12f), new Color(1f, 0.1f, 0.75f) * 0.35f, 0.75f, 0.2f);
        }

        static Material GetOrCreate(string name, Shader shader, Color baseColor, Color emission, float smoothness, float metallic)
        {
            string path = $"{GateDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && !overwrite) return mat;
            bool isNew = mat == null;
            if (isNew) mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emission.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // "None" leaves the material dark in Unity 6.3
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Additive URP Unlit material with a soft gradient: lays a magenta "light pool" on the road under the gate.
        /// Additive = it only adds light, so it brightens the road like a real neon light would.
        /// </summary>
        static Material GetOrCreateRoadGlowMaterial(Color color)
        {
            string path = GateDir + "/Gate_RoadGlow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && !overwrite) return mat;

            string texPath = GateDir + "/RoadGlow.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = StartFinishGate.CreateGlowTexture();
                AssetDatabase.CreateAsset(tex, texPath);
            }
            bool isNew = mat == null;
            if (isNew) mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            GhostRace.MakeTransparent(mat);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", color * 0.8f); // brightness of the glow pool
            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material GetOrCreateLineMaterial(Shader lit)
        {
            string path = GateDir + "/Gate_CheckeredLine.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            string texPath = GateDir + "/Checker.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = StartFinishGate.CreateCheckerTexture();
                AssetDatabase.CreateAsset(tex, texPath);
            }
            mat = new Material(lit);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.35f);
            // A little glow from the white squares, so the line reads well at speed and in dark tracks
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", tex);
            mat.SetColor("_EmissionColor", Color.white * 0.35f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // "None" leaves the material dark in Unity 6.3
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ======================================================================== Ghost material

        const string GhostMaterialPath = ContentTools.ResourcesDir + "/GhostMaterial.mat";

        /// <summary>
        /// Makes Resources/GhostMaterial (see-through URP Unlit) once, so the Quest build surely contains the shader
        /// the ghost needs. Runs automatically after scripts are compiled; you may change its colour or shader.
        /// </summary>
        [InitializeOnLoadMethod]
        static void EnsureGhostMaterialLater() => EditorApplication.delayCall += () => EnsureGhostMaterial();

        [MenuItem("HoverRacer/Ghost/Select Ghost Material (create if missing)", priority = 45)]
        static void SelectGhostMaterial() => Selection.activeObject = EnsureGhostMaterial();

        [MenuItem("HoverRacer/Ghost/Delete Saved Ghost of Open Track", priority = 46)]
        static void DeleteGhost()
        {
            var race = Object.FindFirstObjectByType<RaceManager>();
            string id = race != null ? race.TrackId : EditorSceneManager.GetActiveScene().name;
            GhostStore.Delete(id);
            Debug.Log($"Deleted the saved ghost of '{id}' ({GhostStore.PathFor(id)})");
        }

        static Material EnsureGhostMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);
            if (mat != null) return mat;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating) return null;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) return null; // URP not loaded yet - try again after the next compile
            EnsureFolder(ContentTools.ResourcesDir);
            mat = new Material(unlit);
            GhostRace.MakeTransparent(mat);
            mat.SetColor("_BaseColor", new Color(0.35f, 0.9f, 1f, 0.35f));
            AssetDatabase.CreateAsset(mat, GhostMaterialPath);
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
