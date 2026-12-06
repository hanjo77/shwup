using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HoverRacer.EditorTools.StarterSceneBuilder;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Creates and maintains the content catalog (tracks + bikes for the track selection).
    /// The catalog and the definitions live outside "Generated", because they are yours to edit:
    /// the builders only create them when they are missing and never overwrite them.
    /// </summary>
    public static class ContentTools
    {
        internal const string ContentDir = Root + "/Content";
        internal const string TrackDir = ContentDir + "/Tracks";
        internal const string BikeDir = ContentDir + "/Bikes";
        internal const string ResourcesDir = Root + "/Resources";
        internal const string CatalogPath = ResourcesDir + "/" + ContentCatalog.ResourcePath + ".asset";

        const int PreviewWidth = 512, PreviewHeight = 288; // 16:9

        /// <summary>Loads the catalog, or creates it with the starter track and the default bike.</summary>
        internal static ContentCatalog GetOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(CatalogPath);
            if (catalog != null) return catalog;

            EnsureFolder(ResourcesDir);
            catalog = ScriptableObject.CreateInstance<ContentCatalog>();

            TrackDefinition starter = GetOrCreateTrack(Path.GetFileNameWithoutExtension(ScenePath));
            if (string.IsNullOrEmpty(starter.nameKey))
            {
                starter.id = "starter";
                starter.displayName = "Starter Track";
                starter.nameKey = "track.starter.name";
                starter.descriptionKey = "track.starter.desc";
                EditorUtility.SetDirty(starter);
            }
            catalog.tracks.Add(starter);

            EnsureFolder(BikeDir);
            string bikePath = BikeDir + "/Prototype.asset";
            var bike = AssetDatabase.LoadAssetAtPath<BikeDefinition>(bikePath);
            if (bike == null)
            {
                bike = ScriptableObject.CreateInstance<BikeDefinition>();
                bike.id = "prototype";
                bike.displayName = "Prototype";
                bike.nameKey = "bike.default.name";
                bike.profile = GetOrCreateProfile();
                // modelPrefab stays empty: the race scene keeps its placeholder model
                AssetDatabase.CreateAsset(bike, bikePath);
            }
            catalog.bikes.Add(bike);

            AssetDatabase.CreateAsset(catalog, CatalogPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[HoverRacer] Content catalog created: " + CatalogPath);
            return catalog;
        }

        /// <summary>Track Definition for a scene (Content/Tracks/&lt;scene&gt;.asset), created if missing.</summary>
        internal static TrackDefinition GetOrCreateTrack(string sceneName)
        {
            EnsureFolder(TrackDir);
            string path = TrackDir + "/" + sceneName + ".asset";
            var track = AssetDatabase.LoadAssetAtPath<TrackDefinition>(path);
            if (track != null) return track;
            track = ScriptableObject.CreateInstance<TrackDefinition>();
            track.displayName = ObjectNames.NicifyVariableName(sceneName);
            track.sceneName = sceneName;
            AssetDatabase.CreateAsset(track, path);
            return track;
        }

        /// <summary>
        /// Turns the open scene into a selectable track in one click: Track Definition (created or updated),
        /// a preview picture from the current Scene view, build list entry and catalog entry.
        /// Run it again after moving the Scene view to take a new preview picture.
        /// </summary>
        [MenuItem("HoverRacer/Register Open Scene as Track", priority = 30)]
        public static void RegisterOpenSceneAsTrack()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                EditorUtility.DisplayDialog("HoverRacer", "Please save the scene first.", "OK");
                return;
            }
            if (scene.path == MenuSceneBuilder.MenuScenePath)
            {
                EditorUtility.DisplayDialog("HoverRacer", "This is the menu scene. Open a track scene (e.g. a copy of StarterTrack) first.", "OK");
                return;
            }
            if (Object.FindFirstObjectByType<RaceManager>() == null &&
                !EditorUtility.DisplayDialog("HoverRacer", "This scene has no RaceManager, so laps and the finish won't work. Register it anyway?", "Register", "Cancel"))
                return;
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);

            ContentCatalog catalog = GetOrCreateCatalog();
            TrackDefinition track = GetOrCreateTrack(scene.name);
            track.sceneName = scene.name;

            Texture2D preview = CapturePreview(TrackDir + "/" + scene.name + "_Preview.png");
            if (preview != null) track.preview = preview;
            TrackGenerator generator = Object.FindFirstObjectByType<TrackGenerator>();
            if (generator != null) TrackModelBaker.Bake(track, generator); // shape for the spinning model in the menu
            EditorUtility.SetDirty(track);

            if (!catalog.tracks.Contains(track))
            {
                catalog.tracks.Add(track);
                EditorUtility.SetDirty(catalog);
            }
            AddSceneToBuildSettings(scene.path, false);
            AssetDatabase.SaveAssets();
            Selection.activeObject = track;
            Debug.Log($"[HoverRacer] '{scene.name}' is now in the track menu. Name, description and laps: see the selected Track Definition.");
        }

        /// <summary>Renders the Scene view (what you currently look at) into a PNG and imports it as a texture.</summary>
        static Texture2D CapturePreview(string path)
        {
            SceneView view = SceneView.lastActiveSceneView;
            Camera cam = view != null ? view.camera : null;
            if (cam == null)
            {
                Debug.LogWarning("[HoverRacer] No Scene view open - no preview picture taken. Assign one by hand in the Track Definition.");
                return null;
            }
            return CapturePreview(cam, path);
        }

        /// <summary>Renders <paramref name="cam"/> into a 16:9 PNG at <paramref name="path"/> and imports it as a texture.</summary>
        internal static Texture2D CapturePreview(Camera cam, string path)
        {

            var rt = RenderTexture.GetTemporary(PreviewWidth, PreviewHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previousTarget = cam.targetTexture, previousActive = RenderTexture.active;
            var tex = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, PreviewWidth, PreviewHeight), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        [MenuItem("HoverRacer/Open Content Catalog", priority = 31)]
        public static void SelectCatalog()
        {
            Selection.activeObject = GetOrCreateCatalog();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }
    }
}
