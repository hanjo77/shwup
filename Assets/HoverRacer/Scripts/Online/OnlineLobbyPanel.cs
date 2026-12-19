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

        GameObject plate;
        Text title, list, timer;
        MenuButton startButton;
        bool hoverStart;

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
            SetText(timer, "");
            SetActive(startButton.gameObject, false);
        }

        /// <summary>The waiting room: player lines, seconds until the automatic start (negative = hidden), START button.</summary>
        public void ShowLobby(IReadOnlyList<string> players, float secondsLeft, bool canStart)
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
        }

        void Update()
        {
            if (startButton == null || !startButton.isActiveAndEnabled) return;
            // Mouse and touch by screen rectangles (like the result screen): the panel rides on the bike's Rigidbody,
            // so physics rays are not reliable for the mouse. VR lasers hit the button's collider (MenuPointer).
            if (!PointerDown(out Vector2 position, out bool pressed, out bool hasPointer) || !hasPointer) return;
            Camera cam = FlatMode.IsActive ? null : Camera.main; // phones: the panel is on a screen-overlay canvas
            if (!FlatMode.IsActive && cam == null) return;
            bool over = RectTransformUtility.RectangleContainsScreenPoint((RectTransform)startButton.transform, position, cam);
            if (over != hoverStart)
            {
                hoverStart = over;
                startButton.SetHover(over);
            }
            if (over && pressed) startButton.Click();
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
            panel.list = MakeText(prt, "Players", font, 40, new Vector2(0f, 40f), new Vector2(900f, 300f), Color.white);
            panel.list.verticalOverflow = VerticalWrapMode.Overflow;
            panel.timer = MakeText(prt, "Timer", font, 34, new Vector2(0f, -150f), new Vector2(900f, 50f), new Color(0.75f, 0.8f, 0.95f));
            panel.startButton = MakeButton(prt, font, new Vector2(0f, -240f));
            panel.startButton.gameObject.SetActive(false);
            plateGO.SetActive(false);

            // Phones: the chase camera is behind the bike, so the panel goes onto the screen instead
            if (FlatMode.IsActive)
                FlatControls.MoveCanvasToScreen(canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), 0.7f, 14,
                                                new Vector2(0f, 120f), 0.85f);
            return panel;
        }

        static MenuButton MakeButton(RectTransform parent, Font font, Vector2 position)
        {
            var size = new Vector2(420f, 90f);
            var go = new GameObject("Start Button", typeof(RectTransform));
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
            var localized = label.gameObject.AddComponent<LocalizedText>();
            localized.key = "online.start";
            var button = go.AddComponent<MenuButton>(); // also adds the BoxCollider (VR lasers)
            button.background = bg;
            button.label = label;
            button.frame = outline;
            button.Selected = true; // magenta frame: the suggested next step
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
