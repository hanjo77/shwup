using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Builds the "flat" phone versions from the same project, without touching the Quest set-up:
    /// - HoverRacer > Flat Mode > Build Android Flat APK: swaps OpenXR for ARCore (selfie-camera head steering),
    ///   sets the HOVER_FLAT define, its own package name, auto-rotation (portrait + landscape) and OpenGL ES 3, builds, then puts every
    ///   setting back exactly as it was. A normal Build (Quest) stays untouched.
    /// - HoverRacer > Flat Mode > Build iOS Xcode Project: assigns ARKit for iOS (iOS has no VR, so this stays),
    ///   camera permission text, bundle id, then exports the Xcode project. Open it on the Mac in Xcode.
    /// - HoverRacer > Flat Mode > Preview in Editor: plays flat mode in the editor (mouse = finger).
    /// Settings (package names, team id ...) live in the Mobile Flat Build asset next to this script.
    /// </summary>
    public static class MobileFlatBuild
    {
        const string MenuRoot = "HoverRacer/Flat Mode/";
        const string FlatDefine = "HOVER_FLAT";
        const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        const string ARCoreLoader = "UnityEngine.XR.ARCore.ARCoreLoader";
        const string ARKitLoader = "UnityEngine.XR.ARKit.ARKitLoader";

        // ======================================================================== Editor preview

        [MenuItem(MenuRoot + "Preview in Editor")]
        static void TogglePreview()
        {
            bool on = !EditorPrefs.GetBool(FlatMode.EditorPreviewPref, false);
            EditorPrefs.SetBool(FlatMode.EditorPreviewPref, on);
            Debug.Log(on
                ? "[HoverRacer] Flat mode preview ON: Play shows the phone version (chase camera, on-screen buttons; click = tap)."
                : "[HoverRacer] Flat mode preview OFF: Play shows the VR/desktop version again.");
        }

        [MenuItem(MenuRoot + "Preview in Editor", true)]
        static bool TogglePreviewValidate()
        {
            Menu.SetChecked(MenuRoot + "Preview in Editor", EditorPrefs.GetBool(FlatMode.EditorPreviewPref, false));
            return !EditorApplication.isPlaying;
        }

        // ======================================================================== Android flat

        [MenuItem(MenuRoot + "Build Android Flat APK")]
        public static void BuildAndroidFlat()
        {
            MobileFlatBuildConfig config = MobileFlatBuildConfig.GetOrCreate();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Android flat build", "The Android Build Support module is not installed (Unity Hub > Installs > Add modules).", "OK");
                return;
            }
            XRGeneralSettings xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (xr == null || xr.AssignedSettings == null)
            {
                EditorUtility.DisplayDialog("Android flat build", "No XR settings for Android found (Project Settings > XR Plug-in Management, Android tab).", "OK");
                return;
            }

            var target = NamedBuildTarget.Android;
            // ---- Remember everything we change ----
            List<XRLoader> loaders = xr.AssignedSettings.activeLoaders.ToList();
            bool initOnStart = xr.InitManagerOnStart;
            string defines = PlayerSettings.GetScriptingDefineSymbols(target);
            string identifier = PlayerSettings.GetApplicationIdentifier(target);
            bool defaultApis = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            var orientation = OrientationState.Capture();

            try
            {
                // ---- Phone set-up ----
                XRPackageMetadataStore.RemoveLoader(xr.AssignedSettings, OpenXRLoader, BuildTargetGroup.Android);
                if (!XRPackageMetadataStore.AssignLoader(xr.AssignedSettings, ARCoreLoader, BuildTargetGroup.Android))
                    Debug.LogWarning("[HoverRacer] Could not assign the ARCore loader - is com.unity.xr.arcore installed? Head steering will fall back to buttons.");
                xr.InitManagerOnStart = true;
                SetARCoreOptional();
                PlayerSettings.SetScriptingDefineSymbols(target, AddDefine(defines, FlatDefine));
                PlayerSettings.SetApplicationIdentifier(target, config.androidPackageName);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 }); // what ARCore needs
                OrientationState.SetFlat();
                AssetDatabase.SaveAssets();

                string path = Path.Combine(config.outputFolder, "Android-Flat", config.androidApkName);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                Build(BuildTarget.Android, path, config.developmentBuild);
            }
            finally
            {
                // ---- Back to the Quest set-up, exactly as before ----
                xr.AssignedSettings.TrySetLoaders(loaders);
                xr.InitManagerOnStart = initOnStart;
                PlayerSettings.SetScriptingDefineSymbols(target, defines);
                PlayerSettings.SetApplicationIdentifier(target, identifier);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, defaultApis);
                orientation.Restore();
                EditorUtility.SetDirty(xr);
                EditorUtility.SetDirty(xr.AssignedSettings);
                AssetDatabase.SaveAssets();
            }
        }

        // ======================================================================== iOS

        [MenuItem(MenuRoot + "Build iOS Xcode Project")]
        public static void BuildIOS()
        {
            MobileFlatBuildConfig config = MobileFlatBuildConfig.GetOrCreate();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                EditorUtility.DisplayDialog("iOS build", "The iOS Build Support module is not installed (Unity Hub > Installs > Add modules).", "OK");
                return;
            }

            // iOS has no VR: ARKit stays assigned (it only runs when head steering is chosen)
            XRGeneralSettings xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.iOS);
            if (xr != null && xr.AssignedSettings != null)
            {
                if (!XRPackageMetadataStore.IsLoaderAssigned(ARKitLoader, BuildTargetGroup.iOS) &&
                    !XRPackageMetadataStore.AssignLoader(xr.AssignedSettings, ARKitLoader, BuildTargetGroup.iOS))
                    Debug.LogWarning("[HoverRacer] Could not assign the ARKit loader - is com.unity.xr.arkit installed? Head steering will fall back to buttons.");
                xr.InitManagerOnStart = true;
                EditorUtility.SetDirty(xr);
            }
            else
            {
                Debug.LogWarning("[HoverRacer] No XR settings for iOS: tick 'Apple ARKit' once under Project Settings > XR Plug-in Management (iOS tab).");
            }
            SetARKitFaceTracking();

            // Without the ARKit loader the phone can't start face tracking (the game then shows "#2") - stop here instead
            if (!XRPackageMetadataStore.IsLoaderAssigned(ARKitLoader, BuildTargetGroup.iOS))
            {
                EditorUtility.DisplayDialog("iOS build",
                    "Apple ARKit is not active for iOS, so head steering would not work.\n\n" +
                    "Tick 'Apple ARKit' under Edit > Project Settings > XR Plug-in Management (iOS tab), " +
                    "and 'Face Tracking' on its Apple ARKit page, then run this menu item again.", "OK");
                SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
                return;
            }

            var target = NamedBuildTarget.iOS;
            if (!string.IsNullOrEmpty(config.iosBundleId)) PlayerSettings.SetApplicationIdentifier(target, config.iosBundleId);
            PlayerSettings.iOS.cameraUsageDescription = config.cameraUsageDescription;
            if (!string.IsNullOrEmpty(config.appleTeamId))
            {
                PlayerSettings.iOS.appleDeveloperTeamID = config.appleTeamId;
                PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            }
            AssetDatabase.SaveAssets();

            var orientation = OrientationState.Capture();
            try
            {
                OrientationState.SetFlat();
                string path = Path.Combine(config.outputFolder, "iOS");
                Directory.CreateDirectory(path);
                Build(BuildTarget.iOS, path, config.developmentBuild);
            }
            finally
            {
                orientation.Restore();
                AssetDatabase.SaveAssets();
            }
        }

        // ======================================================================== Helpers

        static void Build(BuildTarget target, string path, bool development)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[HoverRacer] Flat build for {target} done: {Path.GetFullPath(path)}");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                Debug.LogError($"[HoverRacer] Flat build for {target} failed ({report.summary.result}), see the Console above.");
            }
        }

        static string AddDefine(string defines, string define)
        {
            var list = defines.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (!list.Contains(define)) list.Add(define);
            return string.Join(";", list);
        }

        /// <summary>ARCore "Optional": the app installs on phones without ARCore (head steering then falls back to buttons).</summary>
        static void SetARCoreOptional() =>
            SetPackageSetting("UnityEditor.XR.ARCore.ARCoreSettings, Unity.XR.ARCore.Editor", ("requirement", "Optional"));

        /// <summary>ARKit "Optional" and the face tracking subsystem on (Project Settings > XR Plug-in Management > Apple ARKit > Face Tracking).</summary>
        static void SetARKitFaceTracking() =>
            SetPackageSetting("UnityEditor.XR.ARKit.ARKitSettings, Unity.XR.ARKit.Editor", ("requirement", "Optional"), ("faceTracking", true));

        /// <summary>
        /// Sets fields of an AR package's settings asset by name (reflection, so this script still compiles
        /// when a package is missing or renames something - it only warns then).
        /// </summary>
        static void SetPackageSetting(string typeName, params (string member, object value)[] values)
        {
            Type type = Type.GetType(typeName);
            var settings = type?.GetMethod("GetOrCreateSettings", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                               ?.Invoke(null, null) as UnityEngine.Object;
            if (settings == null)
            {
                Debug.LogWarning($"[HoverRacer] {typeName} not found - set it by hand under Project Settings > XR Plug-in Management.");
                return;
            }
            foreach (var (member, value) in values)
            {
                var property = type.GetProperty(member);
                if (property == null || !property.CanWrite)
                {
                    Debug.LogWarning($"[HoverRacer] {type.Name}.{member} not found - set it by hand under Project Settings > XR Plug-in Management.");
                    continue;
                }
                object v = value is string s && property.PropertyType.IsEnum ? Enum.Parse(property.PropertyType, s) : value;
                property.SetValue(settings, v);
            }
            EditorUtility.SetDirty(settings);
        }

        /// <summary>
        /// Screen orientation is shared by Android and iOS in the Player settings - flat builds auto-rotate between
        /// portrait and landscape (no upside-down portrait). Restored after the build, so the Quest build keeps its own.
        /// </summary>
        struct OrientationState
        {
            UIOrientation defaultOrientation;
            bool portrait, portraitDown, left, right;

            public static OrientationState Capture() => new OrientationState
            {
                defaultOrientation = PlayerSettings.defaultInterfaceOrientation,
                portrait = PlayerSettings.allowedAutorotateToPortrait,
                portraitDown = PlayerSettings.allowedAutorotateToPortraitUpsideDown,
                left = PlayerSettings.allowedAutorotateToLandscapeLeft,
                right = PlayerSettings.allowedAutorotateToLandscapeRight
            };

            public static void SetFlat()
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = true;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
            }

            public void Restore()
            {
                PlayerSettings.allowedAutorotateToPortrait = portrait;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = portraitDown;
                PlayerSettings.allowedAutorotateToLandscapeLeft = left;
                PlayerSettings.allowedAutorotateToLandscapeRight = right;
                PlayerSettings.defaultInterfaceOrientation = defaultOrientation;
            }
        }
    }
}
