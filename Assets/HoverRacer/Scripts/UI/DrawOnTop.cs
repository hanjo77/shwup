using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Flat screens only (desktop, phone): draws 3D UI such as the result panel and the trophy over the world,
    /// so track walls and the bike can no longer cut through it.
    ///
    /// How: the objects go to their own layer (<see cref="Layer"/>), which the main camera no longer draws.
    /// A URP overlay camera, a child of the main camera with the same lens, draws only that layer after the
    /// main camera, on a cleared depth buffer - so nothing of the world can be in front of it.
    /// In VR this does nothing: there the panel keeps its real place in the scene (depth cues, comfort).
    /// </summary>
    public static class DrawOnTop
    {
        /// <summary>Layer 31 ("Draw On Top" in Project Settings > Tags and Layers).</summary>
        public const int Layer = 31;

        /// <summary>True when no headset is active (desktop or phone).</summary>
        public static bool Enabled => !XRSettings.isDeviceActive;

        /// <summary>Moves <paramref name="root"/> and all its children onto the on-top layer (flat screens only).</summary>
        public static void Apply(GameObject root)
        {
            if (root == null || !Enabled || EnsureOverlayCamera() == null) return;
            SetLayer(root.transform);
        }

        static void SetLayer(Transform t)
        {
            t.gameObject.layer = Layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i));
        }

        /// <summary>The overlay camera under the current main camera, created and added to its URP stack on first use.</summary>
        static Camera EnsureOverlayCamera()
        {
            Camera main = Camera.main;
            if (main == null) return null;
            var follower = main.GetComponentInChildren<DrawOnTopCamera>(true);
            if (follower != null) return follower.Camera;

            var mainData = main.GetUniversalAdditionalCameraData();
            if (mainData == null || mainData.renderType != CameraRenderType.Base) return null;

            var go = new GameObject("Draw On Top Camera", typeof(Camera));
            go.transform.SetParent(main.transform, false);
            var cam = go.GetComponent<Camera>();
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.Depth;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            // An overlay camera clears the depth buffer by default ("Clear Depth"), so the world can never hide what it draws
            // Same post-processing as before (bloom on the trophy glow), applied once at the end of the stack
            data.renderPostProcessing = mainData.renderPostProcessing;
            data.renderShadows = false;
            go.AddComponent<DrawOnTopCamera>().Follow(main, cam);

            main.cullingMask &= ~(1 << Layer);
            if (!mainData.cameraStack.Contains(cam)) mainData.cameraStack.Add(cam);
            return cam;
        }
    }

    /// <summary>Keeps the overlay camera's lens equal to its main camera (FOV changes, e.g. a speed effect).</summary>
    public class DrawOnTopCamera : MonoBehaviour
    {
        Camera main;
        public Camera Camera { get; private set; }

        public void Follow(Camera mainCamera, Camera overlay)
        {
            main = mainCamera;
            Camera = overlay;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (main == null || Camera == null) return;
            Camera.fieldOfView = main.fieldOfView;
            Camera.nearClipPlane = main.nearClipPlane;
            Camera.farClipPlane = main.farClipPlane;
            Camera.orthographic = main.orthographic;
            Camera.orthographicSize = main.orthographicSize;
        }
    }
}
