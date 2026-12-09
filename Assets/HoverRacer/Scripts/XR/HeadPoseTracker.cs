using UnityEngine;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Reads the headset's head pose and moves the camera relative to the seat on the bike.
    /// "Recenter" stores your neutral seated pose - any deviation from it is your lean.
    /// Without a headset nothing happens (desktop testing with keyboard).
    /// Attach to the camera, which is a child of the "CameraRig" (= seat point) on the bike.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class HeadPoseTracker : MonoBehaviour
    {
        [Tooltip("Recenter automatically after putting on the headset (sit still for a moment)")]
        public bool autoRecenter = true;
        public float autoRecenterDelay = 1.5f;

        public bool IsTracking { get; private set; }
        public bool IsCalibrated { get; private set; }

        /// <summary>Head offset from the neutral pose, in bike space (m).</summary>
        public Vector3 LocalOffset => IsTracking ? transform.localPosition : Vector3.zero;

        /// <summary>Sideways head tilt in degrees (positive = tilted left).</summary>
        public float RollDegrees => IsTracking ? Mathf.DeltaAngle(0f, transform.localEulerAngles.z) : 0f;

        public event System.Action Recentered;

        Vector3 rawPos;
        Quaternion rawRot = Quaternion.identity;
        Vector3 neutralPos;
        Quaternion neutralInv = Quaternion.identity;
        float trackingTime;
        bool delayedRecenterDone;

        // The headset's own "recenter" (Quest: hold the Meta button) moves the tracking origin. Our neutral pose
        // was stored in the old origin, so the view would end up shifted: recenter ours as well when it happens.
        readonly System.Collections.Generic.List<XRInputSubsystem> inputSubsystems = new System.Collections.Generic.List<XRInputSubsystem>();
        readonly System.Collections.Generic.List<XRInputSubsystem> subscribed = new System.Collections.Generic.List<XRInputSubsystem>();
        bool systemRecentered;

        void OnEnable() => Application.onBeforeRender += OnBeforeRender;

        void OnDisable()
        {
            Application.onBeforeRender -= OnBeforeRender;
            foreach (XRInputSubsystem subsystem in subscribed)
                if (subsystem != null) subsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
            subscribed.Clear();
        }

        /// <summary>Listens to every running XR input subsystem (they may start after this component).</summary>
        void SubscribeToRecenter()
        {
            SubsystemManager.GetSubsystems(inputSubsystems);
            foreach (XRInputSubsystem subsystem in inputSubsystems)
            {
                if (subscribed.Contains(subsystem)) continue;
                subsystem.trackingOriginUpdated += OnTrackingOriginUpdated;
                subscribed.Add(subsystem);
            }
        }

        void OnTrackingOriginUpdated(XRInputSubsystem subsystem) => systemRecentered = true;

        void Update()
        {
            if (!FlatMode.IsActive) SubscribeToRecenter();
            Poll();
            if (systemRecentered && IsTracking)
            {
                systemRecentered = false;
                Recenter(); // the pose read just now is already in the new origin
            }
            if (IsTracking)
            {
                if (!IsCalibrated) Recenter(); // rough recenter right away
                trackingTime += Time.deltaTime;
                if (autoRecenter && !delayedRecenterDone && trackingTime > autoRecenterDelay)
                {
                    delayedRecenterDone = true;
                    Recenter(); // again once the player is seated
                }
            }
            Apply();
        }

        // Read again just before rendering = less latency
        void OnBeforeRender()
        {
            Poll();
            Apply();
        }

        void Poll()
        {
            // Phone builds: an AR plug-in (for the selfie-camera head steering) can show up as an XR "head" device.
            // Its pose must never move the camera.
            if (FlatMode.IsActive)
            {
                IsTracking = false;
                return;
            }

            InputDevice device = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!device.isValid) device = InputDevices.GetDeviceAtXRNode(XRNode.Head);

            IsTracking = device.isValid &&
                         (device.TryGetFeatureValue(CommonUsages.centerEyePosition, out rawPos) ||
                          device.TryGetFeatureValue(CommonUsages.devicePosition, out rawPos));

            if (IsTracking &&
                !device.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rawRot) &&
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out rawRot))
            {
                rawRot = Quaternion.identity;
            }
        }

        void Apply()
        {
            if (!IsTracking) return;
            transform.localPosition = neutralInv * (rawPos - neutralPos);
            transform.localRotation = neutralInv * rawRot;
        }

        /// <summary>
        /// Converts a pose from XR tracking space (e.g. a controller) into the rig space the camera lives in,
        /// using the same recentering as the head. Objects parented to the rig can use it as local pose.
        /// </summary>
        public Pose TrackingToRig(Vector3 position, Quaternion rotation)
        {
            return new Pose(neutralInv * (position - neutralPos), neutralInv * rotation);
        }

        /// <summary>Store the current head pose as neutral (view direction only, not head tilt).</summary>
        public void Recenter()
        {
            if (!IsTracking) return;
            neutralPos = rawPos;
            neutralInv = Quaternion.Inverse(Quaternion.Euler(0f, rawRot.eulerAngles.y, 0f));
            IsCalibrated = true;
            Recentered?.Invoke();
        }
    }
}
