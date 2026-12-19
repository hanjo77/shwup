using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode: adapts the field of view of a camera that is not the chase camera to the screen shape,
    /// every frame, because the phone may turn at any time. Unity keeps the vertical field of view fixed,
    /// so in portrait the picture would lose most of its width.
    /// - <see cref="Mode.KeepWidth"/> (menus): never narrower than <see cref="MenuHorizontalFov"/> from side to side, so the
    ///   whole menu panel (1.6 m wide at 2.2 m, see MenuSceneBuilder) fits across an upright phone. The bike on the
    ///   turntable beside the menu is then out of view, which is fine; in landscape nothing changes.
    /// - <see cref="Mode.Portrait"/> (cockpit view): blends to <see cref="FlatProfile.portraitFov"/> in portrait,
    ///   so the view is less of a keyhole without becoming a fisheye.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FlatCameraFit : MonoBehaviour
    {
        public enum Mode { KeepWidth, Portrait }

        public Mode mode = Mode.KeepWidth;

        /// <summary>Horizontal field of view the menu needs: the panel spans about 40 degrees, plus its frame and a margin.</summary>
        public const float MenuHorizontalFov = 52f;

        /// <summary>Upper limit, so a very narrow screen doesn't turn into a fisheye.</summary>
        const float MaxVerticalFov = 110f;

        Camera cam;
        float baseFov;

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseFov = cam.fieldOfView; // as set up in the scene, meant for landscape
        }

        void LateUpdate()
        {
            float aspect = cam.aspect;
            float fov = baseFov;
            if (mode == Mode.KeepWidth)
            {
                fov = Mathf.Clamp(FlatScreen.VerticalFov(MenuHorizontalFov, aspect), baseFov, MaxVerticalFov);
            }
            else
            {
                fov = Mathf.Lerp(baseFov, FlatProfile.Active.portraitFov, FlatScreen.PortraitBlend(aspect))
                      + SlopeLook.CockpitExtraFov; // wider while the road ahead bends up (Race Profile "Slope look")
            }
            if (!Mathf.Approximately(cam.fieldOfView, fov)) cam.fieldOfView = fov;
        }
    }
}
