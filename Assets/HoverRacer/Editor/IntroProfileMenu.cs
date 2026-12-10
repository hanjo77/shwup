using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// HoverRacer > Intro Profile: opens the central intro flyover values (Resources/IntroProfile), creating them first if needed.
    /// HoverRacer > Intro Profile Override for Open Track: gives the open track its own copy, set as its TrackDefinition's override.
    /// </summary>
    public static class IntroProfileMenu
    {
        const string CentralPath = "Assets/HoverRacer/Resources/IntroProfile.asset";

        [MenuItem("HoverRacer/Intro Profile")]
        static void OpenCentral() => Show(LoadOrCreateCentral());

        [MenuItem("HoverRacer/Intro Profile Override for Open Track")]
        static void CreateOverride()
        {
            ContentCatalog catalog = Resources.Load<ContentCatalog>(ContentCatalog.ResourcePath);
            TrackDefinition track = catalog != null ? catalog.FindTrackByScene(SceneManager.GetActiveScene().name) : null;
            if (track == null)
            {
                EditorUtility.DisplayDialog("Intro Profile", "The open scene is not a track in the Content Catalog.", "OK");
                return;
            }
            if (track.introOverride != null)
            {
                Show(track.introOverride);
                return;
            }
            IntroProfile copy = Object.Instantiate(LoadOrCreateCentral());
            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(track));
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{track.Id}_Intro.asset");
            AssetDatabase.CreateAsset(copy, path);
            Undo.RecordObject(track, "Intro Override");
            track.introOverride = copy;
            EditorUtility.SetDirty(track);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HoverRacer] Created {path} as the intro override of '{track.Id}'");
            Show(copy);
        }

        static IntroProfile LoadOrCreateCentral()
        {
            IntroProfile profile = Resources.Load<IntroProfile>(IntroProfile.ResourcePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<IntroProfile>();
            Directory.CreateDirectory(Path.GetDirectoryName(CentralPath));
            AssetDatabase.CreateAsset(profile, CentralPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HoverRacer] Created {CentralPath}");
            return profile;
        }

        static void Show(Object asset)
        {
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
