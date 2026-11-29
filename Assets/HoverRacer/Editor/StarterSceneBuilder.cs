using System.Collections.Generic;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UI;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Menü "HoverRacer": erzeugt per Klick eine spielbare Starter-Szene
    /// (Strecke, Hoverbike mit VR-Rig, HUD, Licht, Post-Processing, Deko).
    /// Alles wird mit Code gebaut - ideal, um nachzulesen, wie die Teile zusammenhängen.
    /// </summary>
    public static class StarterSceneBuilder
    {
        const string Root = "Assets/HoverRacer";
        const string GenDir = Root + "/Generated";
        const string SceneDir = Root + "/Scenes";
        const string ScenePath = SceneDir + "/StarterTrack.unity";

        static readonly Color NeonCyan = new Color(0.1f, 0.9f, 1f);
        static readonly Color NeonMagenta = new Color(1f, 0.15f, 0.75f);
        static readonly Color NeonOrange = new Color(1f, 0.45f, 0.05f);
        static readonly Color Night = new Color(0.02f, 0.02f, 0.06f);

        [MenuItem("HoverRacer/Starter-Szene erstellen", priority = 0)]
        public static void BuildStarterScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                EditorUtility.DisplayDialog("HoverRacer",
                    "URP wurde nicht gefunden. Bitte das Projekt mit der Vorlage 'Universal 3D' erstellen (siehe ANLEITUNG.md).", "OK");
                return;
            }

            EnsureFolder(GenDir);
            EnsureFolder(SceneDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materialien ----------
            Texture2D grid = GetOrCreateGridTexture();
            Material trackMat = GetOrCreateMaterial("Track", lit, new Color(0.05f, 0.06f, 0.09f), NeonCyan * 0.6f, grid, new Vector2(4f, 1f), 0.75f, 0.4f, true);
            Material edgeMat = GetOrCreateMaterial("TrackEdge", lit, NeonCyan * 0.3f, NeonCyan * 3f, null, Vector2.one, 0.5f, 0f, true);
            Material groundMat = GetOrCreateMaterial("Ground", lit, new Color(0.01f, 0.01f, 0.03f), NeonMagenta * 1.2f, grid, new Vector2(150f, 150f), 0.2f, 0f, false);
            Material bikeMat = GetOrCreateMaterial("BikeBody", lit, new Color(0.85f, 0.87f, 0.9f), Color.black, null, Vector2.one, 0.85f, 0.6f, false);
            Material bikeGlowMat = GetOrCreateMaterial("BikeGlow", lit, NeonOrange * 0.4f, NeonOrange * 4f, null, Vector2.one, 0.5f, 0f, false);
            Material pylonMat = GetOrCreateMaterial("Pylon", lit, NeonMagenta * 0.3f, NeonMagenta * 3f, null, Vector2.one, 0.5f, 0f, false);

            HoverbikeProfile profile = GetOrCreateProfile();
            PhysicsMaterial frictionless = GetOrCreatePhysicsMaterial();

            // ---------- Umgebung ----------
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Night;
            RenderSettings.fogDensity = 0.0012f;

            var lightGO = new GameObject("Directional Light");
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.75f, 0.8f, 1f);
            light.intensity = 0.8f;
            light.shadows = LightShadows.None; // Quest-freundlich
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Volume volume = CreateGlobalVolume();

            // ---------- Strecke ----------
            TrackGenerator track = CreateTrack(trackMat, edgeMat);

            // ---------- Hoverbike ----------
            TrackFrame start = track.GetWorldFrame(0f);
            var bikeGO = new GameObject("Hoverbike");
            bikeGO.transform.SetPositionAndRotation(start.position + start.up * profile.hoverHeight,
                Quaternion.LookRotation(start.forward, start.up));

            var rb = bikeGO.AddComponent<Rigidbody>();
            rb.mass = 200f;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotation;

            var box = bikeGO.AddComponent<BoxCollider>();
            box.size = new Vector3(0.8f, 0.6f, 2.2f);
            box.center = new Vector3(0f, 0.1f, 0f);
            box.sharedMaterial = frictionless;

            Transform visual = CreateBikeVisual(bikeGO.transform, bikeMat, bikeGlowMat);

            // VR-Rig: CameraRig = Sitzpunkt, Kamera bewegt sich relativ dazu mit dem Kopf
            var rigGO = new GameObject("CameraRig (Sitzpunkt)");
            rigGO.transform.SetParent(bikeGO.transform, false);
            rigGO.transform.localPosition = new Vector3(0f, 0.75f, -0.25f);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(rigGO.transform, false);
            var cam = camGO.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 3000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camGO.AddComponent<AudioListener>();
            var head = camGO.AddComponent<HeadPoseTracker>();

            var input = bikeGO.AddComponent<BikeInput>();
            input.head = head;

            var controller = bikeGO.AddComponent<HoverbikeController>();
            controller.profile = profile;
            controller.input = input;
            controller.visual = visual;

            // ---------- Renn-Logik ----------
            var raceGO = new GameObject("Race");
            var race = raceGO.AddComponent<RaceManager>();
            race.track = track;
            race.bike = controller;
            race.input = input;

            // ---------- HUD ----------
            CreateHUD(bikeGO.transform, controller, race, input);

            // ---------- Komfort ----------
            var vignette = volume.gameObject.AddComponent<SpeedVignette>();
            vignette.volume = volume;
            vignette.bike = controller;
            vignette.input = input;

            // ---------- Deko ----------
            BuildDecoration(track, groundMat, pylonMat);

            // ---------- Speichern ----------
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = track.gameObject;
            Debug.Log("[HoverRacer] Starter-Szene erstellt: " + ScenePath + "  -> Play drücken (Desktop: WASD) oder Headset über Link verbinden.");
        }

        [MenuItem("HoverRacer/Deko neu verteilen", priority = 20)]
        public static void RebuildDecorationMenu()
        {
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (track == null)
            {
                EditorUtility.DisplayDialog("HoverRacer", "Keine Strecke (TrackGenerator) in der Szene gefunden.", "OK");
                return;
            }
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Texture2D grid = GetOrCreateGridTexture();
            Material groundMat = GetOrCreateMaterial("Ground", lit, new Color(0.01f, 0.01f, 0.03f), NeonMagenta * 1.2f, grid, new Vector2(150f, 150f), 0.2f, 0f, false);
            Material pylonMat = GetOrCreateMaterial("Pylon", lit, NeonMagenta * 0.3f, NeonMagenta * 3f, null, Vector2.one, 0.5f, 0f, false);
            track.Rebuild();
            BuildDecoration(track, groundMat, pylonMat);
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
        }

        // ======================================================================== Strecke

        static TrackGenerator CreateTrack(Material trackMat, Material edgeMat)
        {
            const float S = 1.5f; // Massstab der Beispielstrecke (~1.5 km)
            // Rundkurs im Uhrzeigersinn (nur Rechtskurven) mit Steilkurven, einer Halfpipe und einer Röhre
            var points = new List<Vector3>
            {
                new Vector3(0, 0, 0),
                new Vector3(0, 0, 150),
                new Vector3(60, 8, 230),
                new Vector3(160, 12, 230),
                new Vector3(230, 10, 150),
                new Vector3(230, 4, 0),
                new Vector3(200, 0, -110),
                new Vector3(120, 0, -130),
                new Vector3(40, 0, -100),
            };
            var sections = new List<TrackSection>
            {
                new TrackSection { width = 14, bank = 0,  arc = 0,   wallHeight = 1.2f }, // Start/Ziel
                new TrackSection { width = 14, bank = 0,  arc = 0,   wallHeight = 1.2f },
                new TrackSection { width = 16, bank = 25, arc = 0,   wallHeight = 1.2f }, // Steilkurve
                new TrackSection { width = 16, bank = 0,  arc = 30,  wallHeight = 1.2f }, // leicht gewölbt
                new TrackSection { width = 14, bank = 20, arc = 0,   wallHeight = 1.2f },
                new TrackSection { width = 20, bank = 0,  arc = 140, wallHeight = 1.2f }, // Halfpipe
                new TrackSection { width = 28, bank = 0,  arc = 320, wallHeight = 1.2f }, // Röhre (oben offen)
                new TrackSection { width = 18, bank = 10, arc = 140, wallHeight = 1.2f },
                new TrackSection { width = 14, bank = 25, arc = 0,   wallHeight = 1.2f },
            };

            var go = new GameObject("Track");
            var container = go.AddComponent<SplineContainer>();
            var spline = new Spline();
            foreach (Vector3 p in points)
                spline.Add(new BezierKnot((float3)(p * S)), TangentMode.AutoSmooth);
            spline.Closed = true;
            container.Spline = spline;

            var gen = go.AddComponent<TrackGenerator>();
            gen.sections = sections;
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { trackMat, edgeMat };
            gen.Rebuild();
            return gen;
        }

        // ======================================================================== Bike-Modell

        static Transform CreateBikeVisual(Transform bike, Material body, Material glow)
        {
            // Platzhalter aus Grundformen - ersetze "Visual" später durch dein eigenes Modell!
            var visual = new GameObject("Visual (dein Modell hier)").transform;
            visual.SetParent(bike, false);

            Part(PrimitiveType.Capsule, visual, "Rumpf", new Vector3(0f, 0.05f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.5f, 1.1f, 0.4f), body);
            Part(PrimitiveType.Cube, visual, "Verkleidung", new Vector3(0f, 0.3f, 0.75f), new Vector3(-20f, 0f, 0f), new Vector3(0.45f, 0.25f, 0.6f), body);
            Part(PrimitiveType.Cube, visual, "Lenker", new Vector3(0f, 0.45f, 0.55f), Vector3.zero, new Vector3(0.9f, 0.05f, 0.05f), body);
            Part(PrimitiveType.Cube, visual, "Sitz", new Vector3(0f, 0.3f, -0.35f), Vector3.zero, new Vector3(0.35f, 0.1f, 0.7f), body);
            Part(PrimitiveType.Cylinder, visual, "Antrieb vorne", new Vector3(0f, -0.25f, 0.85f), Vector3.zero, new Vector3(0.75f, 0.05f, 0.75f), glow);
            Part(PrimitiveType.Cylinder, visual, "Antrieb hinten", new Vector3(0f, -0.25f, -0.85f), Vector3.zero, new Vector3(0.75f, 0.05f, 0.75f), glow);
            Part(PrimitiveType.Cube, visual, "Rücklicht", new Vector3(0f, 0.15f, -1.12f), Vector3.zero, new Vector3(0.3f, 0.06f, 0.04f), glow);
            return visual;
        }

        static void Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>()); // Physik macht nur der BoxCollider am Bike
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ======================================================================== HUD

        static void CreateHUD(Transform bike, HoverbikeController controller, RaceManager race, BikeInput input)
        {
            var canvasGO = new GameObject("HUD (Cockpit)", typeof(RectTransform), typeof(Canvas));
            canvasGO.transform.SetParent(bike, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)canvasGO.transform;
            rt.sizeDelta = new Vector2(500f, 260f);
            rt.localPosition = new Vector3(0f, 0.62f, 0.85f);
            rt.localRotation = Quaternion.Euler(25f, 0f, 0f); // leicht zum Fahrer gekippt
            rt.localScale = Vector3.one * 0.0009f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Text speed = MakeText(canvasGO.transform, "Tempo", font, 64, TextAnchor.UpperCenter, new Vector2(0f, 0.62f), new Vector2(1f, 1f), NeonCyan);
            Text info = MakeText(canvasGO.transform, "Info", font, 26, TextAnchor.UpperCenter, new Vector2(0f, 0f), new Vector2(1f, 0.62f), Color.white);

            var hud = canvasGO.AddComponent<BikeHUD>();
            hud.bike = controller;
            hud.race = race;
            hud.input = input;
            hud.speedText = speed;
            hud.infoText = info;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return text;
        }

        // ======================================================================== Deko

        static void BuildDecoration(TrackGenerator track, Material groundMat, Material pylonMat)
        {
            GameObject old = GameObject.Find("Deko");
            if (old != null) Object.DestroyImmediate(old);
            var deko = new GameObject("Deko").transform;

            // Leuchtendes Bodengitter weit unten: gibt dem Auge Tiefe und Tempo-Gefühl
            Bounds b = track.GetComponent<MeshRenderer>().bounds;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Bodengitter";
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.transform.SetParent(deko, false);
            ground.transform.position = new Vector3(b.center.x, b.min.y - 60f, b.center.z);
            ground.transform.localScale = new Vector3(300f, 1f, 300f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            // Leuchtpylonen am Streckenrand: nahe vorbeiziehende Objekte machen Geschwindigkeit spürbar
            float length = track.Length;
            int count = Mathf.Max(4, Mathf.FloorToInt(length / 40f));
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                TrackFrame f = track.GetWorldFrame(t);
                if (f.arc > 90f) continue; // nicht bei Röhren/Halfpipes
                float side = (i % 2 == 0) ? 1f : -1f;
                Vector3 basePos = f.position + f.right * (side * (f.width * 0.5f + 5f)) - f.up * 3f;

                GameObject pylon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pylon.name = "Pylon " + i;
                Object.DestroyImmediate(pylon.GetComponent<Collider>());
                pylon.transform.SetParent(deko, false);
                pylon.transform.position = basePos + f.up * 5f;
                pylon.transform.rotation = Quaternion.LookRotation(f.forward, f.up);
                pylon.transform.localScale = new Vector3(0.5f, 10f, 0.5f);
                pylon.GetComponent<MeshRenderer>().sharedMaterial = pylonMat;
            }
        }

        // ======================================================================== Post-Processing

        static Volume CreateGlobalVolume()
        {
            string path = GenDir + "/PostProcessing.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 1.2f;
            bloom.threshold.value = 0.9f;
            bloom.scatter.value = 0.6f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.15f;
            vignette.smoothness.value = 0.5f;
            AssetDatabase.AddObjectToAsset(vignette, profile);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tonemapping, profile);

            EditorUtility.SetDirty(profile);

            var go = new GameObject("Global Volume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return volume;
        }

        // ======================================================================== Assets

        static Material GetOrCreateMaterial(string name, Shader shader, Color baseColor, Color emission, Texture2D map,
            Vector2 tiling, float smoothness, float metallic, bool doubleSided)
        {
            string path = $"{GenDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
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
                if (map != null) mat.SetTexture("_EmissionMap", map); // nur die Gitterlinien leuchten
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (doubleSided) mat.SetFloat("_Cull", 0f); // beidseitig sichtbar (Röhren von aussen)
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D GetOrCreateGridTexture()
        {
            string path = GenDir + "/Grid.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            const int size = 128, line = 3;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Grid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool isLine = x < line || y < line;
                pixels[y * size + x] = isLine ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static HoverbikeProfile GetOrCreateProfile()
        {
            string path = GenDir + "/DefaultHoverbike.asset";
            var profile = AssetDatabase.LoadAssetAtPath<HoverbikeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<HoverbikeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        static PhysicsMaterial GetOrCreatePhysicsMaterial()
        {
            string path = GenDir + "/Frictionless.physicMaterial";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat != null) return mat;
            mat = new PhysicsMaterial("Frictionless")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0.05f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
