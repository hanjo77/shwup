using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// The one options screen of the game, organised in tabs, used everywhere:
    /// - VR / desktop main menu: built into the world-space menu canvas, clicked with the controller laser or the mouse
    ///   (<see cref="MenuButton"/> colliders, as before).
    /// - Phone (flat mode): a screen overlay, the same from the main menu and from the pause menu during a race,
    ///   tapped with the fingers (rectangles are hit-tested by hand, no EventSystem). See <see cref="CreateOnScreen"/>.
    ///
    /// Tabs: General (language, laps, body, camera shake), Controls (VR / desktop: lean steering, see <see cref="LeanSettings"/>;
    /// phone: stick / tilt / head steering,
    /// touch layout, auto gas, camera), both with a "test drive" on the Starter Track (see <see cref="TestDriveMode"/>,
    /// which shows only the Controls tab as an overlay while driving),
    /// Sound, Sensor (Bluetooth cadence sensor).
    /// Everything is built in code and stored in PlayerPrefs right away by the settings classes,
    /// so a change in the main menu shows up in the race and the other way round.
    ///
    /// Layout: rows are stacked from the top; the row height follows the room the panel has, so the same
    /// code gives compact rows on the 1000 x 800 VR panel and big touch rows on an upright phone.
    /// </summary>
    public class OptionsMenu : MonoBehaviour
    {
        public enum Tab { General, Controls, Sound, Sensor }

        /// <summary>Set by the main menu: opens its name page (Options > General > NAME). Null = no name row (pause menu).</summary>
        public static Action EditNameRequested;

        static readonly Color NeonCyan = new Color(0.1f, 0.95f, 1f);
        static readonly Color SoftText = new Color(0.75f, 0.8f, 0.95f);
        static readonly Color DimText = new Color(0.5f, 0.55f, 0.7f);
        static readonly Color PanelColor = new Color(0.02f, 0.02f, 0.06f, 0.94f);

        /// <summary>One element of a row: a button or a text, spanning x0..x1 of the row width (0..1).</summary>
        class Part
        {
            public RectTransform rect;
            public Text text;
            public MenuButton button;
            public Func<string> label;
            public Func<bool> selected;
            public float x0, x1;
            public bool live;
        }

        class Row
        {
            public Tab tab;
            public Func<bool> visible;
            public float weight = 1f;
            public readonly List<Part> parts = new List<Part>();
            public bool shown;
        }

        Action onBack;
        bool screenSpace;
        RectTransform root;
        Font font;
        readonly List<Row> rows = new List<Row>();
        readonly List<Part> parts = new List<Part>();
        readonly List<MenuButton> buttons = new List<MenuButton>();
        readonly List<(Tab tab, Part part)> tabs = new List<(Tab, Part)>();
        Part backPart;
        Tab tab = Tab.General;
        bool languageOpen;
        bool cameraChanged;
        Vector2 lastSize;
        int openedFrame;
        MenuButton touchHover;
        bool singleTab; // test drive overlay: only one tab, no tab bar
        RectTransform fitHost; // phone options screen: the plate, fitted to the content and sat at the bottom in portrait
        string backKey = "options.back";

        // ======================================================================== Creating

        /// <summary>Builds the options into <paramref name="parent"/> (filling it). <paramref name="onBack"/> runs on "back".</summary>
        public static OptionsMenu Create(RectTransform parent, bool screenSpace, Action onBack) => Create(parent, screenSpace, onBack, null, null);

        /// <summary>
        /// Like above; <paramref name="only"/> shows just that tab without the tab bar (test drive overlay),
        /// <paramref name="backKey"/> replaces the text of the back button.
        /// </summary>
        public static OptionsMenu Create(RectTransform parent, bool screenSpace, Action onBack, Tab? only, string backKey)
        {
            var go = new GameObject("Options", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var menu = go.AddComponent<OptionsMenu>();
            if (only.HasValue)
            {
                menu.singleTab = true;
                menu.tab = only.Value;
            }
            if (!string.IsNullOrEmpty(backKey)) menu.backKey = backKey;
            menu.Init(rt, screenSpace, onBack);
            return menu;
        }

        /// <summary>
        /// Flat mode: the options on their own screen overlay (inside the safe area, follows the phone's orientation).
        /// Starts hidden; show and hide it with <paramref name="screenRoot"/>.
        /// </summary>
        public static OptionsMenu CreateOnScreen(Transform parent, int sortingOrder, Action onBack, out GameObject screenRoot)
        {
            FlatScreenCanvas screen = FlatScreenCanvas.Create("Options (Screen)", sortingOrder, parent);
            var host = new GameObject("Options Panel", typeof(RectTransform));
            var rt = (RectTransform)host.transform;
            rt.SetParent(screen.SafeArea, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(24f, 24f);
            rt.offsetMax = new Vector2(-24f, -24f);
            var plate = host.AddComponent<Image>();
            plate.color = PanelColor;
            plate.raycastTarget = false;

            OptionsMenu menu = Create(rt, true, onBack);
            menu.fitHost = rt;
            screenRoot = screen.gameObject;
            screenRoot.SetActive(false);
            return menu;
        }

        void Init(RectTransform rt, bool screen, Action back)
        {
            root = rt;
            screenSpace = screen;
            onBack = back;
            font = GameFont.Default;
            Build();
            if (isActiveAndEnabled) Refresh();
        }

        void OnEnable()
        {
            Localization.Changed += Refresh;
            languageOpen = false;
            openedFrame = Time.frameCount;
            if (root != null) Refresh();
        }

        void OnDisable()
        {
            Localization.Changed -= Refresh;
            if (touchHover != null) touchHover.SetHover(false);
            touchHover = null;
        }

        /// <summary>Switches to <paramref name="t"/> (e.g. the main menu opening on Controls after a test drive).</summary>
        public void ShowTab(Tab t)
        {
            tab = t;
            languageOpen = false;
            Refresh();
        }

        /// <summary>Esc / gamepad B / Android back: closes the language list first, then leaves the options.</summary>
        public void Back()
        {
            if (languageOpen)
            {
                languageOpen = false;
                Refresh();
                return;
            }
            onBack?.Invoke();
        }

        void Update()
        {
            if (root == null) return;
            if (screenSpace) HandleTouch();

            // Rotated phone or resized window: lay out again
            if (root.rect.size != lastSize) Layout();

            // Rows whose visibility changes on its own (found Bluetooth devices) and live texts (sensor state, tilt readout)
            bool relayout = false;
            foreach (Row row in rows)
                if (row.tab == tab && IsShown(row) != row.shown) relayout = true;
            if (relayout) Refresh();
            else
                foreach (Part p in parts)
                    if (p.live && p.rect.gameObject.activeInHierarchy) UpdateLabel(p);
        }

        // ======================================================================== Content

        static bool Flat => FlatMode.IsActive;
        static bool Analog => FlatSettings.Steering != FlatSteering.Touch;

        void Build()
        {
            // ---- Tab bar ----
            if (!singleTab)
            {
                AddTab(Tab.General, "options.tab.general");
                AddTab(Tab.Controls, "options.tab.controls");
                AddTab(Tab.Sound, "options.tab.sound");
                AddTab(Tab.Sensor, "options.tab.sensor");
            }

            // ---- General ----
            ButtonRow(Tab.General, () => !languageOpen,
                   () => Localization.Get("options.language") + ": " + Localization.NativeName(Localization.Current).ToUpperInvariant() + "  ▼",
                   () => languageOpen = true);
            Language[] languages = Localization.All;
            for (int r = 0; r * 3 < languages.Length; r++)
            {
                Row row = NewRow(Tab.General, () => languageOpen);
                for (int c = 0; c < 3 && r * 3 + c < languages.Length; c++)
                {
                    Language language = languages[r * 3 + c];
                    AddButton(row, c / 3f, (c + 1) / 3f, () => Localization.NativeName(language).ToUpperInvariant(),
                              () => { languageOpen = false; Localization.Current = language; },
                              () => Localization.Current == language);
                }
            }
            // The player's name (online races); only where a name page exists (main menu, not the pause menu)
            ButtonRow(Tab.General, () => !languageOpen && EditNameRequested != null,
                      () => Localization.Format("options.name", PlayerName.Current), () => EditNameRequested?.Invoke());
            Stepper(Tab.General, () => !languageOpen, () => Localization.Format("options.laps", RaceSettings.Laps),
                    d => RaceSettings.Laps += d);
            ButtonRow(Tab.General, () => !languageOpen,
                   () => Localization.Get(RiderSettings.ShowPlayerBody ? "options.body.on" : "options.body.off"),
                   () => RiderSettings.ShowPlayerBody = !RiderSettings.ShowPlayerBody, () => RiderSettings.ShowPlayerBody);
            ButtonRow(Tab.General, () => !languageOpen,
                   () => Localization.Get(ComfortSettings.CameraShake ? "options.shake.on" : "options.shake.off"),
                   () => ComfortSettings.CameraShake = !ComfortSettings.CameraShake, () => ComfortSettings.CameraShake);
            ButtonRow(Tab.General, () => !languageOpen,
                   () => Localization.Get(LightSettings.Headlights ? "options.headlights.on" : "options.headlights.off"),
                   () => LightSettings.Headlights = !LightSettings.Headlights, () => LightSettings.Headlights);
            ButtonRow(Tab.General, () => !languageOpen,
                   () => Localization.Get(LightSettings.Taillights ? "options.taillights.on" : "options.taillights.off"),
                   () => LightSettings.Taillights = !LightSettings.Taillights, () => LightSettings.Taillights);

            // ---- Controls (phone only) ----
            if (Flat)
            {
                ButtonRow(Tab.Controls, null, SteeringLabel, () =>
                {
                    // Stick -> tilt -> head -> stick; the browser build has no head steering
                    int modes = FlatMode.HeadSteeringAvailable ? 3 : 2;
                    FlatSettings.Steering = (FlatSteering)(((int)FlatSettings.Steering + 1) % modes);
                    FlatControls.ApplySteeringMode();
                });
                ButtonRow(Tab.Controls, null,
                       () => Localization.Get(FlatSettings.StickRight ? "flat.layout.right" : "flat.layout.left"),
                       () => FlatSettings.StickRight = !FlatSettings.StickRight);
                ButtonRow(Tab.Controls, null, () => Localization.Get(CadenceSensor.Enabled ? "flat.autothrottle.sensor"
                                                                  : FlatSettings.AutoThrottle ? "flat.autothrottle.on" : "flat.autothrottle.off"),
                       () => { if (!CadenceSensor.Enabled) FlatSettings.AutoThrottle = !FlatSettings.AutoThrottle; },
                       () => FlatSettings.AutoThrottle && !CadenceSensor.Enabled);
                ButtonRow(Tab.Controls, null, CameraLabel, ToggleCamera);
                Stepper(Tab.Controls, null, () => Localization.Format("flat.deadzone", FlatSettings.DeadzonePercent),
                        d => FlatSettings.DeadzonePercent += d * FlatSettings.DeadzoneStep);
                ButtonRow(Tab.Controls, () => Analog, () => Localization.Get("flat.calibrate"), FlatControls.Calibrate);
                Stepper(Tab.Controls, () => Analog, FullAngleLabel, ChangeFullAngle);
                ButtonRow(Tab.Controls, () => Analog, InvertLabel, ToggleInvert);
                TextRow(Tab.Controls, () => Analog, FlatControls.SteeringReadout, 0.7f, NeonCyan, true);
                ButtonRow(Tab.Controls, () => !TestDriveMode.Active, () => Localization.Get("flat.testdrive"), TestDriveMode.Begin);
            }

            // ---- Controls (VR / desktop): the player's own lean steering, see LeanSettings ----
            if (!Flat)
            {
                ButtonRow(Tab.Controls, null, LeanModeLabel,
                          () => LeanSettings.SetMode((SteeringMode)(((int)LeanSettings.Mode(SteeringMode.LeanAndStick) + 1) % 3)));
                Stepper(Tab.Controls, null, () => LeanCmLabel(LeanSettings.LeanCm(BikeInput.DefaultSceneLeanCm)),
                        d => LeanSettings.SetLeanCm(LeanSettings.Step(LeanSettings.LeanCm(BikeInput.DefaultSceneLeanCm), d,
                                                    LeanSettings.MinLeanCm, LeanSettings.MaxLeanCm, LeanSettings.LeanCmStep)));
                Stepper(Tab.Controls, null, () => HeadRollLabel(LeanSettings.HeadRollDegrees(BikeInput.DefaultSceneHeadRoll)),
                        d => LeanSettings.SetHeadRollDegrees(LeanSettings.Step(LeanSettings.HeadRollDegrees(BikeInput.DefaultSceneHeadRoll), d,
                                                             LeanSettings.MinHeadRoll, LeanSettings.MaxHeadRoll, LeanSettings.HeadRollStep)));
                Stepper(Tab.Controls, null, () => Localization.Format("flat.deadzone", LeanSettings.DeadzonePercent(BikeInput.DefaultDeadzone)),
                        d => LeanSettings.SetDeadzonePercent(LeanSettings.DeadzonePercent(BikeInput.DefaultDeadzone) + d * LeanSettings.DeadzoneStep));
                Row leanRow = NewRow(Tab.Controls, null);
                AddButton(leanRow, 0f, 0.49f, () => Localization.Get("flat.calibrate"), () => { if (Head != null) Head.Recenter(); });
                AddButton(leanRow, 0.51f, 1f, () => Localization.Get("options.lean.reset"), LeanSettings.ResetToDefaults);
                TextRow(Tab.Controls, null, LeanReadout, 0.7f, NeonCyan, true);
                ButtonRow(Tab.Controls, () => !TestDriveMode.Active, () => Localization.Get("flat.testdrive"), TestDriveMode.Begin);
            }

            // ---- Sound ----
            Stepper(Tab.Sound, null, () => Localization.Format("options.music", Mathf.RoundToInt(SoundSettings.MusicVolume * 100f)),
                    d => SoundSettings.MusicVolume = SoundSettings.Step(SoundSettings.MusicVolume, d));
            Stepper(Tab.Sound, null, () => Localization.Format("options.effects", Mathf.RoundToInt(SoundSettings.EffectsVolume * 100f)), d =>
            {
                SoundSettings.EffectsVolume = SoundSettings.Step(SoundSettings.EffectsVolume, d);
                GameAudio.PlayEffect(SoundProfile.Active.Jingle, 1f, SoundProfile.Active.effects.menuClickPitch);
            });

            // ---- Cadence sensor ----
            Row sensorRow = NewRow(Tab.Sensor, null);
            AddButton(sensorRow, 0f, 0.49f, () => Localization.Get(CadenceSensor.Enabled ? "options.cadence.on" : "options.cadence.off"),
                      () => CadenceSensor.Instance.SetEnabled(!CadenceSensor.Enabled), () => CadenceSensor.Enabled).live = true;
            Part search = AddButton(sensorRow, 0.51f, 1f, () => Localization.Get("options.cadence.search"),
                                    () => { if (CadenceSensor.Enabled) CadenceSensor.Instance.SearchNewSensor(); });
            search.live = true;
            TextRow(Tab.Sensor, null, CadenceStatus, 0.7f, DimText, true);
            TextRow(Tab.Sensor, () => CadenceSensor.Enabled, () => Localization.Get("cadence.devices"), 0.6f, SoftText, false);
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                ButtonRow(Tab.Sensor, () => CadenceSensor.Enabled && index < CadenceSensor.Instance.FoundDevices.Count, () =>
                {
                    var devices = CadenceSensor.Instance.FoundDevices;
                    if (index >= devices.Count) return "";
                    CadenceDevice d = devices[index];
                    return d.HasCsc ? Localization.Format("cadence.device.csc", d.Name) : d.Name;
                }, () =>
                {
                    var devices = CadenceSensor.Instance.FoundDevices;
                    if (index < devices.Count) CadenceSensor.Instance.ConnectTo(devices[index]);
                }, () =>
                {
                    if (!CadenceSensor.Enabled) return false;
                    var devices = CadenceSensor.Instance.FoundDevices;
                    return index < devices.Count && devices[index].Address == CadenceSensor.SavedAddress;
                }).live = true;
            }
            Stepper(Tab.Sensor, null, () => Localization.Format("cadence.zero", CadenceSettings.ZeroThrustRpm),
                    d => CadenceSettings.ZeroThrustRpm += d * CadenceSettings.Step);
            Stepper(Tab.Sensor, null, () => Localization.Format("cadence.full", CadenceSettings.FullThrustRpm),
                    d => CadenceSettings.FullThrustRpm += d * CadenceSettings.Step);

            // ---- Back ----
            backPart = MakeButton(root, "Back", () => Localization.Get(backKey), Back, null);
        }

        static string LeanModeLabel() => Localization.Format("options.lean.mode", Localization.Get(LeanSettings.Mode(SteeringMode.LeanAndStick) switch
        {
            SteeringMode.Lean => "options.lean.mode.lean",
            SteeringMode.Stick => "options.lean.mode.stick",
            _ => "options.lean.mode.both"
        }));

        static string LeanCmLabel(int cm) => cm > 0 ? Localization.Format("options.lean.cm", cm)
                                                     : Localization.Get("options.lean.cm.off");

        static string HeadRollLabel(int degrees) => degrees > 0 ? Localization.Format("options.lean.roll", degrees)
                                                               : Localization.Get("options.lean.roll.off");

        HeadPoseTracker head;
        /// <summary>The headset rig of the scene (VR main menu), for the live lean line and "center".</summary>
        HeadPoseTracker Head => head != null ? head : head = FindFirstObjectByType<HeadPoseTracker>();

        /// <summary>Live line: how far the player leans (share of full lean) and the steering that makes.</summary>
        string LeanReadout()
        {
            HeadPoseTracker h = Head;
            if (h == null || !h.IsTracking) return Localization.Get("options.lean.notracking");
            float steer = BikeInput.PreviewSteer(h, out _);
            // What the head does right now (right = positive) and the steering it makes
            return Localization.Format("options.lean.live", Mathf.RoundToInt(h.LocalOffset.x * 100f),
                                       Mathf.RoundToInt(-h.RollDegrees), Mathf.RoundToInt(steer * 100f));
        }

        static string FullAngleLabel() => Localization.Format("flat.fullangle", FlatSettings.FullAngle);

        static void ChangeFullAngle(int d) => FlatSettings.FullAngle += d * FlatSettings.FullAngleStep;

        static string InvertLabel()
        {
            bool inverted = FlatSettings.Steering == FlatSteering.Head ? FlatSettings.HeadInvert : FlatSettings.TiltInvert;
            return Localization.Get(inverted ? "flat.invert.on" : "flat.invert.off");
        }

        static void ToggleInvert()
        {
            if (FlatSettings.Steering == FlatSteering.Head) FlatSettings.HeadInvert = !FlatSettings.HeadInvert;
            else FlatSettings.TiltInvert = !FlatSettings.TiltInvert;
        }

        string SteeringLabel() => Localization.Format("flat.steering", Localization.Get(FlatSettings.Steering switch
        {
            FlatSteering.Tilt => "flat.steering.tilt",
            FlatSteering.Head => "flat.steering.head",
            _ => "flat.steering.touch"
        }));

        void ToggleCamera()
        {
            FlatSettings.CameraView = FlatSettings.CameraView == FlatCameraView.Chase ? FlatCameraView.Cockpit : FlatCameraView.Chase;
            // The camera rig is rebuilt only when a race starts: in a race the new view comes with the next start,
            // a test drive simply starts again at once (on the start line, with the new view)
            if (TestDriveMode.Active && FlatControls.Active != null && FlatControls.Active.race != null)
            {
                FlatControls.Active.race.RestartRace();
                return;
            }
            cameraChanged = FlatControls.Active != null;
        }

        string CameraLabel()
        {
            string view = Localization.Get(FlatSettings.CameraView == FlatCameraView.Chase ? "flat.camera.chase" : "flat.camera.cockpit");
            string text = Localization.Format("flat.camera", view);
            return cameraChanged ? text + "\n<size=24>" + Localization.Get("flat.camera.next") + "</size>" : text;
        }

        static string CadenceStatus()
        {
            if (!CadenceSensor.Enabled) return Localization.Get("cadence.off");
            CadenceSensor sensor = CadenceSensor.Instance;
            return sensor.State switch
            {
                CadenceSensorState.Unsupported => Localization.Get("cadence.unsupported"),
                CadenceSensorState.NoPermission => Localization.Get("cadence.permission"),
                CadenceSensorState.BluetoothOff => Localization.Get("cadence.bluetoothoff"),
                CadenceSensorState.Connecting => Localization.Format("cadence.connecting", sensor.DeviceName),
                CadenceSensorState.Connected => Localization.Format("cadence.connected", sensor.DeviceName, Mathf.RoundToInt(sensor.Rpm)),
                CadenceSensorState.ConnectedUnknown => Localization.Format("cadence.unknown", sensor.DeviceName),
                CadenceSensorState.Off => Localization.Get("cadence.off"),
                _ => Localization.Format("cadence.searching", sensor.SeenDeviceCount),
            };
        }

        // ======================================================================== Row helpers

        Row NewRow(Tab rowTab, Func<bool> visible, float weight = 1f)
        {
            var row = new Row { tab = rowTab, visible = visible, weight = weight };
            rows.Add(row);
            return row;
        }

        /// <summary>A full-width button row.</summary>
        Part ButtonRow(Tab rowTab, Func<bool> visible, Func<string> label, Action onClick, Func<bool> selected = null) =>
            AddButton(NewRow(rowTab, visible), 0f, 1f, label, onClick, selected);

        /// <summary>"LAPS: 4   [-] [+]": calls <paramref name="change"/> with -1 or +1.</summary>
        void Stepper(Tab rowTab, Func<bool> visible, Func<string> label, Action<int> change)
        {
            Row row = NewRow(rowTab, visible);
            Part text = AddText(row, 0f, 0.7f, label, SoftText, false);
            text.text.alignment = TextAnchor.MiddleLeft;
            text.text.fontStyle = FontStyle.Bold;
            AddButton(row, 0.72f, 0.85f, () => "–", () => change(-1));
            AddButton(row, 0.87f, 1f, () => "+", () => change(1));
        }

        void TextRow(Tab rowTab, Func<bool> visible, Func<string> label, float weight, Color color, bool live) =>
            AddText(NewRow(rowTab, visible, weight), 0f, 1f, label, color, live);

        Part AddButton(Row row, float x0, float x1, Func<string> label, Action onClick, Func<bool> selected = null)
        {
            Part p = MakeButton(root, "Option", label, onClick, selected);
            p.x0 = x0;
            p.x1 = x1;
            row.parts.Add(p);
            return p;
        }

        Part AddText(Row row, float x0, float x1, Func<string> label, Color color, bool live)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            Text text = MakeText(rt, color);
            var p = new Part { rect = rt, text = text, label = label, x0 = x0, x1 = x1, live = live };
            parts.Add(p);
            row.parts.Add(p);
            return p;
        }

        void AddTab(Tab t, string key)
        {
            Part p = MakeButton(root, "Tab " + t, () => Localization.Get(key), () =>
            {
                tab = t;
                languageOpen = false;
            }, () => tab == t);
            tabs.Add((t, p));
        }

        /// <summary>A neon button like the ones of the menu scene; clicking runs the action and refreshes the whole page.</summary>
        Part MakeButton(RectTransform parent, string name, Func<string> label, Action onClick, Func<bool> selected)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);

            var labelGO = new GameObject("Label", typeof(RectTransform));
            var lrt = (RectTransform)labelGO.transform;
            lrt.SetParent(rt, false);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 2f);
            lrt.offsetMax = new Vector2(-8f, -2f);
            Text text = MakeText(lrt, NeonCyan);
            text.fontStyle = FontStyle.Bold;

            var button = go.AddComponent<MenuButton>(); // also adds the BoxCollider (used by the VR / mouse pointers)
            button.background = bg;
            button.label = text;
            button.frame = outline;
            bg.color = button.backgroundNormal;
            outline.effectColor = button.frameNormal;
            // On a screen overlay the collider would float somewhere in the 3D world: switch it off, touches are hit-tested by hand
            if (screenSpace) go.GetComponent<BoxCollider>().enabled = false;
            // A trigger is enough for the pointers (they hit triggers) and never touches the physics,
            // also when the panel rides on the bike (test drive overlay)
            else go.GetComponent<BoxCollider>().isTrigger = true;
            button.onClick.AddListener(() =>
            {
                onClick?.Invoke();
                // Phone test drive: every change starts the steering afresh (the current phone / head angle is straight ahead).
                // Not in VR: there you look at the panel while clicking, which must not become "straight ahead"
                if (singleTab && screenSpace) FlatControls.Calibrate();
                Refresh();
            });
            buttons.Add(button);

            var p = new Part { rect = rt, text = text, button = button, label = label, selected = selected };
            parts.Add(p);
            return p;
        }

        Text MakeText(RectTransform rt, Color color)
        {
            if (rt.anchorMin == rt.anchorMax) rt.pivot = new Vector2(0.5f, 0.5f);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            // Long translations shrink to fit instead of spilling over the button edges
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            return text;
        }

        // ======================================================================== Refresh + layout

        bool IsShown(Row row) => row.tab == tab && (row.visible == null || row.visible());

        /// <summary>Updates all texts, highlights and which rows are visible.</summary>
        void Refresh()
        {
            if (root == null) return;
            Layout();
            // Only what is on screen: hidden rows may ask for things that don't exist right now (sensor off ...)
            foreach (Part p in parts)
                if (p.rect.gameObject.activeSelf) UpdateLabel(p);
        }

        static void UpdateLabel(Part p)
        {
            if (p.label != null)
            {
                string s = p.label();
                if (p.text.text != s) p.text.text = s;
            }
            if (p.button != null && p.selected != null)
            {
                bool sel = p.selected();
                if (p.button.Selected != sel) p.button.Selected = sel;
            }
        }

        /// <summary>
        /// Phone options screen: in portrait the plate is only as tall as the current tab needs and sits at the bottom,
        /// so the bike stays visible above it; in landscape it fills the screen (inside the safe area) as before.
        /// </summary>
        void FitHost()
        {
            var parent = fitHost.parent as RectTransform;
            if (parent == null) return;
            const float margin = 24f;
            if (Screen.height <= Screen.width)
            {
                fitHost.anchorMin = Vector2.zero;
                fitHost.anchorMax = Vector2.one;
                fitHost.pivot = new Vector2(0.5f, 0.5f);
                fitHost.offsetMin = new Vector2(margin, margin);
                fitHost.offsetMax = new Vector2(-margin, -margin);
                return;
            }
            float height = Mathf.Min(ContentHeight, parent.rect.height - 2f * margin);
            fitHost.anchorMin = Vector2.zero;
            fitHost.anchorMax = new Vector2(1f, 0f);
            fitHost.pivot = new Vector2(0.5f, 0f);
            fitHost.offsetMin = new Vector2(margin, margin);
            fitHost.offsetMax = new Vector2(-margin, margin + height);
        }

        /// <summary>Phone: the height (screen units) the current tab needs with full-size rows, tab bar and back button.</summary>
        public float ContentHeight
        {
            get
            {
                const float unit = 130f, pad = 36f; // the phone values of Layout
                float weights = 0f;
                foreach (Row row in rows)
                    if (IsShown(row)) weights += row.weight;
                return 2f * pad + (singleTab ? 0f : unit * 1.35f) + unit * 1.35f + weights * unit;
            }
        }

        void Layout()
        {
            if (fitHost != null) FitHost();
            Vector2 size = root.rect.size;
            lastSize = size;
            if (size.x <= 0f || size.y <= 0f) return;

            float pad = screenSpace ? 36f : 30f;
            float maxUnit = screenSpace ? 130f : 78f;
            float width = Mathf.Min(size.x - 2f * pad, screenSpace ? 1000f : 820f);
            float bar = Mathf.Min(maxUnit, size.y * 0.1f);
            float top = size.y * 0.5f - pad;
            float bottom = -size.y * 0.5f + pad;

            // Tab bar along the top: each tab as wide as its text plus the same padding, all together filling the width
            float tabFont = bar * 0.4f;
            var tabWidths = new float[tabs.Count];
            float tabTotal = 0f;
            for (int i = 0; i < tabs.Count; i++)
            {
                tabWidths[i] = TextWidth(tabs[i].part.label(), tabFont) + 2f * bar * 0.4f;
                tabTotal += tabWidths[i];
            }
            float tabX = -width * 0.5f;
            for (int i = 0; i < tabs.Count; i++)
            {
                float w = tabTotal > 0f ? tabWidths[i] / tabTotal * width : width / tabs.Count;
                Place(tabs[i].part, tabX, w, top - bar * 0.5f, bar * 0.86f, tabFont);
                tabX += w;
            }
            // Back button at the bottom
            Place(backPart, -width * 0.3f, width * 0.6f, bottom + bar * 0.5f, bar * 0.86f, bar * 0.4f);

            // Rows of the current tab in between
            float y = singleTab ? top : top - bar * 1.35f;
            float rowsBottom = bottom + bar * 1.35f;
            float rowsLeft = -width * 0.5f, rowsWidth = width;

            float room = y - rowsBottom;
            float weights = 0f;
            foreach (Row row in rows)
            {
                row.shown = IsShown(row);
                if (row.shown) weights += row.weight;
            }
            float unit = Mathf.Min(maxUnit, room / Mathf.Max(1f, weights));
            foreach (Row row in rows)
            {
                foreach (Part p in row.parts)
                    if (p.rect.gameObject.activeSelf != row.shown) p.rect.gameObject.SetActive(row.shown);
                if (!row.shown) continue;
                float h = unit * row.weight;
                foreach (Part p in row.parts)
                {
                    float fontScale = p.button != null ? 0.48f : 0.4f;
                    Place(p, rowsLeft + p.x0 * rowsWidth, (p.x1 - p.x0) * rowsWidth, y - h * 0.5f, h * 0.86f, unit * 0.86f * fontScale);
                }
                y -= h;
            }
        }

        static readonly TextGenerator measure = new TextGenerator();

        /// <summary>Width of <paramref name="text"/> in the game font (bold, like the button labels) at <paramref name="fontSize"/>, in canvas units.</summary>
        float TextWidth(string text, float fontSize)
        {
            if (string.IsNullOrEmpty(text) || font == null) return 0f;
            var settings = new TextGenerationSettings
            {
                font = font,
                fontSize = Mathf.Max(1, Mathf.RoundToInt(fontSize)),
                fontStyle = FontStyle.Bold,
                richText = true,
                scaleFactor = 1f,
                lineSpacing = 1f,
                horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow,
                generationExtents = Vector2.zero,
                pivot = new Vector2(0.5f, 0.5f),
                textAnchor = TextAnchor.MiddleCenter,
                color = Color.white
            };
            return measure.GetPreferredWidth(text, settings);
        }

        static void Place(Part p, float left, float w, float centerY, float h, float fontSize)
        {
            RectTransform rt = p.rect;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(left + w * 0.5f, centerY);
            int fs = Mathf.Max(12, Mathf.RoundToInt(fontSize));
            p.text.fontSize = fs;
            p.text.resizeTextMaxSize = fs;
            if (p.button != null) p.button.FitColliderToRect();
        }

        // ======================================================================== Touch (screen overlay only)

        /// <summary>
        /// Phone: the button under the first finger is highlighted, a new touch clicks it.
        /// In the editor the mouse does the same. Ignores the frame the page opened in,
        /// so the tap that opened it doesn't also click what now lies under the finger.
        /// </summary>
        void HandleTouch()
        {
            Vector2 position;
            bool began;
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                position = t.position;
                began = t.phase == TouchPhase.Began;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { SetTouchHover(null); return; }
            }
            else if (!FlatMode.IsTouchDevice && Input.GetMouseButton(0))
            {
                position = Input.mousePosition;
                began = Input.GetMouseButtonDown(0);
            }
            else
            {
                SetTouchHover(null);
                return;
            }

            MenuButton hit = null;
            foreach (MenuButton b in buttons)
            {
                if (!b.isActiveAndEnabled) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform, position, null)) hit = b;
            }
            SetTouchHover(hit);
            if (began && hit != null && Time.frameCount != openedFrame)
                hit.Click();
        }

        void SetTouchHover(MenuButton b)
        {
            if (b == touchHover) return;
            if (touchHover != null) touchHover.SetHover(false);
            touchHover = b;
            if (touchHover != null) touchHover.SetHover(true);
        }
    }
}
