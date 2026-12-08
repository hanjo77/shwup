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
    /// - Phone: the same page centred on the screen, below the pause button; the race keeps running.
    ///   The steering is calibrated when the test drive starts (head steering: as soon as the face is seen).
    /// </summary>
    public class TestDriveOverlay : MonoBehaviour
    {
        [Tooltip("VR: panel position relative to the camera rig (m; x right, y up, z forward)")]
        public Vector3 vrPosition = new Vector3(0f, -0.3f, 0.65f);
        [Tooltip("VR: panel rotation relative to the camera rig (degrees); tilted back towards the rider's eyes")]
        public Vector3 vrRotation = new Vector3(35f, 0f, 0f);
        [Tooltip("VR: panel width in metres")]
        public float vrWidth = 0.5f;

        static readonly Color PanelColor = new Color(0.02f, 0.02f, 0.06f, 0.8f);
        const float CanvasWidth = 900f, CanvasHeight = 760f;

        RaceManager race;
        RectTransform screenHost;
        bool calibratePending;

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
            rt.localPosition = vrPosition;
            rt.localRotation = Quaternion.Euler(vrRotation);
            rt.localScale = Vector3.one * (vrWidth / CanvasWidth);
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var plate = canvasGO.AddComponent<Image>();
            plate.color = PanelColor;
            plate.raycastTarget = false;

            OptionsMenu.Create(rt, false, Leave, OptionsMenu.Tab.Controls, "testdrive.end");
            foreach (Transform t in canvasGO.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            if (XRSettings.isDeviceActive) race.EnableMenuPointers();
            else if (Camera.main != null && Camera.main.GetComponent<DesktopMenuPointer>() == null)
                Camera.main.gameObject.AddComponent<DesktopMenuPointer>(); // desktop testing: click with the mouse
        }

        // ======================================================================== Phone

        void BuildOnScreen()
        {
            FlatScreenCanvas screen = FlatScreenCanvas.Create("Test Drive Options (Screen)", 18, transform);
            var host = new GameObject("Test Drive Panel", typeof(RectTransform));
            screenHost = (RectTransform)host.transform;
            screenHost.SetParent(screen.SafeArea, false);
            var plate = host.AddComponent<Image>();
            plate.color = PanelColor;
            plate.raycastTarget = false;
            PlaceOnScreen();
            OptionsMenu.Create(screenHost, true, Leave, OptionsMenu.Tab.Controls, "testdrive.end");
            calibratePending = true;
        }

        /// <summary>Centred, below the pause button (top centre) and above the bike and the driving buttons.</summary>
        void PlaceOnScreen()
        {
            bool portrait = Screen.height > Screen.width;
            screenHost.anchorMin = portrait ? new Vector2(0.03f, 0.45f) : new Vector2(0.27f, 0.3f);
            screenHost.anchorMax = portrait ? new Vector2(0.97f, 0.88f) : new Vector2(0.73f, 0.84f);
            screenHost.offsetMin = new Vector2(16f, 16f);
            screenHost.offsetMax = new Vector2(-16f, -16f);
        }

        void Update()
        {
            if (screenHost == null) return;
            PlaceOnScreen();
            if (calibratePending && (FlatSettings.Steering != FlatSteering.Head || FaceTiltTracker.Instance.IsTracking))
            {
                FlatControls.Calibrate();
                calibratePending = false;
            }
        }
    }
}
