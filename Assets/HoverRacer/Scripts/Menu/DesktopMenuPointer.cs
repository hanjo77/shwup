using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>Mouse (desktop testing) or touch (phone build, web build in a phone browser) control for the menu when no headset is active: click/tap buttons, drag to turn the track model. Put it on the camera.</summary>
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
                ReleaseDrag();
                return;
            }

            Ray ray;
            bool pressed, held;
            if (Input.touchCount > 0)
            {
                // Touch (phones, tablets): a tap clicks the button under the finger, a drag turns the track model
                Touch touch = Input.GetTouch(0);
                ray = cam.ScreenPointToRay(touch.position);
                pressed = touch.phase == UnityEngine.TouchPhase.Began;
                held = touch.phase != UnityEngine.TouchPhase.Ended && touch.phase != UnityEngine.TouchPhase.Canceled;
            }
            else if (FlatMode.IsActive && FlatMode.IsTouchDevice)
            {
                // No finger on the screen: nothing hovered, nothing held
                ClearHover();
                ReleaseDrag();
                return;
            }
            else
            {
#if ENABLE_INPUT_SYSTEM
                Mouse mouse = Mouse.current;
                if (mouse == null) return;
                ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                pressed = mouse.leftButton.wasPressedThisFrame;
                held = mouse.leftButton.isPressed;
#else
                ray = cam.ScreenPointToRay(Input.mousePosition);
                pressed = Input.GetMouseButtonDown(0);
                held = Input.GetMouseButton(0);
#endif
            }

            float distance = maxDistance;
            if (UpdateDrag(ray, held, ref distance)) return; // turning the track model
            UpdatePointer(ray, pressed);
            if (pressed) TryStartDrag(ray, ref distance);
        }
    }
}
