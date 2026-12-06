using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Saves the built-in Spark / Bolt / Nova leagues as editable assets and lists them in the Content Catalog,
    /// so their AI and speed values can be tuned in the Inspector. Ids stay spark / bolt / nova, so the saved
    /// progress, best results and ghosts are kept.
    /// </summary>
    public static class LeagueAssetsMenu
    {
        const string Folder = "Assets/HoverRacer/Content/Leagues";

        [MenuItem("HoverRacer/Progress/Create Editable League Assets")]
        static void CreateLeagueAssets()
        {
            ContentCatalog catalog = ContentTools.GetOrCreateCatalog();
            if (catalog.leagues.Exists(l => l != null) &&
                !EditorUtility.DisplayDialog("League assets", "The Content Catalog already lists leagues. Replace the list with " +
                                             "Spark / Bolt / Nova assets (existing assets with these names are kept)?", "Replace", "Cancel"))
                return;

            Directory.CreateDirectory(Folder);
            catalog.leagues.Clear();
            foreach (LeagueDefinition built in LeagueDefinition.CreateDefaults())
            {
                string path = $"{Folder}/{built.Id}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<LeagueDefinition>(path);
                if (asset == null)
                {
                    built.hideFlags = HideFlags.None; // the in-memory defaults are DontSave
                    AssetDatabase.CreateAsset(built, path);
                    asset = built;
                }
                else Object.DestroyImmediate(built);
                catalog.leagues.Add(asset);
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Selection.activeObject = catalog;
            Debug.Log($"[HoverRacer] Leagues saved in {Folder} and listed in the Content Catalog (easy to hard).");
        }
    }
}
