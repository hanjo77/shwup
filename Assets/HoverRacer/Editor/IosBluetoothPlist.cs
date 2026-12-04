#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// iOS build: the cadence sensor plugin (Assets/Plugins/iOS/CadenceBle.mm) uses Bluetooth. iOS stops an app that
    /// touches Bluetooth without a reason text in Info.plist, and the plugin needs the CoreBluetooth framework.
    /// Both are added to the exported Xcode project here, on every iOS build (also with File > Build Profiles).
    /// </summary>
    public static class IosBluetoothPlist
    {
        const string Reason = "SHWUP connects to your Bluetooth cadence sensor so that pedalling drives the bike.";

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSBluetoothAlwaysUsageDescription", Reason);
            plist.WriteToFile(plistPath);

            string projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "CoreBluetooth.framework", false);
            project.WriteToFile(projectPath);
        }
    }
}
#endif
