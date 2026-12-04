using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Exports tracks to JSON files (Content/Tracks/&lt;id&gt;.track.json) and imports them back into a scene.
    /// The JSON holds the spline knots, the sections (width, bank, arc, walls), pickup pads, start position and laps
    /// (format: <see cref="TrackData"/>). Scenery stays in the scene - the JSON only describes the road.
    /// </summary>
    public static class TrackJsonTools
    {
        [MenuItem("HoverRacer/Track JSON/Export Open Scene", priority = 50)]
        static void ExportOpenScene()
        {
            string path = Export(EditorSceneManager.GetActiveScene().name);
            if (path == null)
            {
                EditorUtility.DisplayDialog("Track JSON", "The open scene has no track (TrackGenerator).", "OK");
                return;
            }
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
        }

        [MenuItem("HoverRacer/Track JSON/Export All Catalog Tracks", priority = 51)]
        static void ExportAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string current = EditorSceneManager.GetActiveScene().path;
            int count = 0;
            foreach (TrackDefinition track in ContentTools.GetOrCreateCatalog().tracks)
            {
                if (track == null) continue;
                string scenePath = StartGateBuilder.FindScenePath(track.sceneName);
                if (scenePath == null) { Debug.LogWarning($"Scene '{track.sceneName}' not found"); continue; }
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (Export(track.sceneName) != null) count++;
            }
            if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            AssetDatabase.Refresh();
            Debug.Log($"Exported {count} track(s) to {ContentTools.TrackDir}");
        }

        [MenuItem("HoverRacer/Track JSON/Import into Open Scene...", priority = 52)]
        static void Import()
        {
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (track == null)
            {
                EditorUtility.DisplayDialog("Track JSON", "The open scene has no track (TrackGenerator) to load into.", "OK");
                return;
            }
            string file = EditorUtility.OpenFilePanel("Import track", ContentTools.TrackDir, "json");
            if (string.IsNullOrEmpty(file)) return;

            TrackData data;
            try { data = TrackJson.FromJson(File.ReadAllText(file)); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Track JSON", "Could not read the file:\n" + e.Message, "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Track JSON",
                    $"Replace the track in this scene with '{data.name}' ({data.knots.Count} knots, {data.pads.Count} pad rows)?\n" +
                    "Scenery is not changed. Undo is possible.", "Replace", "Cancel")) return;

            var pads = track.GetComponent<PickupPadTrack>();
            var race = Object.FindFirstObjectByType<RaceManager>();
            Undo.RecordObjects(new Object[] { track, track.transform, track.Container }, "Import Track JSON");
            if (pads != null) Undo.RecordObject(pads, "Import Track JSON");
            if (race != null) Undo.RecordObject(race, "Import Track JSON");
            TrackJson.Apply(data, track, pads, race);
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
        }

        /// <summary>Writes the open scene's track to Content/Tracks. Returns the asset path, or null without a track.</summary>
        internal static string Export(string sceneName)
        {
            var track = Object.FindFirstObjectByType<TrackGenerator>();
            if (track == null) return null;
            var race = Object.FindFirstObjectByType<RaceManager>();
            TrackDefinition def = ContentTools.GetOrCreateCatalog().FindTrackByScene(sceneName);

            string id = def != null ? def.Id : sceneName;
            string name = def != null ? def.displayName : sceneName;
            int laps = def != null ? def.laps : 0;
            TrackData data = TrackJson.Capture(track, track.GetComponent<PickupPadTrack>(), race != null ? race.startT : 0f, id, name, laps);

            EnsureFolderOnDisk(ContentTools.TrackDir);
            string path = $"{ContentTools.TrackDir}/{GhostStore.SafeFileName(id)}{TrackJson.Extension}";
            File.WriteAllText(path, TrackJson.ToJson(data));
            Debug.Log($"Exported '{name}' to {path} (hash {TrackJson.ComputeHash(data).Substring(0, 12)}...)");
            return path;
        }

        static void EnsureFolderOnDisk(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
