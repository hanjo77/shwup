using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using static HoverRacer.EditorTools.StarterSceneBuilder;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Menu "HoverRacer/New Tracks": builds the preset tracks of <see cref="TrackPresets"/> (two sets of easy, medium, hard)
    /// as complete, playable scenes. Each scene starts as a copy of the starter scene (bike, VR rig, HUD, race logic,
    /// AI opponents), then gets its own spline, sections, pads, colours, sky, light, fog and scenery,
    /// and is registered in the Content Catalog with a preview picture and a track JSON export.
    ///
    /// What is yours afterwards: the scene (edit the spline and sections freely - but "Build" again overwrites it),
    /// and the theme folder Content/Tracks/&lt;Scene&gt;/ (materials + Sky.png: created only when missing, never overwritten).
    /// After moving knots, "Rebuild Scenery of Open Track" puts palms/crystals/rings along the new path again.
    /// </summary>
    public static class TrackPresetBuilder
    {
        const string Menu = "HoverRacer/New Tracks/";

        [MenuItem(Menu + "Build Sunset Lagoon (easy)", priority = 60)]
        static void BuildEasy() => BuildWithDialog(TrackPresets.All[0]);

        [MenuItem(Menu + "Build Aurora Canyon (medium)", priority = 61)]
        static void BuildMedium() => BuildWithDialog(TrackPresets.All[1]);

        [MenuItem(Menu + "Build Magma Core (hard)", priority = 62)]
        static void BuildHard() => BuildWithDialog(TrackPresets.All[2]);

        [MenuItem(Menu + "Build Desert Mirage (easy, 1 crossing)", priority = 64)]
        static void BuildEasyCrossing() => BuildWithDialog(TrackPresets.All[3]);

        [MenuItem(Menu + "Build Neon Skyline (medium, 2 crossings)", priority = 65)]
        static void BuildMediumCrossing() => BuildWithDialog(TrackPresets.All[4]);

        [MenuItem(Menu + "Build Glacier Knot (hard, 3 crossings)", priority = 66)]
        static void BuildHardCrossing() => BuildWithDialog(TrackPresets.All[5]);

        [MenuItem(Menu + "Build Dune Hopper (easy, jumps)", priority = 68)]
        static void BuildEasyJumps() => BuildWithDialog(TrackPresets.All[6]);

        [MenuItem(Menu + "Build Rooftop Run (medium, jumps)", priority = 69)]
        static void BuildMediumJumps() => BuildWithDialog(TrackPresets.All[7]);

        [MenuItem(Menu + "Build Canyon Leap (hard, jumps)", priority = 70)]
        static void BuildHardJumps() => BuildWithDialog(TrackPresets.All[8]);

        [MenuItem(Menu + "Build All", priority = 71)]
        static void BuildAll()
        {
            string names = string.Join(", ", System.Array.ConvertAll(TrackPresets.All, p => p.displayName));
            if (!EditorUtility.DisplayDialog("New Tracks",
                    $"Builds {names} as new scenes (existing ones with these names are replaced) " +
                    "and adds them to the track menu.", "Build", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (TrackPreset preset in TrackPresets.All) Build(preset);
        }

        [MenuItem(Menu + "Rebuild Scenery of Open Track", priority = 80)]
        static void RebuildSceneryMenu()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            TrackPreset preset = TrackPresets.Find(scene.name);
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (preset == null || track == null)
            {
                EditorUtility.DisplayDialog("New Tracks", "Open one of the preset track scenes (see HoverRacer/New Tracks) first.", "OK");
                return;
            }
            track.Rebuild();
            ApplyLook(preset, track);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[HoverRacer] Scenery of {preset.displayName} rebuilt along the current spline. Save the scene to keep it.");
        }

        /// <summary>
        /// Same as "Rebuild Scenery of Open Track", for every preset scene in one go, plus the menu model (track layout)
        /// and the track JSON. Use it after the splines of several preset tracks changed outside the editor.
        /// </summary>
        [MenuItem(Menu + "Rebuild Scenery of All Preset Tracks", priority = 83)]
        static void RebuildAllSceneryMenu()
        {
            if (!EditorUtility.DisplayDialog("New Tracks",
                    "Rebuilds the scenery (palms, crystals, rings, torii) of every preset track along its current spline, " +
                    "bakes the menu track models and saves each scene. Materials and skies are kept.", "Rebuild all", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string current = EditorSceneManager.GetActiveScene().path;
            ContentCatalog catalog = ContentTools.GetOrCreateCatalog();
            int done = 0;
            foreach (TrackPreset preset in TrackPresets.All)
            {
                string path = ScenePathOf(preset);
                if (!File.Exists(path)) continue;
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var track = Object.FindFirstObjectByType<TrackGenerator>();
                if (track == null) continue;
                EditorUtility.DisplayProgressBar("New Tracks", preset.displayName, (float)done / TrackPresets.All.Length);
                track.Rebuild();
                ApplyLook(preset, track);
                TrackDefinition def = catalog.FindTrackByScene(preset.sceneName);
                if (def != null && TrackModelBaker.Bake(def, track)) EditorUtility.SetDirty(def);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                TrackJsonTools.Export(preset.sceneName);
                done++;
            }
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(current) && File.Exists(current)) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            Debug.Log($"[HoverRacer] Scenery and menu model of {done} preset track(s) rebuilt and saved.");
        }

        [MenuItem(Menu + "Fix Twisted Road of Open Track", priority = 82)]
        static void FixTwistMenu()
        {
            // Only preset tracks: on hand-made tracks a tilted Auto Smooth knot may be part of a loop on purpose
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (track == null || TrackPresets.Find(EditorSceneManager.GetActiveScene().name) == null)
            {
                EditorUtility.DisplayDialog("New Tracks", "Open one of the preset track scenes (see HoverRacer/New Tracks) first.", "OK");
                return;
            }
            Undo.RecordObjects(new Object[] { track.Container, track }, "Fix twisted road");
            int fixedKnots = UprightKnots(track.Spline);
            EditorUtility.SetDirty(track.Container);
            track.Rebuild();
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
            Debug.Log($"[HoverRacer] {fixedKnots} twisted knot(s) turned upright (loop knots left alone). " +
                      "Run \"Rebuild Scenery of Open Track\" if the scenery should follow, then save the scene.", track);
        }

        /// <summary>
        /// Removes the roll from every Auto Smooth / Continuous knot whose up vector is tilted sideways or upside down,
        /// keeping its heading, slope and tangent lengths. Unity derives an Auto Smooth knot's roll from its previous
        /// rotation, and a knot created without one can end up on its side, which twists the road into a corkscrew.
        /// Mirrored/Broken knots (loops made by the Loop Tool, hand-made shapes) are left alone.
        /// </summary>
        internal static int UprightKnots(Spline spline)
        {
            int fixedKnots = 0;
            for (int pass = 0; pass < 2; pass++) // a fixed knot can re-smooth its neighbours, so check once more
            {
                for (int i = 0; i < spline.Count; i++)
                {
                    TangentMode mode = spline.GetTangentMode(i);
                    if (mode != TangentMode.AutoSmooth && mode != TangentMode.Continuous) continue;
                    BezierKnot knot = spline[i];
                    Vector3 fwd = (Vector3)math.rotate(knot.Rotation, knot.TangentOut);
                    if (fwd.sqrMagnitude < 1e-8f) fwd = -(Vector3)math.rotate(knot.Rotation, knot.TangentIn);
                    if (fwd.sqrMagnitude < 1e-8f)
                    {
                        int prev = spline.Closed ? (i - 1 + spline.Count) % spline.Count : Mathf.Max(0, i - 1);
                        int next = spline.Closed ? (i + 1) % spline.Count : Mathf.Min(spline.Count - 1, i + 1);
                        fwd = (Vector3)(spline[next].Position - spline[prev].Position);
                    }
                    if (fwd.sqrMagnitude < 1e-8f) continue;
                    fwd.Normalize();
                    Vector3 up = (Vector3)math.rotate(knot.Rotation, math.up());
                    Vector3 wantedUp = Vector3.ProjectOnPlane(Vector3.up, fwd).normalized;
                    if (wantedUp.sqrMagnitude < 0.5f || Vector3.Dot(up, wantedUp) > 0.995f) continue; // vertical or already upright

                    float lenIn = math.length(knot.TangentIn), lenOut = math.length(knot.TangentOut);
                    knot.Rotation = quaternion.LookRotationSafe(fwd, wantedUp);
                    knot.TangentIn = new float3(0f, 0f, -lenIn);
                    knot.TangentOut = new float3(0f, 0f, lenOut);
                    spline.SetKnot(i, knot);
                    if (pass == 0) fixedKnots++;
                }
            }
            return fixedKnots;
        }

        [MenuItem(Menu + "Retake Preview of Open Track", priority = 81)]
        static void RetakePreviewMenu()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            TrackDefinition def = ContentTools.GetOrCreateCatalog().FindTrackByScene(scene.name);
            if (track == null || def == null)
            {
                EditorUtility.DisplayDialog("New Tracks", "Open a track scene that is in the Content Catalog first.", "OK");
                return;
            }
            Texture2D preview = RenderPreview(track, $"{ContentTools.TrackDir}/{scene.name}_Preview.png");
            if (preview == null) return;
            def.preview = preview;
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HoverRacer] New preview for {def.displayName} (from behind the start line).");
        }

        static void BuildWithDialog(TrackPreset preset)
        {
            string path = ScenePathOf(preset);
            if (File.Exists(path) && !EditorUtility.DisplayDialog("New Tracks",
                    $"{path} exists already. Build it again? Your changes in that scene are lost " +
                    $"(the materials and the sky in Content/Tracks/{preset.sceneName} are kept).", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build(preset);
        }

        static string ScenePathOf(TrackPreset preset) => $"{SceneDir}/{preset.sceneName}.unity";
        internal static string ThemeDir(TrackPreset preset) => $"{ContentTools.TrackDir}/{preset.sceneName}";

        // ======================================================================== Build

        static void Build(TrackPreset preset)
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("New Tracks", "The starter scene is missing - run 'HoverRacer/Build Starter Scene' once first. " +
                                                          "The new tracks start as a copy of it (bike, rig, HUD, race logic, opponents).", "OK");
                return;
            }

            // 1. Copy the starter scene, so the new track has the same bike, rig, HUD, race logic and opponents
            string path = ScenePathOf(preset);
            AssetDatabase.DeleteAsset(path);
            if (!AssetDatabase.CopyAsset(ScenePath, path))
            {
                Debug.LogError($"[HoverRacer] Could not copy {ScenePath} to {path}");
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (track == null)
            {
                Debug.LogError("[HoverRacer] The starter scene has no TrackGenerator - rebuild it with 'HoverRacer/Build Starter Scene'.");
                return;
            }

            // 2. Track shape, pads and race start
            ApplyGeometry(preset, track, out int loopKnots);
            ApplyPads(preset, track, loopKnots);
            var race = Object.FindFirstObjectByType<RaceManager>();
            if (race != null) race.startT = 0f;

            // 3. Look: materials, sky, light, fog, scenery, start gate
            ApplyLook(preset, track);

            // 4. Save, list in the build and in the track menu, export the JSON
            EditorSceneManager.SaveScene(scene);
            AddSceneToBuildSettings(path, false);
            Register(preset, track);
            EditorSceneManager.SaveScene(scene);
            TrackJsonTools.Export(preset.sceneName);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = track.gameObject;
            Debug.Log($"[HoverRacer] Built {preset.displayName} ({preset.difficulty}): {path}, {track.Length:0} m. Press Play to drive it.");
        }

        /// <summary>Spline knots (auto-smooth), one section per knot, optional loop.</summary>
        static void ApplyGeometry(TrackPreset preset, TrackGenerator track, out int loopKnots)
        {
            track.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            track.transform.localScale = Vector3.one;

            Spline spline = track.Spline;
            spline.Clear();
            track.sections.Clear();
            foreach (PresetKnot k in preset.knots)
            {
                spline.Add(new BezierKnot((float3)k.position, float3.zero, float3.zero, quaternion.identity), TangentMode.AutoSmooth);
                track.sections.Add(new TrackSection { width = k.width, bank = k.bank, arc = k.arc, wallHeight = k.wallHeight, gap = k.gap });
            }
            spline.Closed = true;

            // Ramp lips and landings: keep the Auto Smooth heading but force the slope
            for (int i = 0; i < preset.knots.Count; i++)
            {
                if (!preset.knots[i].hasPitch) continue;
                BezierKnot knot = spline[i];
                Vector3 tangent = (Vector3)math.rotate(knot.Rotation, knot.TangentOut);
                float len = tangent.magnitude;
                Vector3 flat = new Vector3(tangent.x, 0f, tangent.z).normalized;
                float rad = preset.knots[i].pitch * Mathf.Deg2Rad;
                Vector3 dir = flat * Mathf.Cos(rad) + Vector3.up * Mathf.Sin(rad);
                knot.Rotation = quaternion.LookRotationSafe(dir, Vector3.up);
                knot.TangentIn = new float3(0f, 0f, -len);
                knot.TangentOut = new float3(0f, 0f, len);
                spline.SetTangentMode(i, TangentMode.Continuous);
                spline.SetKnot(i, knot);
            }
            UprightKnots(spline);

            loopKnots = 0;
            if (preset.loopAfterKnot >= 0 && preset.loop != null)
                loopKnots = LoopTool.InsertLoop(track, preset.loopAfterKnot, preset.loop.Clone(), preset.loopWidth, preset.loopArc,
                    track.sections[preset.loopAfterKnot].wallHeight);

            EditorUtility.SetDirty(track.Container);
            EditorUtility.SetDirty(track);
            track.Rebuild();
        }

        /// <summary>Pad rows at the preset's knot positions (knot indices behind a loop are shifted by its knots).</summary>
        static void ApplyPads(TrackPreset preset, TrackGenerator track, int loopKnots)
        {
            var pads = track.GetComponent<PickupPadTrack>();
            if (pads == null) pads = track.gameObject.AddComponent<PickupPadTrack>();
            pads.rows.Clear();
            foreach (PresetPads row in preset.pads)
            {
                float knot = row.knot;
                if (preset.loopAfterKnot >= 0 && knot >= preset.loopAfterKnot + 1) knot += loopKnots;
                float t = track.Spline.ConvertIndexUnit(knot, PathIndexUnit.Knot, PathIndexUnit.Normalized);
                var padRow = new PadRow { t = t, count = row.items.Length, lateral = 0f };
                padRow.items.AddRange(row.items);
                pads.rows.Add(padRow);
            }
            EditorUtility.SetDirty(pads);
        }

        // ======================================================================== Look

        static void ApplyLook(TrackPreset preset, TrackGenerator track)
        {
            TrackTheme th = preset.theme;
            string dir = ThemeDir(preset);
            EnsureFolder(dir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Texture2D grid = GetOrCreateGridTexture();

            // Materials of this track: created once, then yours (the builder never overwrites them)
            Material road = ThemeMaterial(dir, "Road", lit, th.roadBase, th.roadGlow, grid, new Vector2(4f, 1f), 0.75f, 0.4f, true);
            Material edge = ThemeMaterial(dir, "Edge", lit, th.edgeGlow * 0.1f, th.edgeGlow, null, Vector2.one, 0.5f, 0f, true);
            Material ground = ThemeMaterial(dir, "Ground", lit, th.groundBase, th.groundGlow, grid, Vector2.one * th.groundTiling, th.groundSmoothness, 0f, false);
            var mats = new TrackScenery.Materials
            {
                neon = ThemeMaterial(dir, "Neon", lit, th.propNeon * 0.1f, th.propNeon, null, Vector2.one, 0.5f, 0f, false),
                neon2 = ThemeMaterial(dir, "Neon2", lit, th.propNeon2 * 0.1f, th.propNeon2, null, Vector2.one, 0.5f, 0f, false),
                body = ThemeMaterial(dir, "Body", lit, th.propBody, th.propNeon * 0.05f, null, Vector2.one, 0.6f, 0.3f, false),
            };
            track.GetComponent<MeshRenderer>().sharedMaterials = new[] { road, edge };

            // Sky, fog, ambient light, sun
            Material sky = TrackSky.GetOrCreate(dir, th);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = th.ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = th.fog;
            RenderSettings.fogDensity = th.fogDensity;
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = th.fog;
            }
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                light.color = th.lightColor;
                light.intensity = th.lightIntensity;
                light.shadows = LightShadows.None; // Quest-friendly
                light.transform.rotation = Quaternion.LookRotation(-TrackSky.SunDirection(th));
            }

            // Scenery (the old "Decoration" with pylons is replaced) and the optional torii row
            foreach (ToriiRow old in Object.FindObjectsByType<ToriiRow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(old.gameObject);
            TrackScenery.Build(track, th, ground, mats);
            if (preset.toriiSpacing > 0f)
            {
                var row = new GameObject("Torii Row").AddComponent<ToriiRow>();
                row.track = track;
                row.spacing = preset.toriiSpacing;
                row.bodyMaterial = mats.body;
                row.neonMaterial = mats.neon2;
                row.Rebuild();
            }

            // Start gate in the track's colours (material overrides on the prefab instance; the prefab stays magenta)
            StartFinishGate gate = Object.FindFirstObjectByType<StartFinishGate>();
            if (gate == null) gate = StartGateBuilder.AddToScene();
            if (gate != null)
            {
                // Matched by name, so it also works when the prefab was built with older material names
                foreach (Renderer r in gate.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] shared = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < shared.Length; i++)
                    {
                        string n = shared[i] != null ? shared[i].name : "";
                        if (n == "Pylon" || n.StartsWith("Gate_Neon")) { shared[i] = mats.neon; changed = true; }
                        else if (n == "Gate_Lacquer") { shared[i] = mats.body; changed = true; }
                    }
                    if (!changed) continue;
                    r.sharedMaterials = shared;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                gate.Refresh();
            }
        }

        /// <summary>Like StarterSceneBuilder.GetOrCreateMaterial, but in the track's own folder and never overwritten.</summary>
        static Material ThemeMaterial(string dir, string name, Shader shader, Color baseColor, Color emission, Texture2D map,
            Vector2 tiling, float smoothness, float metallic, bool doubleSided)
        {
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (map != null)
            {
                mat.SetTexture("_BaseMap", map);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (emission.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                if (map != null) mat.SetTexture("_EmissionMap", map); // only the grid lines glow
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // "None" leaves the material dark in Unity 6.3
            }
            if (doubleSided) mat.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ======================================================================== Catalog + preview

        static void Register(TrackPreset preset, TrackGenerator track)
        {
            ContentCatalog catalog = ContentTools.GetOrCreateCatalog();
            TrackDefinition def = ContentTools.GetOrCreateTrack(preset.sceneName);
            // Only fill in what is empty, so names, descriptions and laps you changed by hand stay
            if (string.IsNullOrEmpty(def.id)) def.id = preset.id;
            if (string.IsNullOrEmpty(def.nameKey)) def.nameKey = preset.nameKey;
            if (string.IsNullOrEmpty(def.descriptionKey)) def.descriptionKey = preset.descriptionKey;
            if (def.difficulty == TrackDifficulty.None) def.difficulty = preset.difficulty;
            def.displayName = preset.displayName;
            def.sceneName = preset.sceneName;

            Texture2D preview = RenderPreview(track, $"{ContentTools.TrackDir}/{preset.sceneName}_Preview.png");
            if (preview != null) def.preview = preview;
            TrackModelBaker.Bake(def, track); // shape for the spinning model in the menu
            EditorUtility.SetDirty(def);

            if (!catalog.tracks.Contains(def))
            {
                catalog.tracks.Add(def);
                EditorUtility.SetDirty(catalog);
            }
        }

        /// <summary>
        /// Preview picture from a temporary camera (no Scene view needed): high behind the start line, looking along the
        /// track towards the horizon, so the picture shows the road, the scenery and the track's own sky.
        /// </summary>
        static Texture2D RenderPreview(TrackGenerator track, string path)
        {
            TrackFrame start = track.GetWorldFrame(0f);
            TrackFrame ahead = track.GetWorldFrame(Mathf.Clamp01(160f / Mathf.Max(1f, track.Length)));
            Vector3 back = new Vector3(start.forward.x, 0f, start.forward.z).normalized;
            var go = new GameObject("Preview Camera (temporary)");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.fieldOfView = 55f;
                cam.nearClipPlane = 0.5f;
                cam.farClipPlane = 5000f;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                Vector3 eye = start.position - back * 45f + Vector3.up * 22f;
                go.transform.position = eye;
                go.transform.rotation = Quaternion.LookRotation(ahead.position + Vector3.up * 12f - eye);
                return ContentTools.CapturePreview(cam, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
