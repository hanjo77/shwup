using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>Mouse control for the menu when no headset is active (desktop testing). Put it on the camera.</summary>
    [RequireComponent(typeof(Camera))]
    public class DesktopMenuPointer : MenuPointerBase
    {
        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void Update()
        {
            if (XRSettings.isDeviceActive)
            {
                ClearHover();
                return;
            }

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
