using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// "HoverRacer/Bake Track Models for Menu": samples the spline of every track in the Content Catalog and stores
    /// its shape in the Track Definition (<see cref="TrackLayout"/>). The menu draws the spinning track model from it
    /// (<see cref="TrackHologram"/>) without loading the track scenes. Run it again after changing a track's spline.
    /// "Register Open Scene as Track" and the "New Tracks" builder bake their track automatically.
    /// </summary>
    public static class TrackModelBaker
    {
        /// <summary>Samples along the track. 240 keeps tight turns round and the asset small.</summary>
        const int Samples = 240;

        [MenuItem("HoverRacer/Bake Track Models for Menu", priority = 32)]
        static void BakeAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ContentCatalog catalog = ContentTools.GetOrCreateCatalog();
            int baked = 0;
            var missing = new List<string>();
            foreach (TrackDefinition def in catalog.tracks)
            {
                if (def == null) continue;
                string path = ScenePath(def.sceneName);
                if (path == null) { missing.Add(def.name); continue; }

                // Open the track scene next to the current one, read the spline, close it again
                Scene scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                TrackGenerator track = FindTrack(scene);
                if (track != null && Bake(def, track)) baked++;
                else missing.Add(def.name);
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[HoverRacer] Baked {baked} track model(s) for the menu." +
                      (missing.Count > 0 ? " No scene or track found for: " + string.Join(", ", missing) : ""));
        }

        /// <summary>Stores the shape of <paramref name="track"/> in <paramref name="def"/>. Returns false when the track has no spline.</summary>
        public static bool Bake(TrackDefinition def, TrackGenerator track)
        {
            if (def == null || track == null || track.Length <= 0f) return false;
            bool closed = track.IsClosed;
            var layout = new TrackLayout
            {
                closed = closed,
                centre = new Vector3[Samples],
                right = new Vector3[Samples],
                up = new Vector3[Samples],
                road = new bool[Samples],
            };
            for (int i = 0; i < Samples; i++)
            {
                float t = closed ? i / (float)Samples : i / (float)(Samples - 1);
                TrackFrame f = track.GetWorldFrame(t);
                layout.centre[i] = f.position;
                layout.right[i] = f.right * (f.width * 0.5f);
                layout.up[i] = f.up;
                layout.road[i] = !track.IsGap(t);
            }
            Undo.RecordObject(def, "Bake Track Model");
            def.layout = layout;
            EditorUtility.SetDirty(def);
            return true;
        }

        static TrackGenerator FindTrack(Scene scene)
        {
            if (!scene.IsValid()) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var track = root.GetComponentInChildren<TrackGenerator>(true);
                if (track != null) return track;
            }
            return null;
        }

        static string ScenePath(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;
            foreach (string guid in AssetDatabase.FindAssets("t:Scene " + sceneName))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName) return path;
            }
            return null;
        }
    }
}
