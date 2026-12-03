using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Settings of the flat phone builds (see <see cref="MobileFlatBuild"/>): app ids, Apple team, output folder.
    /// Created on first use at Assets/HoverRacer/Editor/MobileFlatBuild.asset.
    /// </summary>
    public class MobileFlatBuildConfig : ScriptableObject
    {
        const string AssetPath = "Assets/HoverRacer/Editor/MobileFlatBuild.asset";

        [Header("Android (flat)")]
        [Tooltip("Package name of the phone version. Different from the Quest one, so both can be installed and listed separately in the stores")]
        public string androidPackageName = "com.Hanjo.SHWUP.flat";
        public string androidApkName = "SHWUP-Flat.apk";

        [Header("iOS")]
        [Tooltip("Bundle identifier - must match the App ID in your Apple developer account (e.g. com.yourname.shwup)")]
        public string iosBundleId = "com.Hanjo.SHWUP";
        [Tooltip("Apple developer Team ID (10 characters, developer.apple.com > Membership). Empty = choose the team in Xcode")]
        public string appleTeamId = "";
        [Tooltip("Shown by iOS when the game asks for the camera (only when head steering is chosen)")]
        [TextArea] public string cameraUsageDescription =
            "SHWUP uses the front camera only to see how you tilt your head for steering. Nothing is recorded or sent.";

        [Header("Output")]
        [Tooltip("Folder for the builds, relative to the project folder (ignored by git)")]
        public string outputFolder = "Builds";
        [Tooltip("Development build: shows the Console log on the device and allows the Profiler")]
        public bool developmentBuild = true;

        public static MobileFlatBuildConfig GetOrCreate()
        {
            var config = AssetDatabase.LoadAssetAtPath<MobileFlatBuildConfig>(AssetPath);
            if (config != null) return config;
            config = CreateInstance<MobileFlatBuildConfig>();
            AssetDatabase.CreateAsset(config, AssetPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        [MenuItem("HoverRacer/Flat Mode/Build Settings")]
        static void Open() => Selection.activeObject = GetOrCreate();
    }
}
