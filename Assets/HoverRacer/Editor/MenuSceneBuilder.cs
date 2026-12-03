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
    /// Menu "HoverRacer/Build Menu Scene": builds the title screen with a track selection page, an options page (language dropdown) and a cadence sensor page.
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
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

            // ---------- Menu ----------
            ContentTools.GetOrCreateCatalog(); // tracks and bikes for the track selection
            MainMenu menu = BuildMenu(edgeMat, pylonMat);
            menu.bikeDisplay = bikeStand;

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
            Text trackTitle = Localized(Label(trackPanel, "Title", "", 60, new Vector2(0f, 340f), new Vector2(1000f, 80f), NeonCyan, FontStyle.Bold), "track.title");
            ChromaShadow(trackTitle);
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
            Text trackInfo = Label(trackPanel, "Track Info", "", 22, new Vector2(0f, -76f), new Vector2(900f, 32f), new Color(0.5f, 0.55f, 0.7f), FontStyle.Normal);

            // "BIKE: PROTOTYPE  [<] [>]"
            Text bikeLabel = RpmRow(trackPanel, "Bike", -145f, out MenuButton bikePrev, out MenuButton bikeNext);
            bikePrev.label.text = "<";
            bikeNext.label.text = ">";

            MenuButton go = Button(trackPanel, "Go Button", "track.go", new Vector2(0f, -235f), new Vector2(480f, 84f));
            MenuButton trackBack = Button(trackPanel, "Back Button", "options.back", new Vector2(0f, -330f), new Vector2(480f, 72f));
            trackPanel.gameObject.SetActive(false);

            // ---------- Options panel ----------
            RectTransform opts = Stretch(crt, "Options Panel");
            Text optTitle = Localized(Label(opts, "Title", "", 96, new Vector2(0f, 310f), new Vector2(1000f, 140f), NeonCyan, FontStyle.Bold), "options.title");
            ChromaShadow(optTitle);
            Line(opts, new Vector2(0f, 245f), 560f);
            Localized(Label(opts, "Language Label", "", 34, new Vector2(0f, 205f), new Vector2(600f, 50f), new Color(0.75f, 0.8f, 0.95f), FontStyle.Normal), "options.language");

            // Language dropdown: the button shows the current language; its list is built at the end (drawn on top)
            MenuButton languageDropdown = Button(opts, "Language Dropdown", null, new Vector2(0f, 140f), new Vector2(480f, 70f));
            languageDropdown.label.text = Localization.NativeName(Localization.Current).ToUpperInvariant() + "  ▼";

            // Opens the cadence sensor page
            MenuButton sensorOpen = Button(opts, "Cadence Sensor Button", "options.cadence", new Vector2(0f, 64f), new Vector2(600f, 66f));

            // The player's own body on the bike on/off (label filled in by MainMenu)
            MenuButton bodyToggle = Button(opts, "Player Body Button", null, new Vector2(0f, -10f), new Vector2(600f, 66f));
            bodyToggle.label.text = Localization.Get(RiderSettings.ShowPlayerBody ? "options.body.on" : "options.body.off");

            // Camera shake on hits on/off, off by default (label filled in by MainMenu)
            MenuButton shakeToggle = Button(opts, "Camera Shake Button", null, new Vector2(0f, -84f), new Vector2(600f, 66f));
            shakeToggle.label.text = Localization.Get(ComfortSettings.CameraShake ? "options.shake.on" : "options.shake.off");

            // Laps per race: "LAPS: 3  [-] [+]" (text filled in by MainMenu)
            // Music and effects volume: "MUSIC: 60 %  [-] [+]" (text filled in by MainMenu)
            Text musicLabel = RpmRow(opts, "Music", -156f, out MenuButton musicMinus, out MenuButton musicPlus);
            musicLabel.text = Localization.Format("options.music", Mathf.RoundToInt(SoundSettings.MusicVolume * 100f));
            Text effectsLabel = RpmRow(opts, "Effects", -222f, out MenuButton effectsMinus, out MenuButton effectsPlus);
            effectsLabel.text = Localization.Format("options.effects", Mathf.RoundToInt(SoundSettings.EffectsVolume * 100f));

            Text lapsLabel = RpmRow(opts, "Laps", -288f, out MenuButton lapsMinus, out MenuButton lapsPlus);
            lapsLabel.text = Localization.Format("options.laps", RaceSettings.Laps);

            MenuButton back = Button(opts, "Back Button", "options.back", new Vector2(0f, -360f), new Vector2(480f, 60f));

            // Built last so it is drawn over the other options while open
            MenuButton[] languageItems = BuildLanguageList(opts, new Vector2(0f, 103f), out GameObject languageList);
            opts.gameObject.SetActive(false);

            // ---------- Cadence sensor page ----------
            // Labels of the toggle, device and rpm texts are filled in by MainMenu at runtime
            Color soft = new Color(0.5f, 0.55f, 0.7f);
            RectTransform sensor = Stretch(crt, "Sensor Panel");
            Text sensorTitle = Localized(Label(sensor, "Title", "", 60, new Vector2(0f, 310f), new Vector2(1000f, 90f), NeonCyan, FontStyle.Bold), "options.cadence");
            ChromaShadow(sensorTitle);
            Line(sensor, new Vector2(0f, 255f), 560f);
            MenuButton cadenceToggle = Button(sensor, "Cadence Toggle Button", null, new Vector2(-165f, 190f), new Vector2(310f, 72f));
            cadenceToggle.label.text = Localization.Get("options.cadence.off");
            MenuButton cadenceSearch = Button(sensor, "Cadence Search Button", "options.cadence.search", new Vector2(165f, 190f), new Vector2(310f, 72f));
            Text cadenceStatus = Label(sensor, "Cadence Status", "", 24, new Vector2(0f, 125f), new Vector2(950f, 40f), soft, FontStyle.Normal);

            Localized(Label(sensor, "Devices Label", "", 24, new Vector2(0f, 82f), new Vector2(800f, 36f), new Color(0.75f, 0.8f, 0.95f), FontStyle.Normal), "cadence.devices");
            var deviceButtons = new MenuButton[3];
            for (int i = 0; i < deviceButtons.Length; i++)
            {
                deviceButtons[i] = Button(sensor, $"Device Button {i + 1}", null, new Vector2(0f, 32f - i * 58f), new Vector2(720f, 50f));
                deviceButtons[i].label.fontSize = 28;
                deviceButtons[i].gameObject.SetActive(false);
            }

            Text zeroLabel = RpmRow(sensor, "Zero Thrust", -165f, out MenuButton zeroMinus, out MenuButton zeroPlus);
            Text fullLabel = RpmRow(sensor, "Full Thrust", -235f, out MenuButton fullMinus, out MenuButton fullPlus);

            MenuButton sensorBack = Button(sensor, "Back Button", "options.back", new Vector2(0f, -320f), new Vector2(480f, 72f));
            sensor.gameObject.SetActive(false);

            // ---------- Wiring (visible in the Inspector under each button's "On Click") ----------
            menu.mainPanel = main.gameObject;
            menu.trackPanel = trackPanel.gameObject;
            menu.trackPreview = preview;
            menu.trackPreviewMissing = previewMissing;
            menu.trackName = trackName;
            menu.trackDescription = trackDescription;
            menu.trackInfo = trackInfo;
            menu.bikeLabel = bikeLabel;
            menu.trackPrevButton = trackPrev;
            menu.trackNextButton = trackNext;
            menu.bikePrevButton = bikePrev;
            menu.bikeNextButton = bikeNext;
            menu.optionsPanel = opts.gameObject;
            menu.languageDropdown = languageDropdown;
            menu.languageList = languageList;
            menu.languageItems = languageItems;
            menu.sensorPanel = sensor.gameObject;
            menu.cadenceToggleButton = cadenceToggle;
            menu.cadenceSearchButton = cadenceSearch;
            menu.cadenceStatus = cadenceStatus;
            menu.cadenceDeviceButtons = deviceButtons;
            menu.zeroThrustLabel = zeroLabel;
            menu.fullThrustLabel = fullLabel;
            menu.lapsLabel = lapsLabel;
            menu.playerBodyButton = bodyToggle;
            menu.cameraShakeButton = shakeToggle;
            menu.musicLabel = musicLabel;
            menu.effectsLabel = effectsLabel;
            UnityEventTools.AddPersistentListener(start.onClick, new UnityAction(menu.ShowTrackSelect));
            UnityEventTools.AddPersistentListener(go.onClick, new UnityAction(menu.StartRace));
            UnityEventTools.AddPersistentListener(trackBack.onClick, new UnityAction(menu.ShowMain));
            UnityEventTools.AddIntPersistentListener(trackPrev.onClick, menu.ChangeTrack, -1);
            UnityEventTools.AddIntPersistentListener(trackNext.onClick, menu.ChangeTrack, 1);
            UnityEventTools.AddIntPersistentListener(bikePrev.onClick, menu.ChangeBike, -1);
            UnityEventTools.AddIntPersistentListener(bikeNext.onClick, menu.ChangeBike, 1);
            UnityEventTools.AddPersistentListener(options.onClick, new UnityAction(menu.ShowOptions));
            UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(menu.Quit));
            UnityEventTools.AddPersistentListener(languageDropdown.onClick, new UnityAction(menu.ToggleLanguageList));
            foreach (Language language in Localization.All)
                UnityEventTools.AddIntPersistentListener(languageItems[(int)language].onClick, menu.SetLanguage, (int)language);
            UnityEventTools.AddPersistentListener(cadenceToggle.onClick, new UnityAction(menu.ToggleCadenceSensor));
            UnityEventTools.AddPersistentListener(cadenceSearch.onClick, new UnityAction(menu.SearchNewCadenceSensor));
            UnityEventTools.AddPersistentListener(sensorOpen.onClick, new UnityAction(menu.ShowSensor));
            UnityEventTools.AddPersistentListener(sensorBack.onClick, new UnityAction(menu.ShowOptions));
            for (int i = 0; i < deviceButtons.Length; i++)
                UnityEventTools.AddIntPersistentListener(deviceButtons[i].onClick, menu.SelectCadenceDevice, i);
            UnityEventTools.AddIntPersistentListener(zeroMinus.onClick, menu.ChangeZeroThrust, -1);
            UnityEventTools.AddIntPersistentListener(zeroPlus.onClick, menu.ChangeZeroThrust, 1);
            UnityEventTools.AddIntPersistentListener(fullMinus.onClick, menu.ChangeFullThrust, -1);
            UnityEventTools.AddIntPersistentListener(fullPlus.onClick, menu.ChangeFullThrust, 1);
            UnityEventTools.AddIntPersistentListener(lapsMinus.onClick, menu.ChangeLaps, -1);
            UnityEventTools.AddIntPersistentListener(lapsPlus.onClick, menu.ChangeLaps, 1);
            UnityEventTools.AddPersistentListener(bodyToggle.onClick, new UnityAction(menu.TogglePlayerBody));
            UnityEventTools.AddPersistentListener(shakeToggle.onClick, new UnityAction(menu.ToggleCameraShake));
            UnityEventTools.AddIntPersistentListener(musicMinus.onClick, menu.ChangeMusicVolume, -1);
            UnityEventTools.AddIntPersistentListener(musicPlus.onClick, menu.ChangeMusicVolume, 1);
            UnityEventTools.AddIntPersistentListener(effectsMinus.onClick, menu.ChangeEffectsVolume, -1);
            UnityEventTools.AddIntPersistentListener(effectsPlus.onClick, menu.ChangeEffectsVolume, 1);
            UnityEventTools.AddPersistentListener(back.onClick, new UnityAction(menu.ShowMain));
            return menu;
        }

        /// <summary>
        /// Pop-up list with one button per language, hanging below <paramref name="top"/> (the dropdown's lower edge).
        /// It sits a few centimetres in front of the canvas, so the pointer rays hit the list
        /// and not the option buttons it covers. Starts hidden.
        /// </summary>
        static MenuButton[] BuildLanguageList(RectTransform parent, Vector2 top, out GameObject listObject)
        {
            const float itemHeight = 42f, padding = 6f, width = 480f;
            Language[] languages = Localization.All;
            float height = languages.Length * itemHeight + 2f * padding;

            RectTransform list = Centered(parent, "Language List", top - new Vector2(0f, height * 0.5f), new Vector2(width + 2f * padding, height));
            list.localPosition += new Vector3(0f, 0f, -20f); // towards the player (-z faces the camera)
            var plate = list.gameObject.AddComponent<Image>();
            plate.color = new Color(0.02f, 0.02f, 0.06f, 1f);
            plate.raycastTarget = false;
            var outline = list.gameObject.AddComponent<Outline>();
            outline.effectColor = NeonCyan;
            outline.effectDistance = new Vector2(3f, -3f);

            var items = new MenuButton[languages.Length];
            for (int i = 0; i < languages.Length; i++)
            {
                float y = height * 0.5f - padding - itemHeight * (i + 0.5f);
                MenuButton item = Button(list, languages[i] + " Item", null, new Vector2(0f, y), new Vector2(width, itemHeight - 2f));
                item.label.fontSize = 28;
                item.label.text = Localization.NativeName(languages[i]).ToUpperInvariant();
                item.frame.effectDistance = new Vector2(1.5f, -1.5f);
                items[i] = item;
            }
            listObject = list.gameObject;
            listObject.SetActive(false);
            return items;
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
