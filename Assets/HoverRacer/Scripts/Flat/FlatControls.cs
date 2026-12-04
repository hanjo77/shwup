using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode: the on-screen controls of a race and where the steering comes from.
    /// - Works in portrait and landscape; the layout changes when the phone turns (<see cref="FlatScreenCanvas"/>).
    /// - Touch: big ◄ ► buttons bottom left (portrait: in the two bottom corners). Tilt: turn the phone like a wheel. Head: tilt your head (selfie camera).
    /// - Bottom right: brake (and gas when auto throttle is off), extra, extra into energy. Top right: pause.
    /// - The pause menu holds the flat options: steering mode, calibrate, sensitivity, dead zone, invert, auto throttle, camera.
    /// <see cref="BikeInput"/> reads the values from <see cref="Active"/>, so the bike, the AI and the race code stay
    /// exactly the same as in VR.
    ///
    /// The UI is built in code (screen-space canvas) and the buttons are hit-tested by hand, without an EventSystem,
    /// so several fingers work at once (steer + brake) and race scenes need no changes.
    /// </summary>
    public class FlatControls : MonoBehaviour
    {
        public static FlatControls Active { get; private set; }

        public RaceManager race;

        // ---- Values read by BikeInput ----
        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        /// <summary>Raw steering signal before the dead zone (-1..1), for the HUD lean bar.</summary>
        public float SteerRaw { get; private set; }

        public bool ConsumeUseItem() => Consume(ref useItem);
        public bool ConsumeConvertItem() => Consume(ref convertItem);
        public bool ConsumeReset() => Consume(ref reset);
        public bool ConsumeMenu() => Consume(ref menu);
        public bool ConsumeConfirm() => Consume(ref confirm);

        bool useItem, convertItem, reset, menu, confirm;
        static bool Consume(ref bool flag) { bool r = flag; flag = false; return r; }

        // ---- UI ----
        class Pad
        {
            public RectTransform rect;
            public Image background;
            public Text label;
            public bool held, tapped;
            public bool Visible => rect.gameObject.activeInHierarchy;
            public void Show(bool on) { if (rect.gameObject.activeSelf != on) rect.gameObject.SetActive(on); }
        }

        static readonly Color PadColor = new Color(0.05f, 0.05f, 0.12f, 0.45f);
        static readonly Color PadHeld = new Color(0.1f, 0.9f, 1f, 0.55f);
        static readonly Color PanelColor = new Color(0.02f, 0.02f, 0.06f, 0.92f);
        static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);

        readonly List<Pad> pads = new List<Pad>();
        Font font;
        RectTransform root;
        Pad left, right, brake, gas, item, convert, pause;
        Pad again, toMenu;
        GameObject pausePanel;
        Pad resume, steeringMode, calibrate, angleMinus, anglePlus, deadMinus, deadPlus, invert, autoThrottle, cameraView, resetBike, mainMenu;
        Text angleLabel, deadLabel, statusText;
        bool paused;
        bool cameraChanged;

        void Awake()
        {
            Active = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUi();
            ApplySteeringMode();
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (paused) SetPaused(false); // never leave the game frozen when the scene changes
            FlatScreen.SetAutoRotate(true);
        }

        void Update()
        {
            ReadPointers();
            bool finished = race != null && race.Finished;
            FlatSteering mode = EffectiveSteering;

            // ---- Visibility ----
            bool driving = !paused && !finished;
            left.Show(driving && mode == FlatSteering.Touch);
            right.Show(driving && mode == FlatSteering.Touch);
            brake.Show(driving);
            gas.Show(driving && !AutoThrottleActive);
            item.Show(driving);
            convert.Show(driving);
            pause.Show(!paused && !finished);
            again.Show(finished && !paused);
            toMenu.Show(finished && !paused);
            if (pausePanel.activeSelf != paused) pausePanel.SetActive(paused);
            // Tilt steering: turning the phone like a wheel must not flip the screen between portrait and landscape,
            // so the orientation is held while driving. Paused or finished, the screen follows the phone again.
            FlatScreen.SetAutoRotate(!(driving && mode == FlatSteering.Tilt));

            // ---- Buttons ----
            if (pause.tapped || BackPressed()) SetPaused(!paused);
            if (item.tapped) useItem = true;
            if (convert.tapped) convertItem = true;
            if (again.tapped) confirm = true;
            if (toMenu.tapped) GoToMenu();
            if (paused) HandlePauseMenu();

            // ---- Steering ----
            float raw = 0f, steer = 0f;
            switch (mode)
            {
                case FlatSteering.Touch:
                    int dir = (right.held ? 1 : 0) - (left.held ? 1 : 0);
                    steer = FlatSteeringMath.TouchSteer(Steer, dir, FlatProfile.Active.touchSteerRate, Time.unscaledDeltaTime);
                    raw = steer;
                    break;
                case FlatSteering.Tilt:
                    float angle = CurrentTiltAngle();
                    raw = float.IsNaN(angle) ? 0f : Mathf.Clamp(Mathf.DeltaAngle(FlatSettings.TiltZero, angle) / FlatSettings.TiltFullAngle, -1f, 1f);
                    steer = FlatSteeringMath.Steer(angle, FlatSettings.TiltZero, FlatSettings.TiltFullAngle,
                                                   FlatSettings.DeadzonePercent / 100f, FlatProfile.Active.responseExponent, FlatSettings.TiltInvert);
                    if (FlatSettings.TiltInvert) raw = -raw;
                    break;
                case FlatSteering.Head:
                    FaceTiltTracker face = FaceTiltTracker.Instance;
                    if (face.IsTracking)
                    {
                        raw = Mathf.Clamp(Mathf.DeltaAngle(FlatSettings.HeadZero, face.RollDegrees) / FlatSettings.HeadFullAngle, -1f, 1f);
                        steer = FlatSteeringMath.Steer(face.RollDegrees, FlatSettings.HeadZero, FlatSettings.HeadFullAngle,
                                                       FlatSettings.DeadzonePercent / 100f, FlatProfile.Active.responseExponent, FlatSettings.HeadInvert);
                        if (FlatSettings.HeadInvert) raw = -raw;
                    }
                    break;
            }
            Steer = steer;
            SteerRaw = raw;

            // ---- Throttle / brake ----
            Brake = brake.held ? 1f : 0f;
            if (AutoThrottleActive) Throttle = brake.held || paused ? 0f : 1f;
            else Throttle = gas.held ? 1f : 0f;

            foreach (Pad p in pads) p.background.color = p.held ? PadHeld : PadColor;
            UpdateStatus(mode);
        }

        /// <summary>
        /// Automatic gas only when the player wants it AND no cadence sensor is switched on: with the sensor,
        /// pedalling is the gas (BikeInput takes the stronger of sensor and GAS button), so auto gas would make it pointless.
        /// </summary>
        static bool AutoThrottleActive => FlatSettings.AutoThrottle && !CadenceSensor.Enabled;

        /// <summary>Head steering falls back to the touch buttons when this device can't track faces.</summary>
        FlatSteering EffectiveSteering
        {
            get
            {
                FlatSteering mode = FlatSettings.Steering;
                if (mode == FlatSteering.Head && FaceTiltTracker.Instance.State == FaceTrackingState.Unsupported) return FlatSteering.Touch;
                return mode;
            }
        }

        static float CurrentTiltAngle() => FlatSteeringMath.TiltAngle(Input.acceleration, FlatScreen.CurrentOrientation);

        static bool BackPressed()
        {
            // Android back button arrives as Escape (legacy input is enabled: Active Input Handling = Both)
            return Application.isMobilePlatform && Input.GetKeyDown(KeyCode.Escape);
        }

        void SetPaused(bool on)
        {
            paused = on;
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            if (on) RefreshPauseMenu();
        }

        void GoToMenu()
        {
            if (paused) SetPaused(false);
            menu = true;
        }

        // ======================================================================== Pause menu

        void HandlePauseMenu()
        {
            bool changed = false;
            if (resume.tapped) { SetPaused(false); return; }
            if (steeringMode.tapped)
            {
                FlatSettings.Steering = (FlatSteering)(((int)FlatSettings.Steering + 1) % 3);
                ApplySteeringMode();
                changed = true;
            }
            if (calibrate.tapped) { Calibrate(); changed = true; }
            if (angleMinus.tapped) { FlatSettings.FullAngle -= FlatSettings.AngleStep; changed = true; }
            if (anglePlus.tapped) { FlatSettings.FullAngle += FlatSettings.AngleStep; changed = true; }
            if (deadMinus.tapped) { FlatSettings.DeadzonePercent -= FlatSettings.DeadzoneStep; changed = true; }
            if (deadPlus.tapped) { FlatSettings.DeadzonePercent += FlatSettings.DeadzoneStep; changed = true; }
            if (invert.tapped)
            {
                if (FlatSettings.Steering == FlatSteering.Head) FlatSettings.HeadInvert = !FlatSettings.HeadInvert;
                else FlatSettings.TiltInvert = !FlatSettings.TiltInvert;
                changed = true;
            }
            if (autoThrottle.tapped && !CadenceSensor.Enabled) { FlatSettings.AutoThrottle = !FlatSettings.AutoThrottle; changed = true; }
            if (cameraView.tapped)
            {
                FlatSettings.CameraView = FlatSettings.CameraView == FlatCameraView.Chase ? FlatCameraView.Cockpit : FlatCameraView.Chase;
                cameraChanged = true;
                changed = true;
            }
            if (resetBike.tapped) { reset = true; SetPaused(false); return; }
            if (mainMenu.tapped) { GoToMenu(); return; }
            if (changed) RefreshPauseMenu();
        }

        /// <summary>Starts the selfie camera only when head steering is chosen, and releases it otherwise.</summary>
        static void ApplySteeringMode()
        {
            if (FlatSettings.Steering == FlatSteering.Head) _ = FaceTiltTracker.Instance;
            else FaceTiltTracker.Shutdown();
        }

        /// <summary>The current phone / head angle becomes "straight ahead".</summary>
        static void Calibrate()
        {
            if (FlatSettings.Steering == FlatSteering.Tilt)
            {
                float angle = CurrentTiltAngle();
                if (!float.IsNaN(angle)) FlatSettings.TiltZero = angle;
            }
            else if (FlatSettings.Steering == FlatSteering.Head && FaceTiltTracker.Instance.IsTracking)
            {
                FlatSettings.HeadZero = FaceTiltTracker.Instance.RollDegrees;
            }
        }

        void RefreshPauseMenu()
        {
            FlatSteering mode = FlatSettings.Steering;
            bool analog = mode != FlatSteering.Touch;
            steeringMode.label.text = Localization.Format("flat.steering", Localization.Get(mode switch
            {
                FlatSteering.Tilt => "flat.steering.tilt",
                FlatSteering.Head => "flat.steering.head",
                _ => "flat.steering.touch"
            }));
            calibrate.Show(analog);
            angleMinus.Show(analog);
            anglePlus.Show(analog);
            angleLabel.gameObject.SetActive(analog);
            deadMinus.Show(analog);
            deadPlus.Show(analog);
            deadLabel.gameObject.SetActive(analog);
            invert.Show(analog);
            angleLabel.text = Localization.Format("flat.fullangle", FlatSettings.FullAngle);
            deadLabel.text = Localization.Format("flat.deadzone", FlatSettings.DeadzonePercent);
            bool inverted = mode == FlatSteering.Head ? FlatSettings.HeadInvert : FlatSettings.TiltInvert;
            invert.label.text = Localization.Get(inverted ? "flat.invert.on" : "flat.invert.off");
            autoThrottle.label.text = Localization.Get(CadenceSensor.Enabled ? "flat.autothrottle.sensor"
                                                       : FlatSettings.AutoThrottle ? "flat.autothrottle.on" : "flat.autothrottle.off");
            string view = Localization.Get(FlatSettings.CameraView == FlatCameraView.Chase ? "flat.camera.chase" : "flat.camera.cockpit");
            cameraView.label.text = Localization.Format("flat.camera", view) + (cameraChanged ? "\n<size=26>" + Localization.Get("flat.camera.next") + "</size>" : "");
        }

        void UpdateStatus(FlatSteering mode)
        {
            string text = "";
            if (FlatSettings.Steering == FlatSteering.Head)
            {
                FaceTiltTracker face = FaceTiltTracker.Instance;
                text = face.State switch
                {
                    FaceTrackingState.Unsupported => Localization.Get("flat.head.unsupported") + "  #" + face.FailCode,
                    FaceTrackingState.Starting => Localization.Get("flat.head.starting"),
                    FaceTrackingState.NoFace => Localization.Get("flat.head.noface"),
                    _ => paused ? Localization.Format("flat.live", Mathf.RoundToInt(face.RollDegrees - FlatSettings.HeadZero), Mathf.RoundToInt(Steer * 100f)) : ""
                };
            }
            else if (paused && mode == FlatSteering.Tilt)
            {
                float angle = CurrentTiltAngle();
                int shown = float.IsNaN(angle) ? 0 : Mathf.RoundToInt(Mathf.DeltaAngle(FlatSettings.TiltZero, angle));
                text = Localization.Format("flat.live", shown, Mathf.RoundToInt(Steer * 100f));
            }
            if (statusText.text != text) statusText.text = text;
        }

        // ======================================================================== Pointers

        readonly List<(Vector2 position, bool began)> pointers = new List<(Vector2, bool)>(10);

        void ReadPointers()
        {
            pointers.Clear();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                pointers.Add((t.position, t.phase == TouchPhase.Began));
            }
            // Mouse for trying flat mode in the editor (on phones touches also arrive as a simulated mouse - skip that)
            if (Input.touchCount == 0 && !Application.isMobilePlatform && Input.GetMouseButton(0))
                pointers.Add((Input.mousePosition, Input.GetMouseButtonDown(0)));

            foreach (Pad pad in pads)
            {
                pad.held = pad.tapped = false;
                if (!pad.Visible) continue;
                foreach (var p in pointers)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(pad.rect, p.position, null)) continue;
                    pad.held = true;
                    if (p.began) pad.tapped = true;
                }
            }
        }

        // ======================================================================== Building

        void BuildUi()
        {
            // Overlay canvas that follows the phone's orientation; everything sits inside its safe area
            FlatScreenCanvas screen = FlatScreenCanvas.Create("Flat Controls", 20, transform);
            root = (RectTransform)screen.transform;
            RectTransform safe = screen.SafeArea;

            left = MakePad(safe, "Steer Left", "◄", 90);
            right = MakePad(safe, "Steer Right", "►", 90);
            brake = MakePad(safe, "Brake", Localization.Get("flat.brake"), 38);
            gas = MakePad(safe, "Gas", Localization.Get("flat.gas"), 38);
            item = MakePad(safe, "Use Extra", Localization.Get("flat.item"), 32);
            convert = MakePad(safe, "Extra To Energy", Localization.Get("flat.convert"), 28);
            pause = MakePad(safe, "Pause", "II", 54);
            again = MakePad(safe, "Race Again", Localization.Get("flat.again"), 40);
            toMenu = MakePad(safe, "Main Menu", Localization.Get("flat.menu"), 40);

            statusText = MakeText(safe, "Status", 34, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1200f, 60f));
            statusText.color = Cyan;

            BuildPauseMenu(safe);
            screen.Subscribe(Layout);
        }

        /// <summary>
        /// Places the race buttons for the current screen shape (called again whenever the phone turns).
        /// Landscape: steering bottom left, brake/gas/extras bottom right.
        /// Portrait (1080 units wide): ◄ and ► in the two bottom corners under the thumbs, brake between them,
        /// gas above the brake, the two extra buttons above the steering buttons.
        /// </summary>
        void Layout(bool portrait)
        {
            Vector2 bl = new Vector2(0f, 0f), br = new Vector2(1f, 0f), tr = new Vector2(1f, 1f), bc = new Vector2(0.5f, 0f), tc = new Vector2(0.5f, 1f);
            if (portrait)
            {
                Place(left, bl, new Vector2(30f, 40f), new Vector2(300f, 260f));
                Place(right, br, new Vector2(-30f, 40f), new Vector2(300f, 260f));
                Place(brake, bc, new Vector2(0f, 40f), new Vector2(300f, 260f));
                Place(gas, bc, new Vector2(0f, 330f), new Vector2(300f, 200f));
                Place(convert, bl, new Vector2(30f, 330f), new Vector2(300f, 140f));
                Place(item, br, new Vector2(-30f, 330f), new Vector2(300f, 140f));
                Place(pause, tr, new Vector2(-30f, -30f), new Vector2(130f, 130f));
                Place(again, bc, new Vector2(-230f, 60f), new Vector2(420f, 130f));
                Place(toMenu, bc, new Vector2(230f, 60f), new Vector2(420f, 130f));
                // Below the HUD in the top left corner
                Place(statusText.rectTransform, tc, new Vector2(0f, -470f), new Vector2(1000f, 60f));
            }
            else
            {
                Place(left, bl, new Vector2(40f, 40f), new Vector2(260f, 260f));
                Place(right, bl, new Vector2(330f, 40f), new Vector2(260f, 260f));
                Place(brake, br, new Vector2(-40f, 40f), new Vector2(240f, 240f));
                Place(gas, br, new Vector2(-310f, 40f), new Vector2(240f, 240f));
                Place(item, br, new Vector2(-40f, 310f), new Vector2(240f, 140f));
                Place(convert, br, new Vector2(-310f, 310f), new Vector2(240f, 140f));
                Place(pause, tr, new Vector2(-30f, -30f), new Vector2(130f, 130f));
                Place(again, bc, new Vector2(-230f, 60f), new Vector2(420f, 130f));
                Place(toMenu, bc, new Vector2(230f, 60f), new Vector2(420f, 130f));
                Place(statusText.rectTransform, tc, new Vector2(0f, -40f), new Vector2(1200f, 60f));
            }
        }

        static void Place(Pad pad, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Place(pad.rect, anchor, position, size);
            pad.rect.pivot = new Vector2(anchor.x == 0.5f ? 0.5f : anchor.x, anchor.y);
            pad.label.rectTransform.sizeDelta = size;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        void BuildPauseMenu(RectTransform parent)
        {
            pausePanel = new GameObject("Pause Menu", typeof(RectTransform));
            var panel = (RectTransform)pausePanel.transform;
            panel.SetParent(parent, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(900f, 980f);
            var plate = pausePanel.AddComponent<Image>();
            plate.color = PanelColor;
            plate.raycastTarget = false;

            Vector2 top = new Vector2(0.5f, 1f);
            const float rowH = 84f, gap = 10f, w = 760f;
            float y = -30f;
            Pad Row(string name, int size = 34)
            {
                Pad p = MakePad(panel, name, "", top, new Vector2(0f, y), new Vector2(w, rowH), size);
                y -= rowH + gap;
                return p;
            }
            (Pad minus, Text label, Pad plus) Stepper(string name)
            {
                Pad minus = MakePad(panel, name + " -", "–", top, new Vector2(-w * 0.5f + 60f, y), new Vector2(120f, rowH), 48);
                Pad plus = MakePad(panel, name + " +", "+", top, new Vector2(w * 0.5f - 60f, y), new Vector2(120f, rowH), 48);
                Text label = MakeText(panel, name, 34, top, new Vector2(0f, y), new Vector2(w - 260f, rowH));
                y -= rowH + gap;
                return (minus, label, plus);
            }

            resume = Row("Resume", 40);
            resume.label.text = Localization.Get("flat.resume");
            steeringMode = Row("Steering Mode");
            calibrate = Row("Calibrate");
            calibrate.label.text = Localization.Get("flat.calibrate");
            (angleMinus, angleLabel, anglePlus) = Stepper("Full Lock");
            (deadMinus, deadLabel, deadPlus) = Stepper("Dead Zone");
            invert = Row("Invert");
            autoThrottle = Row("Auto Throttle");
            cameraView = Row("Camera");
            resetBike = Row("Reset Bike");
            resetBike.label.text = Localization.Get("flat.reset");
            mainMenu = Row("Main Menu");
            mainMenu.label.text = Localization.Get("flat.menu");

            pausePanel.SetActive(false);
        }

        /// <summary>A race button whose place is set later by <see cref="Layout"/>.</summary>
        Pad MakePad(RectTransform parent, string name, string text, int fontSize) =>
            MakePad(parent, name, text, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 200f), fontSize);

        Pad MakePad(RectTransform parent, string name, string text, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(anchor.x == 0.5f ? 0.5f : anchor.x, anchor.y);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = PadColor;
            image.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.6f);
            outline.effectDistance = new Vector2(3f, -3f);

            Text label = MakeText(rt, "Label", fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            label.text = text;
            var pad = new Pad { rect = rt, background = image, label = label };
            pads.Add(pad);
            return pad;
        }

        Text MakeText(RectTransform parent, string name, int size, Vector2 anchor, Vector2 position, Vector2 rectSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, anchor.y == 0.5f ? 0.5f : anchor.y);
            rt.anchoredPosition = position;
            rt.sizeDelta = rectSize;
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>
        /// Puts a world-space canvas (cockpit HUD, result screen) onto the screen: a root overlay canvas that holds it,
        /// inside the safe area. Portrait may use its own place and size (by default the landscape ones);
        /// it switches whenever the phone turns.
        /// </summary>
        public static void MoveCanvasToScreen(Canvas worldCanvas, Vector2 anchor, Vector2 position, float scale, int sortingOrder,
                                              Vector2? portraitPosition = null, float portraitScale = 0f)
        {
            FlatScreenCanvas screen = FlatScreenCanvas.Create(worldCanvas.name + " (Screen)", sortingOrder);
            // Keep it in the race scene (it is a root object now), so it goes away with the scene
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(screen.gameObject, worldCanvas.gameObject.scene);

            var rt = (RectTransform)worldCanvas.transform;
            rt.SetParent(screen.SafeArea, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.localRotation = Quaternion.identity;
            Vector2 pPos = portraitPosition ?? position;
            float pScale = portraitScale > 0f ? portraitScale : scale;
            screen.Subscribe(portrait =>
            {
                if (rt == null) return;
                rt.anchoredPosition = portrait ? pPos : position;
                rt.localScale = Vector3.one * (portrait ? pScale : scale);
            });
        }
    }
}
