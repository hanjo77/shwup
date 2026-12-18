using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode: screen shape helpers for portrait and landscape. The phone may turn at any time
    /// (auto-rotation), so cameras and on-screen layouts ask here every frame instead of deciding once.
    /// The maths is pure (EditMode tests in Tests/Editor/FlatScreenTests).
    /// </summary>
    public static class FlatScreen
    {
        /// <summary>Width / height at and above which the layout counts as fully landscape.</summary>
        public const float LandscapeAspect = 1.1f;
        /// <summary>Width / height at and below which the layout counts as fully portrait (phones are about 0.46).</summary>
        public const float PortraitAspect = 0.65f;

        /// <summary>Current screen width / height.</summary>
        public static float Aspect => Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;

        /// <summary>True when the screen is taller than wide.</summary>
        public static bool IsPortrait => Screen.height > Screen.width;

        /// <summary>
        /// 0 = landscape, 1 = portrait, smooth in between (square-ish tablets get a mix), for blending camera values.
        /// </summary>
        public static float PortraitBlend(float aspect) =>
            Mathf.Clamp01((LandscapeAspect - aspect) / (LandscapeAspect - PortraitAspect));

        /// <summary>Horizontal field of view (degrees) of a camera with the given vertical field of view and aspect.</summary>
        public static float HorizontalFov(float verticalFov, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad) * aspect) * Mathf.Rad2Deg;

        /// <summary>Vertical field of view (degrees) that gives the wanted horizontal field of view at this aspect.</summary>
        public static float VerticalFov(float horizontalFov, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(horizontalFov * 0.5f * Mathf.Deg2Rad) / Mathf.Max(0.01f, aspect)) * Mathf.Rad2Deg;

        /// <summary>
        /// The orientation the screen really has right now. Screen.orientation normally reports it even while
        /// auto-rotation is on; should a platform answer "AutoRotation" or "Unknown", it is guessed from the screen size.
        /// </summary>
        public static ScreenOrientation CurrentOrientation
        {
            get
            {
                if (FlatWebInput.TryGetOrientation(out ScreenOrientation web)) return web; // browser: Unity doesn't know
                ScreenOrientation o = Screen.orientation;
                if (o == ScreenOrientation.Portrait || o == ScreenOrientation.PortraitUpsideDown ||
                    o == ScreenOrientation.LandscapeLeft || o == ScreenOrientation.LandscapeRight)
                    return o;
                return IsPortrait ? ScreenOrientation.Portrait : ScreenOrientation.LandscapeLeft;
            }
        }

        /// <summary>
        /// Lets the phone turn the picture between portrait and landscape (true), or keeps the current orientation (false).
        /// Tilt steering locks it while driving: turning the phone like a wheel must not flip the screen.
        /// Phones and tablets only; does nothing in the editor. In a browser this only works in fullscreen on Android;
        /// elsewhere the player has to switch on the phone's own rotation lock.
        /// </summary>
        public static void SetAutoRotate(bool on)
        {
            if (on == autoRotate) return;
            if (FlatWebInput.IsTouchDevice)
            {
                autoRotate = on;
                FlatWebInput.LockOrientation(!on);
                return;
            }
            if (!Application.isMobilePlatform) return;
            autoRotate = on;
            // Reading Screen.orientation while auto-rotating gives the real orientation, so remember our own state
            // instead of comparing with it (that would set AutoRotation again every frame).
            Screen.orientation = on ? ScreenOrientation.AutoRotation : CurrentOrientation;
        }

        static bool autoRotate = true;
    }
}
