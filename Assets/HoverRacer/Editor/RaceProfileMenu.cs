using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// HoverRacer > Race Profile: opens the central race values (Resources/RaceProfile), creating them first if needed.
    /// HoverRacer > Race Profile Override for Open Track: gives the open track its own copy, set as its TrackDefinition's override.
    /// </summary>
    public static class RaceProfileMenu
    {
        const string CentralPath = "Assets/HoverRacer/Resources/RaceProfile.asset";

        [MenuItem("HoverRacer/Race Profile")]
        static void OpenCentral() => Show(LoadOrCreateCentral());

        [MenuItem("HoverRacer/Race Profile Override for Open Track")]
        static void CreateOverride()
        {
            ContentCatalog catalog = Resources.Load<ContentCatalog>(ContentCatalog.ResourcePath);
            TrackDefinition track = catalog != null ? catalog.FindTrackByScene(SceneManager.GetActiveScene().name) : null;
            if (track == null)
            {
                EditorUtility.DisplayDialog("Race Profile", "The open scene is not a track in the Content Catalog.", "OK");
                return;
            }
            if (track.raceOverride != null)
            {
                Show(track.raceOverride);
                return;
            }
            RaceProfile copy = Object.Instantiate(LoadOrCreateCentral());
            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(track));
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{track.Id}_Race.asset");
            AssetDatabase.CreateAsset(copy, path);
            Undo.RecordObject(track, "Race Override");
            track.raceOverride = copy;
            EditorUtility.SetDirty(track);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HoverRacer] Created {path} as the race override of '{track.Id}'");
            Show(copy);
        }

        static RaceProfile LoadOrCreateCentral()
        {
            RaceProfile profile = Resources.Load<RaceProfile>(RaceProfile.ResourcePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<RaceProfile>();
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
