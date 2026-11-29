#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Adds the Bluetooth permissions the cadence sensor needs to the generated Android manifest.
    /// Unity has no player setting for them, and this way no custom AndroidManifest.xml has to be maintained.
    /// Runs automatically on every Android (Quest) build.
    /// </summary>
    public class AndroidBluetoothManifest : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // 'path' is the unityLibrary module, its manifest is merged into the final app
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath)) return;

            var doc = new XmlDocument();
            doc.Load(manifestPath);
            XmlElement manifest = doc.DocumentElement;
            if (manifest == null) return;

            // Android 12+ (Quest): scan without using the location, and connect
            AddPermission(doc, manifest, "android.permission.BLUETOOTH_SCAN", ("usesPermissionFlags", "neverForLocation"));
            AddPermission(doc, manifest, "android.permission.BLUETOOTH_CONNECT");
            // Android 11 and older
            AddPermission(doc, manifest, "android.permission.BLUETOOTH", ("maxSdkVersion", "30"));
            AddPermission(doc, manifest, "android.permission.BLUETOOTH_ADMIN", ("maxSdkVersion", "30"));
            AddPermission(doc, manifest, "android.permission.ACCESS_FINE_LOCATION", ("maxSdkVersion", "30"));
            AddFeature(doc, manifest, "android.hardware.bluetooth_le");

            doc.Save(manifestPath);
        }

        static void AddPermission(XmlDocument doc, XmlElement manifest, string name, params (string attr, string value)[] extra)
        {
            if (HasEntry(manifest, "uses-permission", name)) return;
            XmlElement e = doc.CreateElement("uses-permission");
            e.SetAttribute("name", AndroidNs, name);
            foreach (var (attr, value) in extra) e.SetAttribute(attr, AndroidNs, value);
            manifest.PrependChild(e);
        }

        static void AddFeature(XmlDocument doc, XmlElement manifest, string name)
        {
            if (HasEntry(manifest, "uses-feature", name)) return;
            XmlElement e = doc.CreateElement("uses-feature");
            e.SetAttribute("name", AndroidNs, name);
            e.SetAttribute("required", AndroidNs, "false"); // the game also runs without Bluetooth
            manifest.PrependChild(e);
        }

        static bool HasEntry(XmlElement manifest, string tag, string name)
        {
            foreach (XmlNode node in manifest.GetElementsByTagName(tag))
            {
                if (node is XmlElement el && el.GetAttribute("name", AndroidNs) == name) return true;
            }
            return false;
        }
    }
}
#endif
