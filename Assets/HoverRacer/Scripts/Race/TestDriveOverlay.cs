using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// During a test drive (<see cref="TestDriveMode"/>): the Controls options while riding, so the steering can be
    /// tuned and felt at the same time. Added by the <see cref="RaceManager"/>.
    /// - VR / desktop: a small world-space panel fixed to the bike's camera rig, low in front (it rides with the bike,
    ///   never with the head - no forced motion), clicked with the controller lasers (trigger) or the mouse.
    /// - Phone: the same page centred on the screen; the race keeps running (no pause button in a test drive).
    /// A toggle button (below the VR panel, top centre on phones) hides the panel for a free ride and brings it back.
    /// A steering bar above the panel stays visible either way: raw signal (magenta tick), dead zone (pale band) and
    /// the resulting steering (cyan fill from the centre).
    ///   The steering is calibrated when the test drive starts (head steering: as soon as the face is seen).
    /// </summary>
    public class TestDriveOverlay : MonoBehaviour
    {
        [Tooltip("VR: panel position relative to the camera rig (m; x right, y up, z forward)")]
        public Vector3 vrPosition = new Vector3(0f, 0f, 1f);
        [Tooltip("VR: panel rotation relative to the camera rig (degrees); x tilts it back towards the rider's eyes")]
        public Vector3 vrRotation = Vector3.zero;
        [Tooltip("VR: panel width in metres")]
        public float vrWidth = 0.5f;

        static readonly Color PanelColor = new Color(0.02f, 0.02f, 0.06f, 0.8f);
        const float ToggleGap = 20f;       // phone: space between the panel's top edge and the toggle
        const float PortraitBottom = 350f; // phone, portrait: panel bottom in screen units, just above the pedals
        const float CanvasWidth = 900f, CanvasHeight = 600f; // just the lean rows + end button, no empty space
        const float BarHeight = 34f;       // steering bar (canvas units)
        static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);
        static readonly Color Magenta = new Color(1f, 0.15f, 0.8f);

        RaceManager race;
        RectTransform screenHost;
        OptionsMenu screenMenu;
        GameObject panel;              // the options page with its plate (hidden by the toggle)
        RectTransform toggleRect;
        RectTransform worldPanel;      // VR / desktop canvas, placed from the vr* values every frame (tune them live in Play mode)
        Text toggleLabel;
        MenuButton toggleButton;
        bool calibratePending;
        RectTransform steerBar, steerFill, rawMark, deadzoneBand;

        public static TestDriveOverlay Create(RaceManager race)
        {
            var overlay = race.gameObject.AddComponent<TestDriveOverlay>();
            overlay.race = race;
            return overlay;
        }

        void Start()
        {
            if (FlatMode.IsActive) BuildOnScreen();
            else BuildInWorld();
        }

        void Leave() => TestDriveMode.Leave(race != null ? race.menuScene : "MainMenu");

        // ======================================================================== VR / desktop

        void BuildInWorld()
        {
            if (race == null || race.bike == null) return;
            HeadPoseTracker head = race.bike.GetComponentInChildren<HeadPoseTracker>();
            Transform rig = head != null && head.transform.parent != null ? head.transform.parent : race.bike.transform;

            var canvasGO = new GameObject("Test Drive Options", typeof(RectTransform), typeof(Canvas));
            canvasGO.layer = 2; // "Ignore Raycast": nothing else in the race aims at it (the pointers still do)
            var rt = (RectTransform)canvasGO.transform;
            rt.SetParent(rig, false);
            rt.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);
            worldPanel = rt;
            PlaceInWorld();
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            RectTransform page = MakePanel(rt);
            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            page.offsetMin = page.offsetMax = Vector2.zero;
            OptionsMenu.Create(page, false, Leave, OptionsMenu.Tab.Controls, "testdrive.end");

            // Toggle just below the panel: it stays when the panel is hidden
            MakeToggle(rt, false);
            toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0.5f, 0f);
            toggleRect.sizeDelta = new Vector2(360f, 80f);
            toggleRect.anchoredPosition = new Vector2(0f, -55f);
            toggleButton.FitColliderToRect();

            // Steering bar just above the panel
            MakeSteeringBar(rt);
            steerBar.anchorMin = new Vector2(0.1f, 1f);
            steerBar.anchorMax = new Vector2(0.9f, 1f);
            steerBar.pivot = new Vector2(0.5f, 0f);
            steerBar.offsetMin = new Vector2(0f, 14f);
            steerBar.offsetMax = new Vector2(0f, 14f + BarHeight);
            foreach (Transform t in canvasGO.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            if (XRSettings.isDeviceActive) race.EnableMenuPointers();
            else if (Camera.main != null && Camera.main.GetComponent<DesktopMenuPointer>() == null)
                Camera.main.gameObject.AddComponent<DesktopMenuPointer>(); // desktop testing: click with the mouse
            // The pointers sit in the bike: their rays would hit the bike's own colliders (nose, fairing) before the
            // lower buttons. In a test drive they only need this panel, which lives on "Ignore Raycast" (layer 2)
            foreach (MenuPointerBase pointer in FindObjectsByType<MenuPointerBase>(FindObjectsSortMode.None))
                pointer.layers = 1 << 2;
        }

        void PlaceInWorld()
        {
            worldPanel.localPosition = vrPosition;
            worldPanel.localRotation = Quaternion.Euler(vrRotation);
            worldPanel.localScale = Vector3.one * (Mathf.Max(0.05f, vrWidth) / CanvasWidth);
        }

        // ======================================================================== Phone

        void BuildOnScreen()
        {
            FlatScreenCanvas screen = FlatScreenCanvas.Create("Test Drive Options (Screen)", 18, transform);
            screenHost = MakePanel(screen.SafeArea);
            PlaceOnScreen();
            screenMenu = OptionsMenu.Create(screenHost, true, Leave, OptionsMenu.Tab.Controls, "testdrive.end");

            // Toggle right above the panel (placed with it in PlaceOnScreen)
            MakeToggle(screen.SafeArea, true);
            toggleRect.sizeDelta = new Vector2(380f, 90f);
            MakeSteeringBar(screen.SafeArea);
            steerBar.anchorMin = steerBar.anchorMax = steerBar.pivot = new Vector2(0.5f, 0f);
            steerBar.sizeDelta = new Vector2(600f, BarHeight);
            calibratePending = true;
        }

        // ======================================================================== Panel + toggle

        RectTransform MakePanel(RectTransform parent)
        {
            panel = new GameObject("Test Drive Panel", typeof(RectTransform));
            var rt = (RectTransform)panel.transform;
            rt.SetParent(parent, false);
            var plate = panel.AddComponent<Image>();
            plate.color = PanelColor;
            plate.raycastTarget = false;
            return rt;
        }

        // ======================================================================== Steering bar

        void MakeSteeringBar(RectTransform parent)
        {
            steerBar = UiRect("Steering Bar", parent, new Color(0f, 0f, 0f, 0.6f));
            deadzoneBand = UiRect("Dead Zone", steerBar, new Color(1f, 1f, 1f, 0.15f));
            steerFill = UiRect("Steering", steerBar, Cyan);
            RectTransform centre = UiRect("Centre", steerBar, new Color(1f, 1f, 1f, 0.6f));
            centre.anchorMin = new Vector2(0.5f, 0f);
            centre.anchorMax = new Vector2(0.5f, 1f);
            centre.sizeDelta = new Vector2(3f, 0f);
            rawMark = UiRect("Raw Signal", steerBar, Magenta);
            rawMark.sizeDelta = new Vector2(6f, 10f);
        }

        static RectTransform UiRect(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        void UpdateSteeringBar()
        {
            if (steerBar == null || race == null || race.input == null) return;
            bool flat = FlatMode.IsActive && FlatControls.Active != null;
            float s = Mathf.Clamp(race.input.Steer, -1f, 1f);
            float raw = flat ? FlatControls.Active.SteerRaw : race.input.LeanRaw;
            float dzPercent = flat ? FlatSettings.DeadzonePercent : LeanSettings.DeadzonePercent(race.input.deadzone);

            steerFill.anchorMin = new Vector2(0.5f + Mathf.Min(0f, s) * 0.5f, 0f);
            steerFill.anchorMax = new Vector2(0.5f + Mathf.Max(0f, s) * 0.5f, 1f);
            float r = 0.5f + Mathf.Clamp(raw, -1f, 1f) * 0.5f;
            rawMark.anchorMin = new Vector2(r, 0f);
            rawMark.anchorMax = new Vector2(r, 1f);
            float dz = dzPercent / 100f * 0.5f;
            deadzoneBand.anchorMin = new Vector2(0.5f - dz, 0f);
            deadzoneBand.anchorMax = new Vector2(0.5f + dz, 1f);
        }

        /// <summary>Neon button like the options' buttons; on a screen overlay it is tapped by hand (no collider).</summary>
        void MakeToggle(RectTransform parent, bool onScreen)
        {
            var go = new GameObject("Panel Toggle", typeof(RectTransform));
            toggleRect = (RectTransform)go.transform;
            toggleRect.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);

            var labelGO = new GameObject("Label", typeof(RectTransform));
            var lrt = (RectTransform)labelGO.transform;
            lrt.SetParent(toggleRect, false);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 2f);
            lrt.offsetMax = new Vector2(-8f, -2f);
            toggleLabel = labelGO.AddComponent<Text>();
            toggleLabel.font = GameFont.Default;
            toggleLabel.fontStyle = FontStyle.Bold;
            toggleLabel.alignment = TextAnchor.MiddleCenter;
            toggleLabel.raycastTarget = false;
            toggleLabel.resizeTextForBestFit = true;
            toggleLabel.resizeTextMinSize = 12;
            toggleLabel.resizeTextMaxSize = 40;
            toggleLabel.fontSize = 40;

            toggleButton = go.AddComponent<MenuButton>(); // also adds the BoxCollider (VR lasers, mouse)
            toggleButton.background = bg;
            toggleButton.label = toggleLabel;
            toggleButton.frame = outline;
            bg.color = toggleButton.backgroundNormal;
            outline.effectColor = toggleButton.frameNormal;
            var box = go.GetComponent<BoxCollider>();
            if (onScreen) box.enabled = false;
            else box.isTrigger = true; // rides on the bike: never part of its physics
            toggleButton.onClick.AddListener(TogglePanel);
            UpdateToggleLabel();
            Localization.Changed += UpdateToggleLabel;
        }

        void OnDestroy() => Localization.Changed -= UpdateToggleLabel;

        void TogglePanel()
        {
            if (panel == null) return;
            panel.SetActive(!panel.activeSelf);
            UpdateToggleLabel();
        }

        void UpdateToggleLabel()
        {
            if (toggleLabel == null) return;
            bool open = panel == null || panel.activeSelf;
            toggleLabel.text = Localization.Get("options.tab.controls") + (open ? "  ▲" : "  ▼");
        }

        /// <summary>Phone: a new touch (or a click in the editor) on the toggle.</summary>
        bool ToggleTapped()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && RectTransformUtility.RectangleContainsScreenPoint(toggleRect, t.position, null))
                    return true;
            }
            return !Application.isMobilePlatform && Input.GetMouseButtonDown(0) &&
                   RectTransformUtility.RectangleContainsScreenPoint(toggleRect, Input.mousePosition, null);
        }

        /// <summary>Centred below the toggle (top centre), above the bike and the driving buttons.</summary>
        void PlaceOnScreen()
        {
            bool portrait = Screen.height > Screen.width;
            if (portrait)
            {
                // Just above the on-screen pedals (FlatControls: 40 + 280 units high), as tall as the rows need,
                // growing upwards - at most up to below the toggle
                var parent = screenHost.parent as RectTransform;
                float room = parent != null ? parent.rect.height * 0.88f - PortraitBottom - BarHeight - ToggleGap : 1000f;
                float height = Mathf.Min(screenMenu != null ? screenMenu.ContentHeight : room, room);
                screenHost.anchorMin = new Vector2(0.03f, 0f);
                screenHost.anchorMax = new Vector2(0.97f, 0f);
                screenHost.pivot = new Vector2(0.5f, 0f);
                screenHost.offsetMin = new Vector2(16f, PortraitBottom);
                screenHost.offsetMax = new Vector2(-16f, PortraitBottom + height);
                // Toggle just above the panel; with the panel hidden it drops to where the panel starts
                if (toggleRect != null)
                {
                    bool open = panel == null || panel.activeSelf;
                    toggleRect.anchorMin = toggleRect.anchorMax = toggleRect.pivot = new Vector2(0.5f, 0f);
                    float barY = PortraitBottom + (open ? height + ToggleGap : 0f);
                    if (steerBar != null)
                    {
                        steerBar.anchorMin = steerBar.anchorMax = steerBar.pivot = new Vector2(0.5f, 0f);
                        steerBar.anchoredPosition = new Vector2(0f, barY);
                    }
                    toggleRect.anchoredPosition = new Vector2(0f, barY + (steerBar != null ? BarHeight + ToggleGap : 0f));
                }
                return;
            }
            if (toggleRect != null)
            {
                // Landscape: at the top centre, just above the panel (which ends at 84 % of the height)
                toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0.5f, 1f);
                toggleRect.pivot = new Vector2(0.5f, 1f);
                toggleRect.anchoredPosition = new Vector2(0f, -20f);
            }
            if (steerBar != null)
            {
                // Landscape: right below the toggle, above the panel
                steerBar.anchorMin = steerBar.anchorMax = steerBar.pivot = new Vector2(0.5f, 1f);
                steerBar.anchoredPosition = new Vector2(0f, -20f - 90f - 12f);
            }
            screenHost.anchorMin = new Vector2(0.27f, 0.3f);
            screenHost.anchorMax = new Vector2(0.73f, 0.84f);
            screenHost.pivot = new Vector2(0.5f, 0.5f);
            screenHost.offsetMin = new Vector2(16f, 16f);
            screenHost.offsetMax = new Vector2(-16f, -16f);
        }

        void Update()
        {
            if (worldPanel != null) PlaceInWorld();
            UpdateSteeringBar();
            if (screenHost == null) return;
            PlaceOnScreen();
            if (toggleRect != null && ToggleTapped()) toggleButton.Click();
            if (calibratePending && (FlatSettings.Steering != FlatSteering.Head || FaceTiltTracker.Instance.IsTracking))
            {
                FlatControls.Calibrate();
                calibratePending = false;
            }
        }
    }
}
