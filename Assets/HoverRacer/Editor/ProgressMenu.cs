using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Testing helpers for the league progress (stored in PlayerPrefs, so it also survives play mode).
    /// For a permanent "everything open" while testing, tick 'Unlock Everything' in the Content Catalog instead.
    /// </summary>
    public static class ProgressMenu
    {
        [MenuItem("HoverRacer/Progress/Reset League Progress")]
        static void ResetProgress()
        {
            if (!EditorUtility.DisplayDialog("Reset league progress",
                    "Forget which tracks and leagues the player has unlocked?", "Reset", "Cancel")) return;
            LeagueProgress.ResetAll();
            Debug.Log("[HoverRacer] League progress reset: only the first league and its first track are open.");
        }

        [MenuItem("HoverRacer/Progress/Unlock All Leagues and Tracks")]
        static void UnlockAll()
        {
            LeagueProgress.UnlockAll();
            Debug.Log("[HoverRacer] Every league and track is unlocked (as if the player had qualified everywhere).");
        }
    }
}
