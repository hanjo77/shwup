using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode: the on-screen controls of a race and where the steering comes from.
    /// - Works in portrait and landscape; the layout changes when the phone turns (<see cref="FlatScreenCanvas"/>).
    /// - Touch: an analog virtual stick on one side. It appears where the thumb lands in its screen half
    ///   and steers by how far the thumb moves sideways. Tilt: turn the phone like a wheel. Head: tilt your head (selfie camera).
    /// - On the other side: gas outermost, brake further in (the brake moves out when auto gas hides the gas button),
    ///   above them the hexagon of the held extra (tap = use it) and the battery button (convert it to energy).
    ///   <see cref="FlatSettings.StickRight"/> mirrors everything for the other hand.
    /// - Top centre: pause. The pause menu has resume, options (the shared <see cref="OptionsMenu"/>, the same as in the
    ///   main menu), reset bike and main menu.
    /// <see cref="BikeInput"/> reads the values from <see cref="Active"/>, so the bike, the AI and the race code stay
    /// exactly the same as in VR.
    ///
    /// The UI is built in code (screen-space canvas) and the buttons are hit-tested by hand, without an EventSystem,
    /// so several fingers work at once (stick + gas + brake) and race scenes need no changes.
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

        /// <summary>Above the extra buttons: <see cref="BikeHUD"/> puts the timers of running effects here.</summary>
        public RectTransform EffectAnchor { get; private set; }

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
            public Image icon; // optional picture instead of the label (extra buttons)
            public Image[] frame; // four thin edges (not an Outline effect: that would tint the whole pad cyan)
            public bool held, tapped;
            public bool Visible => rect.gameObject.activeInHierarchy;
            public void Show(bool on) { if (rect.gameObject.activeSelf != on) rect.gameObject.SetActive(on); }
        }

        /// <summary>Size of the hexagon extra button (the sprite leaves room for its glow).</summary>
        const float HexSize = 190f;

        // Same look as the main menu buttons (MenuButton): dark background, thin cyan frame, cyan label.
        // A little see-through, because the race goes on behind them.
        static readonly Color PadColor = new Color(0.03f, 0.04f, 0.09f, 0.75f);
        const float FrameWidth = 3f;
        // Pressed: a faint cyan glow (like a hovered menu button, only weaker)
        static readonly Color PadHeld = new Color(0.04f, 0.22f, 0.27f, 0.8f);
        static readonly Color PanelColor = new Color(0.02f, 0.02f, 0.06f, 0.92f);
        static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);
        static readonly Color StickIdle = new Color(0.1f, 0.95f, 1f, 0.25f);
        static readonly Color StickActive = new Color(0.1f, 0.95f, 1f, 0.6f);

        const int NoFinger = int.MinValue;
        const int MouseFinger = -1;

        readonly List<Pad> pads = new List<Pad>();
        Font font;
        RectTransform safe;
        Pad brake, gas, item, convert, pause;
        Pad again, toMenu, next;
        GameObject pausePanel;
        Pad resume, options, resetBike, mainMenu;
        Text statusText;
        bool paused;
        bool portrait;

        // Virtual stick
        RectTransform stickBase, stickKnob;
        Image stickBaseImage, stickKnobImage;
        int stickFinger = NoFinger;
        Vector2 stickCenter; // in safe-area coordinates (origin = its centre)

        // Shared options page on its own overlay
        OptionsMenu optionsMenu;
        GameObject optionsScreen;
        bool OptionsOpen => optionsScreen != null && optionsScreen.activeSelf;
        int ignoreTapsFrame = -1;

        void Awake()
        {
            Active = this;
            font = GameFont.Default;
            BuildUi();
            Relabel();
            Localization.Changed += Relabel; // the language can now be switched in the pause menu's options
            ApplySteeringMode();
        }

        void OnDestroy()
        {
            Localization.Changed -= Relabel;
            if (Active == this) Active = null;
            if (paused) SetPaused(false); // never leave the game frozen when the scene changes
            FlatScreen.SetAutoRotate(true);
        }

        void Update()
        {
            bool finished = race != null && race.Finished;
            FlatSteering mode = EffectiveSteering;
            bool driving = !paused && !finished;
            bool stickOn = driving && mode == FlatSteering.Touch;
            bool gasOn = driving && !AutoThrottleActive;

            // ---- Visibility ----
            brake.Show(driving);
            gas.Show(gasOn);
            item.Show(driving && !TestDriveMode.Active); // test drive: only steering and pause
            convert.Show(driving && !TestDriveMode.Active);
            pause.Show(!paused && !finished && !TestDriveMode.Active); // test drive: the options panel ends it, no pause needed
            again.Show(finished && !paused);
            toMenu.Show(finished && !paused);
            bool threeResultButtons = finished && race.HasNextRace;
            next.Show(threeResultButtons && !paused);
            if (threeResultButtons != resultLaidOutForThree || RaceResultScreen.OrbitView != resultLaidOutForOrbit) Layout(portrait);
            bool panel = paused && !OptionsOpen;
            if (pausePanel.activeSelf != panel) pausePanel.SetActive(panel);
            stickBase.gameObject.SetActive(stickOn);
            LayoutPedals(gasOn);
            // Tilt steering: turning the phone like a wheel must not flip the screen between portrait and landscape,
            // so the orientation is held while driving. Paused or finished, the screen follows the phone again.
            FlatScreen.SetAutoRotate(!(driving && mode == FlatSteering.Tilt));

            ReadPointers(stickOn);

            // ---- Buttons ----
            if (BackPressed())
            {
                if (OptionsOpen) optionsMenu.Back();
                else if (!finished) SetPaused(!paused);
            }
            if (pause.tapped) SetPaused(true);
            if (item.tapped) useItem = true;
            if (convert.tapped) convertItem = true;
            if (again.tapped) confirm = true;
            if (toMenu.tapped) GoToMenu();
            if (next.tapped && race != null) race.StartNextRace();
            if (paused && !OptionsOpen) HandlePauseMenu();

            // ---- Steering ----
            float raw = 0f, steer = 0f;
            if (mode == FlatSteering.Touch)
            {
                steer = StickSteer(out raw);
            }
            else
            {
                steer = AnalogSteer(mode, out raw);
            }
            Steer = steer;
            SteerRaw = raw;

            // ---- Throttle / brake ----
            Brake = brake.held ? 1f : 0f;
            if (AutoThrottleActive) Throttle = brake.held || paused ? 0f : 1f;
            else Throttle = gas.held ? 1f : 0f;

            foreach (Pad p in pads)
            {
                p.background.color = p.held ? PadHeld : PadColor;
                if (p.frame != null)
                    foreach (Image edge in p.frame) edge.color = Cyan;
                // Usual neon style: cyan frame, dark background, cyan content; pressed = a bit brighter
                Color ink = p.held ? Color.Lerp(Cyan, Color.white, 0.5f) : Cyan;
                p.label.color = ink;
                if (p.icon != null && p != item && p != convert) p.icon.color = ink; // extras keep their own colours
            }
            UpdateItemPads();
            UpdateStatus();
        }

        /// <summary>
        /// Automatic gas only when the player wants it AND no cadence sensor is switched on: with the sensor,
        /// pedalling is the gas (BikeInput takes the stronger of sensor and GAS button), so auto gas would make it pointless.
        /// </summary>
        static bool AutoThrottleActive => FlatSettings.AutoThrottle && !CadenceSensor.Enabled;

        /// <summary>
        /// Head steering falls back to the stick when this device can't track faces; tilt steering in a browser
        /// when the player refused the motion sensor or the browser has none.
        /// </summary>
        static FlatSteering EffectiveSteering
        {
            get
            {
                FlatSteering mode = FlatSettings.Steering;
                if (mode == FlatSteering.Head && FaceTiltTracker.Instance.State == FaceTrackingState.Unsupported) return FlatSteering.Touch;
                if (mode == FlatSteering.Tilt && FlatWebInput.TiltBlocked) return FlatSteering.Touch;
                return mode;
            }
        }

        /// <summary>
        /// Which way is down, in the phone's own axes (Unity's accelerometer convention, about 1 g long).
        /// Apps: the gravity sensor, which the phone computes from accelerometer + gyroscope. Unlike the raw
        /// accelerometer it ignores shaking hands and bumps, so the steering stays calm but still reacts at once.
        /// Phones without a gyroscope have no gravity sensor and fall back to the raw accelerometer.
        /// Web build: the browser's orientation, which is the same fused value (<see cref="FlatWebInput"/>).
        /// </summary>
        static Vector3 Gravity()
        {
            if (FlatWebInput.IsWebBuild) return FlatWebInput.TryGetGravity(out Vector3 g) ? g : Vector3.zero; // zero = no angle (NaN)
#if ENABLE_INPUT_SYSTEM
            var sensor = UnityEngine.InputSystem.GravitySensor.current;
            if (sensor != null)
            {
                if (!sensor.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(sensor); // sensors start switched off
                Vector3 gravity = sensor.gravity.ReadValue();
                if (gravity.sqrMagnitude > 0.01f) return gravity; // the first frames after switching on read zero
            }
#endif
            return Input.acceleration;
        }

        /// <summary>Switches the gravity sensor off again when tilt steering isn't used (saves battery).</summary>
        static void StopGravitySensor()
        {
#if ENABLE_INPUT_SYSTEM
            var sensor = UnityEngine.InputSystem.GravitySensor.current;
            if (sensor != null && sensor.enabled) UnityEngine.InputSystem.InputSystem.DisableDevice(sensor);
#endif
        }

        static float CurrentTiltAngle() => FlatSteeringMath.TiltAngle(Gravity(), FlatScreen.CurrentOrientation);

        /// <summary>Browser only: why tilt steering has no readings yet (tap to allow, refused, no sensor), else empty.</summary>
        static string WebTiltMessage()
        {
            if (!FlatWebInput.IsWebBuild) return "";
            return FlatWebInput.TiltState switch
            {
                WebTiltState.NeedsTap => Localization.Get("flat.tilt.tap"),
                WebTiltState.Denied or WebTiltState.Unavailable => Localization.Get("flat.tilt.unavailable"),
                _ => ""
            };
        }

        /// <summary>Tilt or head steering (-1..1); <paramref name="raw"/> is the signal before dead zone and curve.</summary>
        static float AnalogSteer(FlatSteering mode, out float raw)
        {
            raw = 0f;
            if (mode == FlatSteering.Tilt)
            {
                float angle = CurrentTiltAngle();
                raw = float.IsNaN(angle) ? 0f : Mathf.Clamp(Mathf.DeltaAngle(FlatSettings.TiltZero, angle) / FlatSettings.TiltFullAngle, -1f, 1f);
                if (FlatSettings.TiltInvert) raw = -raw;
                return FlatSteeringMath.Steer(angle, FlatSettings.TiltZero, FlatSettings.TiltFullAngle,
                                              FlatSettings.DeadzonePercent / 100f, FlatProfile.Active.responseExponent, FlatSettings.TiltInvert);
            }
            if (mode == FlatSteering.Head)
            {
                FaceTiltTracker face = FaceTiltTracker.Instance;
                if (!face.IsTracking) return 0f;
                raw = Mathf.Clamp(Mathf.DeltaAngle(FlatSettings.HeadZero, face.RollDegrees) / FlatSettings.HeadFullAngle, -1f, 1f);
                if (FlatSettings.HeadInvert) raw = -raw;
                return FlatSteeringMath.Steer(face.RollDegrees, FlatSettings.HeadZero, FlatSettings.HeadFullAngle,
                                              FlatSettings.DeadzonePercent / 100f, FlatProfile.Active.responseExponent, FlatSettings.HeadInvert);
            }
            return 0f;
        }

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
            if (!on && OptionsOpen) optionsScreen.SetActive(false);
            stickFinger = NoFinger;
        }

        void GoToMenu()
        {
            if (paused) SetPaused(false);
            menu = true;
        }

        void ShowOptions(bool on)
        {
            optionsScreen.SetActive(on);
            ignoreTapsFrame = Time.frameCount; // the tap that switched pages must not also press what is under it now
        }

        // ======================================================================== Pause menu

        void HandlePauseMenu()
        {
            if (resume.tapped) SetPaused(false);
            else if (options.tapped) ShowOptions(true);
            else if (resetBike.tapped) { reset = true; SetPaused(false); }
            else if (mainMenu.tapped) GoToMenu();
        }

        // ======================================================================== Shared with the options page

        /// <summary>Starts the selfie camera only when head steering is chosen, and releases it otherwise.</summary>
        public static void ApplySteeringMode()
        {
            if (FlatSettings.Steering == FlatSteering.Head) _ = FaceTiltTracker.Instance;
            else FaceTiltTracker.Shutdown();
            // Browser: start listening now, so on iPhone the tap that chose tilt can already allow the sensor
            if (FlatSettings.Steering == FlatSteering.Tilt) FlatWebInput.StartTilt();
            else StopGravitySensor();
        }

        /// <summary>The current phone / head angle becomes "straight ahead".</summary>
        public static void Calibrate()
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

        /// <summary>
        /// Live line for the options: head tracking state, or "tilt X° → steering Y %" so the player can check
        /// calibration, full lock and dead zone right there (also in the main menu, before the race).
        /// </summary>
        public static string SteeringReadout()
        {
            FlatSteering mode = FlatSettings.Steering;
            if (mode == FlatSteering.Head)
            {
                FaceTiltTracker face = FaceTiltTracker.Instance;
                switch (face.State)
                {
                    case FaceTrackingState.Unsupported: return Localization.Get("flat.head.unsupported") + "  #" + face.FailCode;
                    case FaceTrackingState.Starting: return Localization.Get("flat.head.starting");
                    case FaceTrackingState.NoFace: return Localization.Get("flat.head.noface");
                }
                float steerHead = AnalogSteer(mode, out _);
                return Localization.Format("flat.live", Mathf.RoundToInt(Mathf.DeltaAngle(FlatSettings.HeadZero, face.RollDegrees)), Mathf.RoundToInt(steerHead * 100f));
            }
            if (mode == FlatSteering.Tilt)
            {
                string web = WebTiltMessage();
                if (web.Length > 0) return web;
                float angle = CurrentTiltAngle();
                int shown = float.IsNaN(angle) ? 0 : Mathf.RoundToInt(Mathf.DeltaAngle(FlatSettings.TiltZero, angle));
                return Localization.Format("flat.live", shown, Mathf.RoundToInt(AnalogSteer(mode, out _) * 100f));
            }
            return "";
        }

        /// <summary>While driving: tells the player when head steering can't see them.</summary>
        void UpdateStatus()
        {
            string text = "";
            if (!paused && !(race != null && race.Finished) && FlatSettings.Steering == FlatSteering.Head) // not over the result panel
            {
                FaceTiltTracker face = FaceTiltTracker.Instance;
                text = face.State switch
                {
                    FaceTrackingState.Unsupported => Localization.Get("flat.head.unsupported") + "  #" + face.FailCode,
                    FaceTrackingState.Starting => Localization.Get("flat.head.starting"),
                    FaceTrackingState.NoFace => Localization.Get("flat.head.noface"),
                    _ => ""
                };
            }
            else if (!paused && !(race != null && race.Finished) && FlatSettings.Steering == FlatSteering.Tilt)
            {
                text = WebTiltMessage();
            }
            if (statusText.text != text) statusText.text = text;
        }

        // ======================================================================== Pointers + stick

        readonly List<(Vector2 position, bool began, int finger)> pointers = new List<(Vector2, bool, int)>(10);

        void ReadPointers(bool stickOn)
        {
            pointers.Clear();
            bool ignoreTaps = Time.frameCount == ignoreTapsFrame;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                pointers.Add((t.position, t.phase == TouchPhase.Began && !ignoreTaps, t.fingerId));
            }
            // Mouse for trying flat mode in the editor (on phones touches also arrive as a simulated mouse - skip that)
            if (Input.touchCount == 0 && !FlatMode.IsTouchDevice && Input.GetMouseButton(0))
                pointers.Add((Input.mousePosition, Input.GetMouseButtonDown(0) && !ignoreTaps, MouseFinger));

            UpdateStickFinger(stickOn);

            foreach (Pad pad in pads)
            {
                pad.held = pad.tapped = false;
                if (!pad.Visible) continue;
                foreach (var p in pointers)
                {
                    if (p.finger == stickFinger) continue; // the stick thumb sliding over a button doesn't press it
                    if (!RectTransformUtility.RectangleContainsScreenPoint(pad.rect, p.position, null)) continue;
                    pad.held = true;
                    if (p.began) pad.tapped = true;
                }
            }
        }

        /// <summary>
        /// Floating stick: a new touch in the stick's screen half (lower part) grabs it, and the stick centre jumps
        /// under that thumb. It follows the same finger until it is lifted, wherever it slides.
        /// </summary>
        void UpdateStickFinger(bool stickOn)
        {
            if (!stickOn) { stickFinger = NoFinger; return; }

            if (stickFinger != NoFinger)
            {
                bool stillDown = false;
                foreach (var p in pointers) if (p.finger == stickFinger) stillDown = true;
                if (!stillDown) stickFinger = NoFinger;
            }
            if (stickFinger != NoFinger) return;

            foreach (var p in pointers)
            {
                if (!p.began || !ToSafe(p.position, out Vector2 local) || !InStickZone(local) || OnPad(p.position)) continue;
                stickFinger = p.finger;
                stickCenter = ClampToSafe(local, FlatProfile.Active.stickRadius);
                break;
            }
        }

        bool OnPad(Vector2 screen)
        {
            foreach (Pad pad in pads)
                if (pad.Visible && RectTransformUtility.RectangleContainsScreenPoint(pad.rect, screen, null)) return true;
            return false;
        }

        bool ToSafe(Vector2 screen, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out local);

        /// <summary>The stick's half of the screen, from the bottom up to <see cref="FlatProfile.stickZoneHeight"/>.</summary>
        bool InStickZone(Vector2 local)
        {
            Rect r = safe.rect;
            bool side = FlatSettings.StickRight ? local.x > r.center.x : local.x < r.center.x;
            return side && local.y < r.yMin + r.height * FlatProfile.Active.stickZoneHeight;
        }

        Vector2 ClampToSafe(Vector2 local, float margin)
        {
            Rect r = safe.rect;
            return new Vector2(Mathf.Clamp(local.x, r.xMin + margin, r.xMax - margin), Mathf.Clamp(local.y, r.yMin + margin, r.yMax - margin));
        }

        /// <summary>Where the stick waits when no thumb is on it: in the lower corner of its side.</summary>
        Vector2 StickRest()
        {
            Rect r = safe.rect;
            float radius = FlatProfile.Active.stickRadius;
            float x = (portrait ? 40f : 70f) + radius;
            float y = (portrait ? 60f : 70f) + radius;
            return new Vector2(FlatSettings.StickRight ? r.xMax - x : r.xMin + x, r.yMin + y);
        }

        /// <summary>Stick steering from the thumb's sideways offset; also moves the stick graphics.</summary>
        float StickSteer(out float raw)
        {
            float radius = FlatProfile.Active.stickRadius;
            Vector2 center = StickRest(), thumb = center;
            if (stickFinger != NoFinger)
            {
                center = stickCenter;
                foreach (var p in pointers)
                    if (p.finger == stickFinger && ToSafe(p.position, out Vector2 local)) thumb = local;
            }
            Vector2 offset = Vector2.ClampMagnitude(thumb - center, radius);

            float size = radius * 2f;
            stickBase.sizeDelta = new Vector2(size, size);
            stickBase.anchoredPosition = center;
            stickKnob.sizeDelta = new Vector2(size * 0.45f, size * 0.45f);
            stickKnob.anchoredPosition = offset;
            Color c = stickFinger != NoFinger ? StickActive : StickIdle;
            stickBaseImage.color = c;
            stickKnobImage.color = c;

            raw = Mathf.Clamp(offset.x / radius, -1f, 1f);
            return FlatSteeringMath.StickSteer(offset.x, radius, FlatSettings.DeadzonePercent / 100f, FlatProfile.Active.stickExponent);
        }

        // ======================================================================== Building

        void BuildUi()
        {
            // Overlay canvas that follows the phone's orientation; everything sits inside its safe area
            FlatScreenCanvas screen = FlatScreenCanvas.Create("Flat Controls", 20, transform);
            safe = screen.SafeArea;

            // Stick: ring + knob, centred on the safe area so positions are simple local coordinates
            stickBase = new GameObject("Stick", typeof(RectTransform)).GetComponent<RectTransform>();
            stickBase.SetParent(safe, false);
            stickBase.anchorMin = stickBase.anchorMax = stickBase.pivot = new Vector2(0.5f, 0.5f);
            stickBaseImage = stickBase.gameObject.AddComponent<Image>();
            stickBaseImage.sprite = CircleSprite(true);
            stickBaseImage.raycastTarget = false;
            stickKnob = new GameObject("Knob", typeof(RectTransform)).GetComponent<RectTransform>();
            stickKnob.SetParent(stickBase, false);
            stickKnob.anchorMin = stickKnob.anchorMax = stickKnob.pivot = new Vector2(0.5f, 0.5f);
            stickKnobImage = stickKnob.gameObject.AddComponent<Image>();
            stickKnobImage.sprite = CircleSprite(false);
            stickKnobImage.raycastTarget = false;

            brake = MakePad(safe, "Brake", "", 38);
            gas = MakePad(safe, "Gas", "", 38);
            item = MakePad(safe, "Use Extra", "", 32);
            convert = MakePad(safe, "Extra To Energy", "", 40);
            // The extra button is the hexagon slot itself (like the HUD on desktop and Quest)
            item.background.sprite = ItemIcons.Slot;
            item.background.preserveAspect = true;
            if (item.frame != null) foreach (Image edge in item.frame) Destroy(edge.gameObject);
            item.frame = null;
            item.icon = AddIcon(item, Vector2.zero, HexSize * 0.72f);
            lockRing = ItemIcons.MakeLockRing(item.rect, HexSize * 0.9f);
            gas.icon = AddIcon(gas, Vector2.zero, 130f);
            gas.icon.sprite = ItemIcons.Gas;
            brake.icon = AddIcon(brake, Vector2.zero, 130f);
            brake.icon.sprite = ItemIcons.Brake;
            foreach (Pad p in new[] { gas, brake }) p.icon.enabled = p.icon.sprite != null;

            // Timers of running effects sit just above the battery button
            EffectAnchor = new GameObject("Effect Timers", typeof(RectTransform)).GetComponent<RectTransform>();
            EffectAnchor.SetParent(convert.rect, false);
            EffectAnchor.anchorMin = EffectAnchor.anchorMax = new Vector2(0.5f, 1f);
            EffectAnchor.sizeDelta = Vector2.zero;
            EffectAnchor.anchoredPosition = new Vector2(0f, 60f);
            convert.icon = AddIcon(convert, new Vector2(-45f, 0f), 96f);
            convert.icon.sprite = ItemIcons.Energy;
            pause = MakePad(safe, "Pause", "II", 54);
            again = MakePad(safe, "Race Again", "", 40);
            toMenu = MakePad(safe, "Main Menu", "", 40);
            next = MakePad(safe, "Next Track", "", 40);

            statusText = MakeText(safe, "Status", 34, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1200f, 60f));
            statusText.color = Cyan;

            BuildPauseMenu(safe);
            optionsMenu = OptionsMenu.CreateOnScreen(transform, 21, () => ShowOptions(false), out optionsScreen);
            screen.Subscribe(Layout);
        }

        /// <summary>
        /// Places the race buttons for the current screen shape (called again whenever the phone turns).
        /// Everything is described for "stick left" and mirrored when the player wants the stick on the right.
        /// </summary>
        void Layout(bool isPortrait)
        {
            portrait = isPortrait;
            Vector2 tr = new Vector2(1f, 1f), bc = new Vector2(0.5f, 0f), tc = new Vector2(0.5f, 1f);
            Place(pause, tc, new Vector2(0f, -30f), new Vector2(130f, 130f));
            // Result buttons in the empty bottom row of the result panel (see RaceResultScreen.FlatPosition / FlatScale)
            Vector2 mc = new Vector2(0.5f, 0.5f);
            float resultY = RaceResultScreen.FlatButtonY(portrait);
            resultLaidOutForOrbit = RaceResultScreen.OrbitView; // honour lap camera: the panel is smaller and higher
            // With an open next race: three narrower buttons (race again | track selection | next track)
            resultLaidOutForThree = race != null && race.Finished && race.HasNextRace;
            if (resultLaidOutForThree)
            {
                Vector2 size = new Vector2(255f, 110f);
                Place(again, mc, new Vector2(-270f, resultY), size);
                Place(toMenu, mc, new Vector2(0f, resultY), size);
                Place(next, mc, new Vector2(270f, resultY), size);
            }
            else
            {
                Place(again, mc, new Vector2(-205f, resultY), new Vector2(380f, 110f));
                Place(toMenu, mc, new Vector2(205f, resultY), new Vector2(380f, 110f));
            }
            int resultFont = resultLaidOutForThree ? 30 : 40;
            again.label.fontSize = toMenu.label.fontSize = next.label.fontSize = resultFont;
            // Below the pause button and the HUD's lap and time rows
            Place(statusText.rectTransform, tc, new Vector2(0f, portrait ? -260f : -200f), new Vector2(portrait ? 1000f : 1200f, 60f));
            pedalsLaidOutFor = -1;
        }

        int pedalsLaidOutFor = -1;
        bool resultLaidOutForThree;
        bool resultLaidOutForOrbit;

        /// <summary>
        /// Gas outermost, brake further in, extras above them, on the side opposite the stick.
        /// Without the gas button (auto gas) the brake takes the outer place.
        /// </summary>
        void LayoutPedals(bool gasOn)
        {
            int key = (gasOn ? 1 : 0) + (FlatSettings.StickRight ? 2 : 0) + (portrait ? 4 : 0);
            if (key == pedalsLaidOutFor) return;
            pedalsLaidOutFor = key;

            bool mirror = FlatSettings.StickRight;
            Vector2 corner = new Vector2(1f, 0f); // bottom right for "stick left"
            float edge = portrait ? 30f : 40f;
            float w = portrait ? 220f : 240f, gap = portrait ? 20f : 30f;
            float pedalH = portrait ? 280f : 260f;
            float outerX = -edge, innerX = -edge - w - gap;
            float extrasY = 40f + pedalH + 30f;

            PlaceMirrored(gas, corner, new Vector2(outerX, 40f), new Vector2(w, pedalH), mirror);
            PlaceMirrored(brake, corner, new Vector2(gasOn ? innerX : outerX, 40f), new Vector2(w, pedalH), mirror);
            // Hexagon centred over the outer pedal, battery button centred beside it
            PlaceMirrored(item, corner, new Vector2(outerX - (w - HexSize) * 0.5f, extrasY), new Vector2(HexSize, HexSize), mirror);
            PlaceMirrored(convert, corner, new Vector2(innerX, extrasY + (HexSize - 140f) * 0.5f), new Vector2(w, 140f), mirror);
        }

        static void PlaceMirrored(Pad pad, Vector2 anchor, Vector2 position, Vector2 size, bool mirror)
        {
            if (mirror)
            {
                anchor.x = 1f - anchor.x;
                position.x = -position.x;
            }
            Place(pad, anchor, position, size);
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
            const float rowH = 120f, gap = 16f, w = 680f;
            pausePanel = new GameObject("Pause Menu", typeof(RectTransform));
            var panel = (RectTransform)pausePanel.transform;
            panel.SetParent(parent, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(w + 80f, 4f * rowH + 3f * gap + 80f);
            var plate = pausePanel.AddComponent<Image>();
            plate.color = PanelColor;
            plate.raycastTarget = false;

            Vector2 top = new Vector2(0.5f, 1f);
            float y = -40f;
            Pad Row(string name)
            {
                Pad p = MakePad(panel, name, "", top, new Vector2(0f, y), new Vector2(w, rowH), 44);
                y -= rowH + gap;
                return p;
            }
            resume = Row("Resume");
            options = Row("Options");
            resetBike = Row("Reset Bike");
            mainMenu = Row("Main Menu");

            pausePanel.SetActive(false);
        }

        /// <summary>Button texts in the current language.</summary>
        void Relabel()
        {
            // Gas and brake show a picture when there is one
            brake.label.text = brake.icon != null && brake.icon.enabled ? "" : Localization.Get("flat.brake");
            gas.label.text = gas.icon != null && gas.icon.enabled ? "" : Localization.Get("flat.gas");
            item.label.text = Localization.Get("flat.item");
            convert.label.text = Localization.Get("flat.convert");
            bool online = OnlineRace.Active; // online: back to the lobby / leave the session
            again.label.text = Localization.Get(online ? "online.lobby" : "flat.again");
            toMenu.label.text = Localization.Get(online ? "online.leave" : "result.tracks"); // after the finish: straight to the track selection
            next.label.text = Localization.Get("result.next");
            resume.label.text = Localization.Get("flat.resume");
            options.label.text = Localization.Get("menu.options");
            resetBike.label.text = Localization.Get("flat.reset");
            mainMenu.label.text = Localization.Get(online ? "online.lobby" : "flat.menu");
        }

        static readonly Color HexIdle = new Color(0.55f, 0.5f, 0.85f, 0.35f);
        Image lockRing; // missile lock-on signal around the hexagon
        static readonly Color IconIdle = new Color(0.72f, 0.66f, 1f, 0.3f);
        static readonly Color EnergyIcon = new Color(0.72f, 0.66f, 1f);

        /// <summary>
        /// Extra buttons show pictures: the held extra (tinted in its colour, flicking through the extras while
        /// the pad's roulette runs) and a battery with the energy it would give. Without an extra they show their label.
        /// </summary>
        void UpdateItemPads()
        {
            ItemHolder items = race != null && race.bike != null ? race.bike.Items : null;
            ItemDefinition held = items != null ? items.Held : null;
            bool hasItem = held != null;

            if (hasItem)
            {
                if (items.RouletteTimeLeft > 0f)
                {
                    ItemType[] types = ItemDefinition.ImplementedTypes;
                    ItemType t = types[(int)(Time.time * 12f) % types.Length];
                    item.icon.sprite = ItemIcons.For(t);
                    item.icon.color = ItemDefinition.DefaultColor(t);
                }
                else
                {
                    item.icon.sprite = ItemIcons.For(held);
                    item.icon.color = held.color;
                }
            }
            bool itemPicture = hasItem && item.icon.sprite != null;
            if (item.icon.enabled != itemPicture) item.icon.enabled = itemPicture;
            // The hexagon frame glows in the colour of the extra (idle and dim when empty); the label is only
            // a fallback if the hexagon sprite is missing
            bool hexagon = item.background.sprite != null;
            bool label = !itemPicture && !hexagon;
            if (item.label.enabled != label) item.label.enabled = label;
            if (hexagon)
            {
                Color frame = !hasItem ? HexIdle
                    : items.RouletteTimeLeft > 0f ? Color.Lerp(HexIdle, Color.white, 0.5f)
                    : items.CanUse ? held.color
                    : Color.Lerp(HexIdle, held.color, 0.4f); // missile without lock (when it needs one)
                item.background.color = item.held ? Color.Lerp(frame, Color.white, 0.5f) : frame;
            }

            ItemIcons.UpdateLockRing(lockRing, items != null && items.LockTarget != null, hasItem ? held.color : Color.white);

            // Battery + "+20": the amount only once the roulette has stopped
            bool energyPicture = convert.icon.sprite != null;
            if (convert.icon.enabled != energyPicture) convert.icon.enabled = energyPicture;
            bool ready = hasItem && items.RouletteTimeLeft <= 0f;
            convert.icon.color = ready ? EnergyIcon : IconIdle;
            if (energyPicture)
            {
                string amount = ready ? "+" + Mathf.RoundToInt(held.energyValue) : "+";
                if (convert.label.text != amount) convert.label.text = amount;
                convert.label.rectTransform.anchoredPosition = new Vector2(55f, 0f);
                convert.label.color = ready ? EnergyIcon : IconIdle;
            }
        }

        /// <summary>Thin cyan frame inside the edges of <paramref name="rt"/> (it grows and shrinks with the pad).</summary>
        static Image[] AddFrame(RectTransform rt)
        {
            var edges = new Image[4];
            // anchorMin, anchorMax and the size across the edge, for top, bottom, left, right
            Vector2[,] a =
            {
                { new Vector2(0f, 1f), new Vector2(1f, 1f) }, { new Vector2(0f, 0f), new Vector2(1f, 0f) },
                { new Vector2(0f, 0f), new Vector2(0f, 1f) }, { new Vector2(1f, 0f), new Vector2(1f, 1f) },
            };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Frame", typeof(RectTransform));
                var e = (RectTransform)go.transform;
                e.SetParent(rt, false);
                e.anchorMin = a[i, 0];
                e.anchorMax = a[i, 1];
                e.pivot = new Vector2(a[i, 0].x == a[i, 1].x ? a[i, 0].x : 0.5f, a[i, 0].y == a[i, 1].y ? a[i, 0].y : 0.5f);
                bool horizontal = i < 2;
                e.sizeDelta = horizontal ? new Vector2(0f, FrameWidth) : new Vector2(FrameWidth, 0f);
                e.anchoredPosition = Vector2.zero;
                var image = go.AddComponent<Image>();
                image.color = Cyan;
                image.raycastTarget = false;
                edges[i] = image;
            }
            return edges;
        }

        static Image AddIcon(Pad pad, Vector2 position, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pad.rect, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(size, size);
            var image = go.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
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
            Image[] frame = AddFrame(rt);

            Text label = MakeText(rt, "Label", fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            label.text = text;
            var pad = new Pad { rect = rt, background = image, label = label, frame = frame };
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

        static Sprite ringSprite, discSprite;

        /// <summary>Round sprite drawn in code (no texture asset needed): a ring with a faint fill, or a solid disc.</summary>
        static Sprite CircleSprite(bool ring)
        {
            Sprite cached = ring ? ringSprite : discSprite;
            if (cached != null) return cached;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = ring ? "Stick Ring" : "Stick Knob" };
            var pixels = new Color32[size * size];
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                    float edge = Mathf.Clamp01(r - d);                // soft outer edge
                    float a = ring ? Mathf.Max(Mathf.Clamp01(d - (r - 6f)) * edge, 0.25f * edge) : edge;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            if (ring) ringSprite = sprite; else discSprite = sprite;
            return sprite;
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
