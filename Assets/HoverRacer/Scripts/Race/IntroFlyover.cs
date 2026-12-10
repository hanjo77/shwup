using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Flat screens only (desktop and phones, never in VR - no forced camera motion there): before the countdown the
    /// view starts high above the whole track and flies down to where the player's camera is (behind the bike in the
    /// chase view, in the cockpit otherwise), while the localized track name is shown.
    ///
    /// The camera itself is not taken over: only while it renders, it is moved to the flight pose and put back right
    /// after (RenderPipelineManager begin/end camera rendering). So the chase camera, the cockpit head pose and the
    /// audio listener keep working as usual, and the flight ends exactly in the camera's own pose.
    /// Started by <see cref="RaceManager"/>; the countdown waits until this object is gone.
    /// </summary>
    public class IntroFlyover : MonoBehaviour
    {
        Camera cam;
        Vector3 topPosition;
        Quaternion topRotation;
        float topFarClip;
        float holdSeconds, flightSeconds, elapsed;

        // The camera's own pose, put back after rendering
        Vector3 savedLocalPosition;
        Quaternion savedLocalRotation;
        float savedFarClip;
        bool moved;

        CanvasGroup titleGroup;
        GameObject titleCanvas;

        /// <summary>Seconds still to go (0 when done).</summary>
        public float Remaining => Mathf.Max(0f, holdSeconds + flightSeconds - elapsed);

        /// <summary>
        /// Starts the flyover for <paramref name="camera"/>: a moment of overview above <paramref name="trackBounds"/>
        /// (<paramref name="hold"/> s), then the flight down (<paramref name="flight"/> s). <paramref name="heading"/> is the
        /// bike's forward direction, so the overview is already turned the way the race starts.
        /// </summary>
        public static IntroFlyover Play(Camera camera, Bounds trackBounds, Vector3 heading, string title, string subtitle,
                                        Color subtitleColor, float hold, float flight, float heightFactor)
        {
            if (camera == null) return null;
            var go = new GameObject("Intro Flyover");
            var intro = go.AddComponent<IntroFlyover>();
            intro.cam = camera;
            intro.holdSeconds = Mathf.Max(0f, hold);
            intro.flightSeconds = Mathf.Max(0.1f, flight);
            intro.PlaceTop(trackBounds, heading, heightFactor);
            intro.BuildTitle(title, subtitle, subtitleColor);
            return intro;
        }

        /// <summary>Ends the flyover at once (the camera is back in its own pose on the next frame).</summary>
        public void Skip() => Destroy(gameObject);

        /// <summary>Overview pose: above the track centre, high enough that the whole track fits, looking straight down.</summary>
        void PlaceTop(Bounds bounds, Vector3 heading, float heightFactor)
        {
            Vector3 up = Vector3.up;
            Vector3 forward = Vector3.ProjectOnPlane(heading, up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();

            // Half the field of view in the narrower screen direction (portrait phones are narrow)
            float halfV = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float halfH = Mathf.Atan(Mathf.Tan(halfV) * Mathf.Max(0.1f, cam.aspect));
            float half = Mathf.Min(halfV, halfH);
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.z, 20f);
            float height = Mathf.Clamp(radius / Mathf.Tan(half) * Mathf.Max(0.5f, heightFactor), 60f, 5000f);

            topPosition = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + up * height;
            topRotation = Quaternion.LookRotation(-up, forward); // top of the picture = the way the race starts
            topFarClip = height + bounds.size.magnitude;
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            Restore();
        }

        void OnDestroy()
        {
            if (titleCanvas != null) Destroy(titleCanvas);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (titleGroup != null)
            {
                // Fade in quickly, stay during the overview, fade out over the last part of the flight
                float total = holdSeconds + flightSeconds;
                float fadeIn = Mathf.Clamp01(elapsed / 0.4f);
                float fadeOut = Mathf.Clamp01((total - elapsed) / Mathf.Min(0.8f, flightSeconds * 0.4f));
                titleGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            }
            if (Remaining <= 0f) Destroy(gameObject);
        }

        /// <summary>0 = overview, 1 = the camera's own pose.</summary>
        float Progress
        {
            get
            {
                float t = Mathf.Clamp01((elapsed - holdSeconds) / flightSeconds);
                return t * t * t * (t * (6f * t - 15f) + 10f); // smootherstep: starts and lands softly
            }
        }

        void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != cam || cam == null) return;
            Transform t = cam.transform;
            savedLocalPosition = t.localPosition;
            savedLocalRotation = t.localRotation;
            savedFarClip = cam.farClipPlane;
            moved = true;

            float p = Progress;
            Vector3 ownPosition = t.position;
            Quaternion ownRotation = t.rotation;
            t.SetPositionAndRotation(Vector3.Lerp(topPosition, ownPosition, p), Quaternion.Slerp(topRotation, ownRotation, p));
            // From high up the track would be cut off by the normal far plane
            cam.farClipPlane = Mathf.Max(savedFarClip, Mathf.Lerp(topFarClip, savedFarClip, p));
        }

        void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == cam) Restore();
        }

        void Restore()
        {
            if (!moved || cam == null) return;
            cam.transform.localPosition = savedLocalPosition;
            cam.transform.localRotation = savedLocalRotation;
            cam.farClipPlane = savedFarClip;
            moved = false;
        }

        // ======================================================================== Track name

        void BuildTitle(string title, string subtitle, Color subtitleColor)
        {
            titleCanvas = new GameObject("Intro Title", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = titleCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = titleCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            titleGroup = titleCanvas.GetComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            titleGroup.interactable = false;
            titleGroup.blocksRaycasts = false;

            var root = (RectTransform)titleCanvas.transform;
            Font font = GameFont.Default;
            Text name = MakeText(root, "Track Name", font, title, 130, new Vector2(0f, 230f), new Vector2(1700f, 170f), Color.white);
            var glow = name.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(0.1f, 0.9f, 1f, 0.8f);
            glow.effectDistance = new Vector2(4f, -4f);
            if (!string.IsNullOrEmpty(subtitle))
                MakeText(root, "League", font, subtitle, 54, new Vector2(0f, 120f), new Vector2(1700f, 70f), subtitleColor);
        }

        static Text MakeText(RectTransform parent, string name, Font font, string content, int size, Vector2 position,
                             Vector2 rectSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = rectSize;
            rt.anchoredPosition = position;
            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true; // long names on narrow (portrait) screens shrink instead of breaking
            text.resizeTextMinSize = size / 3;
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            return text;
        }
    }
}
