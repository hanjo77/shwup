using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// HoverRacer > Trophy Profile: opens the values of the spinning result trophy (Resources/TrophyProfile),
    /// or creates the asset with the default values first.
    /// </summary>
    public static class TrophyProfileMenu
    {
        const string NewPath = "Assets/HoverRacer/Resources/TrophyProfile.asset";

        [MenuItem("HoverRacer/Trophy Profile")]
        static void Open()
        {
            TrophyProfile profile = Resources.Load<TrophyProfile>(TrophyProfile.ResourcePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<TrophyProfile>();
                Directory.CreateDirectory(Path.GetDirectoryName(NewPath));
                AssetDatabase.CreateAsset(profile, NewPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[HoverRacer] Created {NewPath}");
            }
            Selection.activeObject = profile;
            EditorGUIUtility.PingObject(profile);
        }
    }
}
