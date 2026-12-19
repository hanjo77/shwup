using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>
    /// The waiting room of the online race, built at runtime: "Waiting for more players", the list of players,
    /// the seconds until the race starts by itself, and a START button once at least two players are there.
    /// Also shows single messages ("Connecting...", "No connection").
    /// VR and desktop: a plate in front of the bike (VR clicks with the controller lasers, desktop with the mouse);
    /// phones: on the screen (tap).
    /// </summary>
    public class OnlineLobbyPanel : MonoBehaviour
    {
        /// <summary>Called when START is clicked.</summary>
        public System.Action onStart;
        /// <summary>Called with -1 / +1 when the host clicks the lap buttons.</summary>
        public System.Action<int> onLaps;

        GameObject plate;
        Text title, list, lapsText, timer;
        MenuButton startButton, lapsMinus, lapsPlus;
        MenuButton[] buttons;
        bool[] hovered;

        const int MaxListLines = 8;

        /// <summary>Only a title line (connecting, no connection). Null or empty hides the panel.</summary>
        public void ShowMessage(string message)
        {
            if (plate == null) return;
            bool visible = !string.IsNullOrEmpty(message);
            if (visible) PlaceOnce();
            SetActive(plate, visible);
            if (!visible) return;
            Layout(false);
            SetText(title, message);
            SetText(list, "");
            SetText(lapsText, "");
            SetText(timer, "");
            foreach (MenuButton b in buttons) SetActive(b.gameObject, false);
        }

        /// <summary>
        /// The waiting room: player lines, laps (with -/+ for the host), seconds until the automatic start (negative = hidden),
        /// START button.
        /// </summary>
        public void ShowLobby(IReadOnlyList<string> players, int laps, bool canEditLaps, float secondsLeft, bool canStart)
        {
            if (plate == null) return;
            PlaceOnce();
            SetActive(plate, true);
            Layout(true);
            SetText(title, Localization.Get("online.waiting"));
            sb.Clear();
            for (int i = 0; i < players.Count && i < MaxListLines; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(players[i]);
            }
            SetText(list, sb.ToString());
            SetText(lapsText, laps > 0 ? Localization.Format("options.laps", laps) : "");
            SetActive(lapsMinus.gameObject, canEditLaps);
            SetActive(lapsPlus.gameObject, canEditLaps);
            SetText(timer, secondsLeft >= 0f ? Localization.Format("online.autostart", Mathf.CeilToInt(secondsLeft)) : "");
            SetActive(startButton.gameObject, canStart);
        }

        public void Hide()
        {
            if (plate != null) SetActive(plate, false);
        }

        bool placed;

        /// <summary>Full waiting room, or a slim plate with just the title line (connecting, no connection).</summary>
        void Layout(bool lobby)
        {
            ((RectTransform)plate.transform).sizeDelta = lobby ? PanelSize : new Vector2(PanelSize.x, 150f);
            title.rectTransform.anchoredPosition = new Vector2(0f, lobby ? 245f : 0f);
        }

        /// <summary>Same distance and size as the result screen.</summary>
        const float ViewDistance = 1.9f;

        /// <summary>
        /// Puts the panel into the middle of the view, the first time it is shown (the camera exists by then), like the result
        /// screen: VR straight ahead of the seat (bike-local, it does not follow the head), desktop in front of the camera and
        /// drawn over the world (track walls and the bike nose never cut through it). Phones have it on the screen anyway.
        /// </summary>
        void PlaceOnce()
        {
            if (placed || FlatMode.IsActive) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            placed = true;
            if (UnityEngine.XR.XRSettings.isDeviceActive)
            {
                Transform parent = transform.parent;
                Transform seat = cam.transform.parent;
                if (parent == null || seat == null || !seat.IsChildOf(parent.root)) return;
                Vector3 eyes = parent.InverseTransformPoint(seat.position);
                transform.localPosition = eyes + Vector3.forward * ViewDistance;
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                Transform c = cam.transform;
                transform.SetPositionAndRotation(c.position + c.forward * ViewDistance, Quaternion.LookRotation(c.forward, c.up));
                DrawOnTop.Apply(gameObject);
            }
        }

        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder();

        static void SetText(Text t, string value)
        {
            if (t != null && t.text != value) t.text = value;
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        void Start()
        {
            // In Start, not in Create: AddComponent runs Awake before the fields are filled in
            if (startButton != null) startButton.onClick.AddListener(() => onStart?.Invoke());
            if (lapsMinus != null) lapsMinus.onClick.AddListener(() => onLaps?.Invoke(-1));
            if (lapsPlus != null) lapsPlus.onClick.AddListener(() => onLaps?.Invoke(1));
        }

        void Update()
        {
            if (buttons == null || plate == null || !plate.activeInHierarchy) return;
            // Mouse and touch by screen rectangles (like the result screen): the panel rides on the bike's Rigidbody,
            // so physics rays are not reliable for the mouse. VR lasers hit the buttons' colliders (MenuPointer).
            if (!PointerDown(out Vector2 position, out bool pressed, out bool hasPointer) || !hasPointer) return;
            Camera cam = FlatMode.IsActive ? null : Camera.main; // phones: the panel is on a screen-overlay canvas
            if (!FlatMode.IsActive && cam == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                MenuButton b = buttons[i];
                bool over = b.isActiveAndEnabled &&
                            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform, position, cam);
                if (over != hovered[i])
                {
                    hovered[i] = over;
                    b.SetHover(over);
                }
                if (over && pressed) b.Click();
            }
        }

        /// <summary>Pointer position and "pressed this frame" from the touch screen or the mouse.</summary>
        static bool PointerDown(out Vector2 position, out bool pressed, out bool hasPointer)
        {
            position = default;
            pressed = false;
            hasPointer = false;
#if ENABLE_INPUT_SYSTEM
            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                position = touch.primaryTouch.position.ReadValue();
                pressed = touch.primaryTouch.press.wasPressedThisFrame;
                hasPointer = true;
                return true;
            }
            Mouse mouse = Mouse.current;
            if (mouse == null) return true;
            position = mouse.position.ReadValue();
            pressed = mouse.leftButton.wasPressedThisFrame;
            hasPointer = true;
#else
            position = Input.mousePosition;
            pressed = Input.GetMouseButtonDown(0);
            hasPointer = true;
#endif
            return true;
        }

        // ======================================================================== Building

        static readonly Vector2 PanelSize = new Vector2(1000f, 640f);

        public static OnlineLobbyPanel Create(Transform bike)
        {
            var canvasGO = new GameObject("Online Lobby", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(bike, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGO.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rt = (RectTransform)canvasGO.transform;
            rt.sizeDelta = PanelSize;
            rt.localPosition = new Vector3(0f, 1.45f, 2.6f); // in front of the rider's eyes, like the result screen
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.0013f;          // 1000 units = 1.3 m

            var plateGO = new GameObject("Plate", typeof(RectTransform));
            plateGO.transform.SetParent(rt, false);
            var prt = (RectTransform)plateGO.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = PanelSize;
            var image = plateGO.AddComponent<Image>();
            image.color = new Color(0.02f, 0.02f, 0.06f, 0.9f);
            image.raycastTarget = false;
            var frame = plateGO.AddComponent<Outline>();
            frame.effectColor = new Color(0.1f, 0.9f, 1f);
            frame.effectDistance = new Vector2(5f, -5f);

            Font font = GameFont.Default;
            var panel = canvasGO.AddComponent<OnlineLobbyPanel>();
            panel.plate = plateGO;
            panel.title = MakeText(prt, "Title", font, 60, new Vector2(0f, 245f), new Vector2(960f, 90f), new Color(0.1f, 0.9f, 1f));
            panel.list = MakeText(prt, "Players", font, 40, new Vector2(0f, 65f), new Vector2(900f, 250f), Color.white);
            panel.list.verticalOverflow = VerticalWrapMode.Overflow;
            panel.lapsText = MakeText(prt, "Laps", font, 40, new Vector2(0f, -100f), new Vector2(400f, 64f), new Color(1f, 0.74f, 0.18f));
            panel.lapsMinus = MakeButton(prt, font, new Vector2(-250f, -100f), new Vector2(84f, 64f), null, "-");
            panel.lapsPlus = MakeButton(prt, font, new Vector2(250f, -100f), new Vector2(84f, 64f), null, "+");
            panel.timer = MakeText(prt, "Timer", font, 34, new Vector2(0f, -165f), new Vector2(900f, 50f), new Color(0.75f, 0.8f, 0.95f));
            panel.startButton = MakeButton(prt, font, new Vector2(0f, -250f), new Vector2(420f, 90f), "online.start", null);
            panel.startButton.Selected = true; // magenta frame: the suggested next step
            panel.buttons = new[] { panel.startButton, panel.lapsMinus, panel.lapsPlus };
            panel.hovered = new bool[panel.buttons.Length];
            foreach (MenuButton b in panel.buttons) b.gameObject.SetActive(false);
            plateGO.SetActive(false);

            // Phones: the chase camera is behind the bike, so the panel goes onto the screen instead
            if (FlatMode.IsActive)
                FlatControls.MoveCanvasToScreen(canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), 0.7f, 14,
                                                new Vector2(0f, 120f), 0.85f);
            return panel;
        }

        /// <summary>A <see cref="MenuButton"/> with a translated label (<paramref name="key"/>) or a fixed one (<paramref name="text"/>).</summary>
        static MenuButton MakeButton(RectTransform parent, Font font, Vector2 position, Vector2 size, string key, string text)
        {
            var go = new GameObject((key ?? text) + " Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);
            Text label = MakeText(rt, "Label", font, 44, Vector2.zero, size, Color.white);
            if (key != null) label.gameObject.AddComponent<LocalizedText>().key = key;
            else label.text = text;
            var button = go.AddComponent<MenuButton>(); // also adds the BoxCollider (VR lasers)
            button.background = bg;
            button.label = label;
            button.frame = outline;
            button.FitColliderToRect();
            return button;
        }

        static Text MakeText(RectTransform parent, string name, Font font, int size, Vector2 position, Vector2 rectSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = rectSize;
            rt.anchoredPosition = position;
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
