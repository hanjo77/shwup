using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Saves and loads the best-lap ghost of each track as a small file in
    /// <c>Application.persistentDataPath/Ghosts/&lt;track id&gt;.ghost</c> (on the Quest: the app's private storage).
    /// </summary>
    public static class GhostStore
    {
        const string PrefShowGhost = "HoverRacer.Race.ShowGhost";

        /// <summary>Show the ghost of the best lap during races. On by default; laps are recorded either way.</summary>
        public static bool ShowGhost
        {
            get => PlayerPrefs.GetInt(PrefShowGhost, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PrefShowGhost, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static string Folder => Path.Combine(Application.persistentDataPath, "Ghosts");

        /// <summary>File path for a track id. Characters that are not allowed in file names become "_".</summary>
        /// <summary>Ghost id of a track in a league ("track@league"); just the track id without a league.</summary>
        public static string IdFor(string trackId, string leagueId) =>
            string.IsNullOrEmpty(leagueId) ? trackId : trackId + "@" + leagueId;

        public static string PathFor(string trackId) => Path.Combine(Folder, SafeFileName(trackId) + ".ghost");

        /// <summary>The saved ghost, or null when there is none or the file is broken.</summary>
        public static GhostData Load(string trackId)
        {
            string path = PathFor(trackId);
            if (!File.Exists(path)) return null;
            try
            {
                return GhostData.FromBytes(File.ReadAllBytes(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Ghost file {path} could not be read and is ignored: {e.Message}");
                return null;
            }
        }

        public static void Save(string trackId, GhostData ghost)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                // Write to a temporary file first, so a crash mid-write never destroys the old best lap
                string path = PathFor(trackId), temp = path + ".tmp";
                File.WriteAllBytes(temp, ghost.ToBytes());
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Ghost for track '{trackId}' could not be saved: {e.Message}");
            }
        }

        public static void Delete(string trackId)
        {
            string path = PathFor(trackId);
            if (File.Exists(path)) File.Delete(path);
        }

        public static string SafeFileName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "track";
            var sb = new StringBuilder(id.Length);
            foreach (char c in id)
                sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            return sb.ToString();
        }
    }
}
