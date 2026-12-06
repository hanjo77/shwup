using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using static HoverRacer.EditorTools.StarterSceneBuilder;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Menu "HoverRacer/Build Menu Scene": builds the title screen with a track selection page and an empty options panel (the tabbed options are built at runtime by OptionsMenu).
    /// Same neon look as the starter track: dark night, magenta grid floor, glowing pylons and cyan edges.
    /// The menu is a world-space canvas about 2 m in front of the player; it is clicked with a controller
    /// laser (trigger) in VR or with the mouse on the desktop. The camera never moves on its own (VR comfort).
    /// </summary>
    public static class MenuSceneBuilder
    {
        internal const string MenuScenePath = SceneDir + "/MainMenu.unity";

        const float EyeHeight = 1.6f;   // rig height on the desktop; in VR the head pose is recentered onto it
        const float MenuDistance = 2.2f;
        const float CanvasScale = 0.0016f; // 1000 canvas units = 1.6 m
        static readonly Vector2 CanvasSize = new Vector2(1000f, 800f);

        static Font font;

        [MenuItem("HoverRacer/Build Menu Scene", priority = 1)]
        public static void BuildMenuScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                EditorUtility.DisplayDialog("HoverRacer", "URP was not found. Please create the project from the 'Universal 3D' template.", "OK");
                return;
            }

            EnsureFolder(GenDir);
            EnsureFolder(SceneDir);
            font = GameFont.Default;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materials (shared with the starter track) ----------
            Texture2D grid = GetOrCreateGridTexture();
            Material edgeMat = GetOrCreateMaterial("TrackEdge", lit, NeonCyan * 0.3f, NeonCyan * 3f, null, Vector2.one, 0.5f, 0f, true);
            Material pylonMat = GetOrCreateMaterial("Pylon", lit, NeonMagenta * 0.3f, NeonMagenta * 3f, null, Vector2.one, 0.5f, 0f, false);
            Material bikeMat = GetOrCreateMaterial("BikeBody", lit, new Color(0.85f, 0.87f, 0.9f), Color.black, null, Vector2.one, 0.85f, 0.6f, false);
            Material bikeGlowMat = GetOrCreateMaterial("BikeGlow", lit, NeonOrange * 0.4f, NeonOrange * 4f, null, Vector2.one, 0.5f, 0f, false);
            // Finer grid than the track's ground, because here the floor is right below the player
            Material floorMat = GetOrCreateMaterial("MenuFloor", lit, new Color(0.01f, 0.01f, 0.03f), NeonMagenta * 1.2f, grid, new Vector2(500f, 500f), 0.2f, 0f, false);

            // ---------- Environment ----------
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Night;
            RenderSettings.fogDensity = 0.012f; // denser than on the track: the neon lines fade out into the dark

            var lightGO = new GameObject("Directional Light");
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.75f, 0.8f, 1f);
            light.intensity = 0.8f;
            light.shadows = LightShadows.None;
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            CreateGlobalVolume("MenuPostProcessing");
            new GameObject("Scene Music").AddComponent<SceneMusic>(); // empty = the Sound Profile's menu music

            // ---------- Player rig ----------
            var rig = new GameObject("XR Rig").transform;
            rig.position = new Vector3(0f, EyeHeight, 0f);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(rig, false);
            var cam = camGO.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camGO.AddComponent<AudioListener>();
            var head = camGO.AddComponent<HeadPoseTracker>();
            camGO.AddComponent<DesktopMenuPointer>();

            CreateHand(rig, head, XRNode.LeftHand, "Left Hand", edgeMat, pylonMat);
            CreateHand(rig, head, XRNode.RightHand, "Right Hand", edgeMat, pylonMat);

            // ---------- Scenery ----------
            BuildScenery(floorMat, edgeMat, pylonMat);

            var bikeStand = new GameObject("Bike Display").transform;
            bikeStand.position = new Vector3(2.4f, 0.9f, 3.6f);
            bikeStand.rotation = Quaternion.Euler(0f, -30f, 0f);
            CreateBikeVisual(bikeStand, bikeMat, bikeGlowMat);
            bikeStand.gameObject.AddComponent<Turntable>();

            // Spinning model of the chosen track, opposite the bike (filled from the baked TrackLayout)
            var trackModel = new GameObject("Track Model").AddComponent<TrackHologram>();
            trackModel.transform.position = new Vector3(-2.4f, 1.35f, 3.6f);

            // ---------- Menu ----------
            ContentTools.GetOrCreateCatalog(); // tracks and bikes for the track selection
            MainMenu menu = BuildMenu(edgeMat, pylonMat);
            menu.bikeDisplay = bikeStand;
            menu.trackModel = trackModel;

            // ---------- Save ----------
            EditorSceneManager.SaveScene(scene, MenuScenePath);
            AddSceneToBuildSettings(MenuScenePath, true); // index 0 = the scene the game starts with
            AssetDatabase.SaveAssets();
            Debug.Log("[HoverRacer] Menu scene built: " + MenuScenePath +
                      "  -> press Play. 'Start race' opens the track selection (tracks/bikes: Assets/HoverRacer/Resources/ContentCatalog).");
        }

        // ======================================================================== Rig

        static void CreateHand(Transform rig, HeadPoseTracker head, XRNode node, string name, Material bodyMat, Material rayMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(rig, false);

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, Vector3.forward * 2f);
            line.widthMultiplier = 0.004f;
            line.sharedMaterial = rayMat;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            // Placeholder controller: a small glowing stick
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Controller (placeholder)";
            Object.DestroyImmediate(body.GetComponent<Collider>()); // must not block the pointer ray
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            body.transform.localScale = new Vector3(0.03f, 0.03f, 0.12f);
            body.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            var pointer = go.AddComponent<MenuPointer>();
            pointer.hand = node;
            pointer.head = head;
            pointer.line = line;
            pointer.visual = body;
        }

        // ======================================================================== Scenery

        static void BuildScenery(Material floorMat, Material edgeMat, Material pylonMat)
        {
            var root = new GameObject("Scenery").transform;

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor Grid";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(root, false);
            floor.transform.localScale = new Vector3(300f, 1f, 300f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            // Two cyan lines running into the distance, like the edges of a track
            for (int side = -1; side <= 1; side += 2)
                Box(root, "Edge Line", new Vector3(side * 7f, 0.05f, 150f), new Vector3(0.12f, 0.1f, 300f), edgeMat);

            // Glowing pylons along both sides, fading into the fog
            for (int i = 0; i < 12; i++)
            {
                float z = 6f + i * 14f;
                for (int side = -1; side <= 1; side += 2)
                    Box(root, "Pylon", new Vector3(side * 10f, 5f, z), new Vector3(0.5f, 10f, 0.5f), pylonMat);
            }
        }

        static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ======================================================================== Menu

        static MainMenu BuildMenu(Material edgeMat, Material pylonMat)
        {
            var root = new GameObject("Menu");
            var menu = root.AddComponent<MainMenu>();
            Vector3 center = new Vector3(0f, EyeHeight - 0.05f, MenuDistance);

            var canvasGO = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(root.transform, false);
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            canvasGO.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f; // sharper text in world space
            var crt = (RectTransform)canvasGO.transform;
            crt.sizeDelta = CanvasSize;
            crt.position = center;
            crt.localScale = Vector3.one * CanvasScale;

            // Dark backplate + glowing 3D frame (real geometry, so bloom makes it glow like the track edges)
            Image plate = Stretch(crt, "Backplate").gameObject.AddComponent<Image>();
            plate.color = new Color(0.02f, 0.02f, 0.06f, 0.94f);
            BuildNeonFrame(root.transform, center, CanvasSize * CanvasScale, edgeMat, pylonMat);

            // ---------- Main panel ----------
            RectTransform main = Stretch(crt, "Main Panel");
            Text title = Label(main, "Title", "SHWUP", 180, new Vector2(0f, 250f), new Vector2(1000f, 220f), NeonCyan, FontStyle.Bold);
            ChromaShadow(title);
            Line(main, new Vector2(0f, 145f), 560f);
            Label(main, "Subtitle", "SIMPLE HOVERBIKES WITH UNEXPECTED POWERS", 26, new Vector2(0f, 112f), new Vector2(1000f, 40f),
                new Color(0.75f, 0.8f, 0.95f), FontStyle.Normal);

            MenuButton start = Button(main, "Start Button", "menu.start", new Vector2(0f, 10f), new Vector2(480f, 84f));
            MenuButton options = Button(main, "Options Button", "menu.options", new Vector2(0f, -100f), new Vector2(480f, 84f));
            MenuButton quit = Button(main, "Quit Button", "menu.quit", new Vector2(0f, -210f), new Vector2(480f, 84f));
            Localized(Label(main, "Hint", "", 22, new Vector2(0f, -330f), new Vector2(1000f, 40f), new Color(0.5f, 0.55f, 0.7f), FontStyle.Normal), "menu.hint");

            // ---------- Track selection panel ----------
            // Texts, picture and arrow visibility are filled in by MainMenu from the content catalog
            Color softText = new Color(0.75f, 0.8f, 0.95f);
            RectTransform trackPanel = Stretch(crt, "Track Panel");
            // League row on top: "[<]  (icon) FUNKEN-LIGA  [>]" - chosen first, it decides the opponents and the unlocked tracks
            Text leagueName = Label(trackPanel, "League Name", "", 54, new Vector2(0f, 340f), new Vector2(560f, 80f), NeonCyan, FontStyle.Bold);
            ChromaShadow(leagueName);
            RectTransform leagueIconRect = Centered(trackPanel, "League Icon", new Vector2(-200f, 340f), new Vector2(72f, 72f));
            var leagueIcon = leagueIconRect.gameObject.AddComponent<Image>();
            leagueIcon.raycastTarget = false;
            leagueIcon.preserveAspect = true;
            MenuButton leaguePrev = Button(trackPanel, "League Prev", null, new Vector2(-400f, 340f), new Vector2(84f, 72f));
            leaguePrev.label.text = "<";
            MenuButton leagueNext = Button(trackPanel, "League Next", null, new Vector2(400f, 340f), new Vector2(84f, 72f));
            leagueNext.label.text = ">";
            Line(trackPanel, new Vector2(0f, 292f), 560f);

            // Preview picture (16:9) with a cyan frame; the "no preview" text sits on top when there is no picture
            RectTransform previewRect = Centered(trackPanel, "Track Preview", new Vector2(0f, 160f), new Vector2(400f, 225f));
            var preview = previewRect.gameObject.AddComponent<RawImage>();
            preview.raycastTarget = false;
            preview.color = new Color(0.06f, 0.06f, 0.12f);
            var previewFrame = previewRect.gameObject.AddComponent<Outline>();
            previewFrame.effectColor = NeonCyan;
            previewFrame.effectDistance = new Vector2(3f, -3f);
            Text previewMissing = Localized(Label(previewRect, "No Preview", "", 26, Vector2.zero, new Vector2(400f, 225f), new Color(0.5f, 0.55f, 0.7f), FontStyle.Normal), "track.nopreview");

            MenuButton trackPrev = Button(trackPanel, "Track Prev", null, new Vector2(-300f, 160f), new Vector2(90f, 140f));
            trackPrev.label.text = "<";
            trackPrev.label.fontSize = 64;
            MenuButton trackNext = Button(trackPanel, "Track Next", null, new Vector2(300f, 160f), new Vector2(90f, 140f));
            trackNext.label.text = ">";
            trackNext.label.fontSize = 64;

            Text trackName = Label(trackPanel, "Track Name", "", 48, new Vector2(0f, 10f), new Vector2(1000f, 60f), NeonCyan, FontStyle.Bold);
            ChromaShadow(trackName);
            Text trackDescription = Label(trackPanel, "Track Description", "", 24, new Vector2(0f, -38f), new Vector2(900f, 36f), softText, FontStyle.Normal);
            Text trackBest = Label(trackPanel, "Track Best", "", 22, new Vector2(0f, -72f), new Vector2(900f, 30f), new Color(1f, 0.74f, 0.18f), FontStyle.Normal);
            Text trackInfo = Label(trackPanel, "Track Info", "", 20, new Vector2(0f, -103f), new Vector2(900f, 28f), new Color(0.5f, 0.55f, 0.7f), FontStyle.Normal);

            // Round badge on the top right corner of the preview frame: trophy (best place in this league) or red lock
            RectTransform badgeRect = Centered(previewRect, "Track Badge", new Vector2(190f, 102f), new Vector2(84f, 84f));
            var trackBadge = badgeRect.gameObject.AddComponent<Image>();
            trackBadge.raycastTarget = false;
            trackBadge.preserveAspect = true;
            trackBadge.enabled = false;

            // "BIKE: PROTOTYPE  [<] [>]"
            Text bikeLabel = RpmRow(trackPanel, "Bike", -152f, out MenuButton bikePrev, out MenuButton bikeNext);
            bikePrev.label.text = "<";
            bikeNext.label.text = ">";

            MenuButton go = Button(trackPanel, "Go Button", "track.go", new Vector2(0f, -235f), new Vector2(480f, 84f));
            MenuButton trackBack = Button(trackPanel, "Back Button", "options.back", new Vector2(0f, -330f), new Vector2(480f, 72f));
            trackPanel.gameObject.SetActive(false);

            // ---------- Options panel ----------
            // Empty: MainMenu builds the shared, tabbed options page (OptionsMenu) into it at runtime,
            // the same page the phone version shows in its pause menu.
            RectTransform opts = Stretch(crt, "Options Panel");
            opts.gameObject.SetActive(false);

            // ---------- Wiring (visible in the Inspector under each button's "On Click") ----------
            menu.mainPanel = main.gameObject;
            menu.trackPanel = trackPanel.gameObject;
            menu.leagueName = leagueName;
            menu.leagueIcon = leagueIcon;
            menu.leaguePrevButton = leaguePrev;
            menu.leagueNextButton = leagueNext;
            menu.goButton = go;
            menu.trackPreview = preview;
            menu.trackPreviewMissing = previewMissing;
            menu.trackName = trackName;
            menu.trackDescription = trackDescription;
            menu.trackInfo = trackInfo;
            menu.trackBest = trackBest;
            menu.trackBadge = trackBadge;
            menu.bikeLabel = bikeLabel;
            menu.trackPrevButton = trackPrev;
            menu.trackNextButton = trackNext;
            menu.bikePrevButton = bikePrev;
            menu.bikeNextButton = bikeNext;
            menu.optionsPanel = opts.gameObject;
            UnityEventTools.AddPersistentListener(start.onClick, new UnityAction(menu.ShowTrackSelect));
            UnityEventTools.AddPersistentListener(go.onClick, new UnityAction(menu.StartRace));
            UnityEventTools.AddPersistentListener(trackBack.onClick, new UnityAction(menu.ShowMain));
            UnityEventTools.AddIntPersistentListener(leaguePrev.onClick, menu.ChangeLeague, -1);
            UnityEventTools.AddIntPersistentListener(leagueNext.onClick, menu.ChangeLeague, 1);
            UnityEventTools.AddIntPersistentListener(trackPrev.onClick, menu.ChangeTrack, -1);
            UnityEventTools.AddIntPersistentListener(trackNext.onClick, menu.ChangeTrack, 1);
            UnityEventTools.AddIntPersistentListener(bikePrev.onClick, menu.ChangeBike, -1);
            UnityEventTools.AddIntPersistentListener(bikeNext.onClick, menu.ChangeBike, 1);
            UnityEventTools.AddPersistentListener(options.onClick, new UnityAction(menu.ShowOptions));
            UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(menu.Quit));
            return menu;
        }

        /// <summary>Thin glowing bars around the canvas: cyan top and bottom, magenta sides.</summary>
        static void BuildNeonFrame(Transform parent, Vector3 center, Vector2 size, Material horizontal, Material vertical)
        {
            const float t = 0.014f; // bar thickness (m)
            var frame = new GameObject("Neon Frame").transform;
            frame.SetParent(parent, false);
            frame.position = center + Vector3.forward * 0.01f; // just behind the canvas
            float w = size.x + t, h = size.y + t;
            Box(frame, "Top", new Vector3(0f, size.y * 0.5f, 0f), new Vector3(w, t, t), horizontal);
            Box(frame, "Bottom", new Vector3(0f, -size.y * 0.5f, 0f), new Vector3(w, t, t), horizontal);
            Box(frame, "Left", new Vector3(-size.x * 0.5f, 0f, 0f), new Vector3(t, h, t), vertical);
            Box(frame, "Right", new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(t, h, t), vertical);
        }

        // ======================================================================== UI helpers

        /// <summary>Empty child that fills its parent.</summary>
        static RectTransform Stretch(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Child of fixed size, positioned relative to the parent's centre.</summary>
        static RectTransform Centered(RectTransform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        static Text Label(RectTransform parent, string name, string content, int size, Vector2 position, Vector2 rectSize, Color color, FontStyle style)
        {
            RectTransform rt = Centered(parent, name, position, rectSize);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        /// <summary>Adds a LocalizedText and shows the current translation right away (also in the editor).</summary>
        static Text Localized(Text text, string key)
        {
            text.gameObject.AddComponent<LocalizedText>().key = key;
            text.text = Localization.Get(key);
            return text;
        }

        /// <summary>Magenta copy slightly offset behind the text: a cheap "chromatic" cyberpunk look.</summary>
        static void ChromaShadow(Text text)
        {
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = NeonMagenta;
            shadow.effectDistance = new Vector2(5f, -5f);
        }

        static void Line(RectTransform parent, Vector2 position, float width)
        {
            var img = Centered(parent, "Line", position, new Vector2(width, 4f)).gameObject.AddComponent<Image>();
            img.color = NeonMagenta;
            img.raycastTarget = false;
        }

        /// <summary>One "THRUST FROM 10 RPM  [-] [+]" row (sensor page, lap count in the options).</summary>
        static Text RpmRow(RectTransform parent, string name, float y, out MenuButton minus, out MenuButton plus)
        {
            Text label = Label(parent, name + " Label", "", 32, new Vector2(-110f, y), new Vector2(560f, 60f), new Color(0.75f, 0.8f, 0.95f), FontStyle.Bold);
            label.alignment = TextAnchor.MiddleLeft;
            minus = Button(parent, name + " Minus", null, new Vector2(250f, y), new Vector2(84f, 60f));
            minus.label.text = "-";
            plus = Button(parent, name + " Plus", null, new Vector2(350f, y), new Vector2(84f, 60f));
            plus.label.text = "+";
            return label;
        }

        static MenuButton Button(RectTransform parent, string name, string key, Vector2 position, Vector2 size)
        {
            RectTransform rt = Centered(parent, name, position, size);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);

            Text label = Label(rt, "Label", "", 40, Vector2.zero, size, NeonCyan, FontStyle.Bold);
            if (!string.IsNullOrEmpty(key)) Localized(label, key);

            var button = rt.gameObject.AddComponent<MenuButton>(); // also adds the BoxCollider
            button.background = bg;
            button.label = label;
            button.frame = outline;
            button.FitColliderToRect();
            bg.color = button.backgroundNormal;
            outline.effectColor = button.frameNormal;
            return button;
        }
    }
}
