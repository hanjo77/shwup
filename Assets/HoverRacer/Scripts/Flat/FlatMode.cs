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

        /// <summary>Once per app start: frame rate, screen orientation, no screen dimming while racing.</summary>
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
                // Landscape only, either way round
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            profile.ApplyRenderScale();
        }
    }
}
