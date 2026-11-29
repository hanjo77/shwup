using UnityEngine;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace HoverRacer
{
    /// <summary>
    /// VR laser pointer for one controller. Follows the controller, draws a ray and clicks
    /// <see cref="MenuButton"/>s with the trigger. Must be a child of the same rig as the camera,
    /// so it can use the head's recentering (<see cref="HeadPoseTracker.TrackingToRig"/>).
    /// </summary>
    public class MenuPointer : MenuPointerBase
    {
        public XRNode hand = XRNode.RightHand;
        public HeadPoseTracker head;
        [Tooltip("Draws the ray (local space, 2 points)")]
        public LineRenderer line;
        [Tooltip("Controller model, hidden while the controller is not tracked")]
        public GameObject visual;
        [Tooltip("Extra rotation if the runtime only provides the grip pose (no aim pose)")]
        public Vector3 gripRotationOffset = new Vector3(35f, 0f, 0f);
        [Tooltip("Short vibration on hover and click")]
        [Range(0f, 1f)] public float hapticStrength = 0.25f;

        // OpenXR exposes the "aim" pose (where a laser should point) under these names
        static readonly InputFeatureUsage<Vector3> PointerPosition = new InputFeatureUsage<Vector3>("PointerPosition");
        static readonly InputFeatureUsage<Quaternion> PointerRotation = new InputFeatureUsage<Quaternion>("PointerRotation");

        InputDevice device;
        bool prevTrigger;

        void Update()
        {
            device = InputDevices.GetDeviceAtXRNode(hand);
            if (!device.isValid || !TryGetPose(out Vector3 position, out Quaternion rotation))
            {
                SetVisible(false);
                ClearHover();
                return;
            }
            SetVisible(true);

            if (head != null)
            {
                Pose p = head.TrackingToRig(position, rotation);
                position = p.position;
                rotation = p.rotation;
            }
            transform.localPosition = position;
            transform.localRotation = rotation;

            device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger);
            bool pressed = trigger && !prevTrigger;
            prevTrigger = trigger;

            float distance = UpdatePointer(new Ray(transform.position, transform.forward), pressed);
            if (line != null)
            {
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.SetPosition(0, Vector3.zero);
                line.SetPosition(1, Vector3.forward * distance);
            }
        }

        bool TryGetPose(out Vector3 position, out Quaternion rotation)
        {
            if (device.TryGetFeatureValue(PointerPosition, out position) &&
                device.TryGetFeatureValue(PointerRotation, out rotation))
                return true;

            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out position) &&
                device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation))
            {
                rotation *= Quaternion.Euler(gripRotationOffset);
                return true;
            }
            rotation = Quaternion.identity;
            return false;
        }

        void SetVisible(bool visible)
        {
            if (line != null) line.enabled = visible;
            if (visual != null && visual.activeSelf != visible) visual.SetActive(visible);
        }

        protected override void OnHoverEnter() => Buzz(0.03f);
        protected override void OnClick() => Buzz(0.08f);

        void Buzz(float seconds)
        {
            if (hapticStrength > 0f && device.isValid) device.SendHapticImpulse(0u, hapticStrength, seconds);
        }
    }
}
