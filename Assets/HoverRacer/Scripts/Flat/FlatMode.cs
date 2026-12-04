using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// "Flat" = the game runs on a normal screen (phone, tablet) instead of in a headset:
    /// chase camera behind the bike, touch buttons, steering by tilting the phone or by tilting your head
    /// in front of the selfie camera. The Quest build never takes this path.
    ///
    /// Active when:
    /// - the build is for iOS (there is no VR on iOS), or
    /// - the scripting define HOVER_FLAT is set (the "Android flat" build sets it, see MobileFlatBuild), or
    /// - in the editor, "HoverRacer/Flat Mode/Preview in Editor" is switched on (to try it with the mouse).
    /// </summary>
    public static class FlatMode
    {
        /// <summary>EditorPrefs key of the editor preview toggle.</summary>
        public const string EditorPreviewPref = "HoverRacer.FlatMode.EditorPreview";

        public static bool IsActive
        {
            get
            {
#if UNITY_IOS || HOVER_FLAT
                return true;
#elif UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(EditorPreviewPref, false);
#else
                return false;
#endif
            }
        }

        static bool applied;

        /// <summary>Once per app start: frame rate, screen orientation (auto-rotation), no screen dimming while racing.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAppSettings()
        {
            if (!IsActive || applied) return;
            applied = true;
            FlatProfile profile = FlatProfile.Active;
            Application.targetFrameRate = profile.targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform)
            {
                // Portrait and landscape (either way round): the picture follows the phone.
                // Upside-down portrait stays off (iPhones with a notch don't allow it anyway).
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            profile.ApplyRenderScale();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>
        /// Menu scenes (everything without a race): the world-space menu must stay whole when the phone is upright,
        /// so its camera keeps the landscape width (<see cref="FlatCameraFit"/>). Race scenes set up their cameras
        /// in <see cref="FlatRaceRig"/>.
        /// </summary>
        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (Object.FindAnyObjectByType<RaceManager>() != null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
                {
                    if (cam.targetTexture != null || cam.orthographic) continue;
                    if (!cam.TryGetComponent(out FlatCameraFit _)) cam.gameObject.AddComponent<FlatCameraFit>().mode = FlatCameraFit.Mode.KeepWidth;
                }
            }
        }
    }
}
