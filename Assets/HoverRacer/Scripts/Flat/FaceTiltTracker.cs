using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace HoverRacer
{
    public enum FaceTrackingState
    {
        Starting,
        /// <summary>This device can't track faces (no ARKit/ARCore, no TrueDepth camera, editor ...).</summary>
        Unsupported,
        /// <summary>Running, but no face in view.</summary>
        NoFace,
        Tracking
    }

    /// <summary>
    /// Flat mode, "head" steering: watches your face through the selfie camera (AR Foundation face tracking:
    /// ARKit on iPhone XS/XR and newer, ARCore Augmented Faces on Android) and reports how far your head is tilted
    /// sideways, relative to the phone. Nothing of the camera picture is shown or stored.
    ///
    /// AR Foundation needs an "XR Origin" (a tracking-space root with a camera) and an "AR Session".
    /// Both are built here in code, hidden; the AR camera never renders - the game keeps its own camera.
    /// </summary>
    public class FaceTiltTracker : MonoBehaviour
    {
        public FaceTrackingState State { get; private set; } = FaceTrackingState.Starting;

        /// <summary>Head tilt in degrees, positive = towards the right shoulder. Holds the last value when the face is lost.</summary>
        public float RollDegrees { get; private set; }

        public bool IsTracking => State == FaceTrackingState.Tracking;

        /// <summary>
        /// Why face tracking is unsupported (shown as "#n" next to the message, details in the device log):
        /// 1 = no XR settings, 2 = no AR loader (ARKit/ARCore not ticked in XR Plug-in Management),
        /// 3 = AR not available on this device, 4 = no face tracking subsystem (iOS: 'Face Tracking' not ticked under Apple ARKit).
        /// </summary>
        public int FailCode { get; private set; }

        void Fail(int code, string details)
        {
            FailCode = code;
            State = FaceTrackingState.Unsupported;
            Debug.LogWarning($"[HoverRacer] Head steering unavailable (#{code}): {details}");
        }

        static FaceTiltTracker instance;

        /// <summary>The running tracker, started on first use (it then lives across scenes, so the camera starts only once).</summary>
        public static FaceTiltTracker Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Face Tilt Tracker");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<FaceTiltTracker>();
                }
                return instance;
            }
        }

        /// <summary>Stops face tracking and releases the camera (when the player picks another steering mode).</summary>
        public static void Shutdown()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        ARFaceManager faces;

        IEnumerator Start()
        {
            // 1. The AR plug-in (ARKit / ARCore loader) must be running. The flat builds start it with the app;
            //    if not (e.g. "Initialize XR on Startup" is off), start it here.
            XRManagerSettings manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null) { Fail(1, "no XRGeneralSettings in this build."); yield break; }
            if (manager.activeLoader == null)
            {
                yield return manager.InitializeLoader();
                if (manager.activeLoader == null)
                {
                    Fail(2, "no AR loader could start. Build with 'HoverRacer > Flat Mode > Build iOS Xcode Project' " +
                            "or tick Apple ARKit (iOS) / Google ARCore (Android) under Project Settings > XR Plug-in Management.");
                    yield break;
                }
                manager.StartSubsystems();
            }

            // 2. Is AR available on this device at all (ARCore may need to be installed from the Play Store)?
            if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
                yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.Unsupported) { Fail(3, "ARSession reports this device as unsupported."); yield break; }

            // 3. Build the hidden AR rig: session + origin with a (never rendering) camera that asks for the selfie camera
            var sessionGO = new GameObject("AR Session");
            sessionGO.transform.SetParent(transform, false);
            sessionGO.AddComponent<ARSession>();

            var originGO = new GameObject("AR Face Origin");
            originGO.SetActive(false); // set everything up before the components wake up
            originGO.transform.SetParent(transform, false);
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGO.transform, false);
            var camGO = new GameObject("AR Camera");
            camGO.transform.SetParent(offset.transform, false);
            var arCam = camGO.AddComponent<Camera>();
            arCam.enabled = false;     // the game's own camera draws the picture
            arCam.cullingMask = 0;
            var cameraManager = camGO.AddComponent<ARCameraManager>();
            cameraManager.requestedFacingDirection = CameraFacingDirection.User;
            cameraManager.autoFocusRequested = false;

            var origin = originGO.AddComponent<XROrigin>();
            origin.Camera = arCam;
            origin.CameraFloorOffsetObject = offset;
            faces = originGO.AddComponent<ARFaceManager>();
            faces.requestedMaximumFaceCount = 1;
            originGO.SetActive(true);

            yield return null;
            yield return null;
            if (faces.subsystem == null)
            {
                Fail(4, "no face tracking subsystem (loader: " + manager.activeLoader.name + "). " +
                        "iOS: tick 'Face Tracking' under Project Settings > XR Plug-in Management > Apple ARKit, then rebuild.");
                yield break;
            }
            State = FaceTrackingState.NoFace;
        }

        void Update()
        {
            if (faces == null || State == FaceTrackingState.Unsupported) return;

            ARFace face = null;
            foreach (ARFace f in faces.trackables)
            {
                if (f.trackingState == TrackingState.Tracking) { face = f; break; }
            }
            if (face == null)
            {
                State = FaceTrackingState.NoFace;
                return;
            }

            // Face pose relative to the phone: the AR device pose comes in as an XR input device
            // (identity when the platform does not track the phone with the selfie camera, e.g. ARCore).
            Quaternion phone = Quaternion.identity;
            InputDevice device = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (device.isValid && !device.TryGetFeatureValue(CommonUsages.centerEyeRotation, out phone) &&
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out phone))
                phone = Quaternion.identity;
            Transform originT = faces.transform; // faces live under the origin; it stays at identity
            Quaternion faceInSession = Quaternion.Inverse(originT.rotation) * face.transform.rotation;
            Vector3 upInPhone = Quaternion.Inverse(phone) * (faceInSession * Vector3.up);

            RollDegrees = FlatSteeringMath.HeadRoll(upInPhone);
            State = FaceTrackingState.Tracking;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
