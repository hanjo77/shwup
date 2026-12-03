using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>Mouse (desktop testing) or touch (phone build) control for the menu when no headset is active. Put it on the camera.</summary>
    [RequireComponent(typeof(Camera))]
    public class DesktopMenuPointer : MenuPointerBase
    {
        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void Update()
        {
            if (XRSettings.isDeviceActive && !FlatMode.IsActive)
            {
                ClearHover();
                return;
            }

            // Touch (phones, tablets): a tap clicks the button under the finger
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                UpdatePointer(cam.ScreenPointToRay(touch.position), touch.phase == UnityEngine.TouchPhase.Began);
                return;
            }
            if (FlatMode.IsActive && Application.isMobilePlatform) return; // no finger on the screen: nothing hovered

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            bool pressed = mouse.leftButton.wasPressedThisFrame;
#else
            Vector2 position = Input.mousePosition;
            bool pressed = Input.GetMouseButtonDown(0);
#endif
            UpdatePointer(cam.ScreenPointToRay(position), pressed);
        }
    }
}
