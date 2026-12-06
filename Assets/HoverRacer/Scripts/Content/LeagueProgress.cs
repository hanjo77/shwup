using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The unlock rules as plain logic (no PlayerPrefs, no assets), so they can be tested.
    /// Tracks are given as their ids in catalog order; null = an empty slot in the list, which is skipped.
    /// "Qualified" = the ids of the tracks where the player reached the needed place in this league.
    /// </summary>
    public static class LeagueRules
    {
        /// <summary>Did this finish place reach the needed place? (1 = winner)</summary>
        public static bool Qualifies(int position, int unlockPlace) => position >= 1 && position <= Mathf.Max(1, unlockPlace);

        /// <summary>
        /// The first track is always open. Every other track opens once the track before it is qualified.
        /// A track the player has qualified on stays open even if the order in the catalog changes later.
        /// </summary>
        public static bool IsTrackUnlocked(IList<string> trackIds, int index, ICollection<string> qualified)
        {
            if (trackIds == null || index < 0 || index >= trackIds.Count) return false;
            if (trackIds[index] != null && qualified.Contains(trackIds[index])) return true;
            int previous = PreviousTrack(trackIds, index);
            return previous < 0 || qualified.Contains(trackIds[previous]);
        }

        /// <summary>A league is cleared when the player has qualified on every one of its tracks.</summary>
        public static bool IsLeagueCleared(IList<string> trackIds, ICollection<string> qualified)
        {
            if (trackIds == null) return false;
            bool any = false;
            foreach (string id in trackIds)
            {
                if (id == null) continue;
                if (!qualified.Contains(id)) return false;
                any = true;
            }
            return any;
        }

        /// <summary>Index of the next real track after <paramref name="index"/>, or -1 at the end of the list.</summary>
        public static int NextTrack(IList<string> trackIds, int index)
        {
            for (int i = index + 1; i < trackIds.Count; i++) if (trackIds[i] != null) return i;
            return -1;
        }

        static int PreviousTrack(IList<string> trackIds, int index)
        {
            for (int i = index - 1; i >= 0; i--) if (trackIds[i] != null) return i;
            return -1;
        }
    }

    /// <summary>What a finished race unlocked (shown on the result screen).</summary>
    public struct UnlockResult
    {
        /// <summary>The player reached the needed place on this track.</summary>
        public bool qualified;
        /// <summary>Place that was needed (0 = this race does not count for the progress).</summary>
        public int neededPlace;
        /// <summary>Newly opened track of the same league, or null.</summary>
        public TrackDefinition newTrack;
        /// <summary>Newly opened league (after clearing the last track), or null.</summary>
        public LeagueDefinition newLeague;
        /// <summary>This race completed the league for the first time (every track qualified).</summary>
        public bool leagueCleared;
        /// <summary>The player had qualified on this track before (nothing left to unlock here).</summary>
        public bool alreadyQualified;
    }

    /// <summary>
    /// The player's progress: per league, the tracks where they reached the needed place
    /// (stored by track id in PlayerPrefs, so reordering the catalog keeps what was won).
    /// The first league with its first track is always open; clearing a league opens the next one.
    /// Each league has its own progress and starts again at the first track.
    /// </summary>
    public static class LeagueProgress
    {
        const string PrefPrefix = "HoverRacer.League.";
        const char Separator = '\n';

        static ContentCatalog Catalog => RaceSelection.Catalog;

        /// <summary>Ids of the catalog's tracks in menu order (null for empty slots).</summary>
        public static List<string> TrackIds()
        {
            var ids = new List<string>();
            if (Catalog != null) foreach (TrackDefinition t in Catalog.tracks) ids.Add(t != null ? t.Id : null);
            return ids;
        }

        /// <summary>Track ids the player has qualified on in this league.</summary>
        public static HashSet<string> Qualified(LeagueDefinition league)
        {
            var set = new HashSet<string>();
            if (league == null) return set;
            string saved = PlayerPrefs.GetString(Key(league), "");
            foreach (string id in saved.Split(Separator)) if (id.Length > 0) set.Add(id);
            return set;
        }

        static bool Everything => Catalog != null && Catalog.unlockEverything;

        public static bool IsLeagueUnlocked(int leagueIndex)
        {
            if (Everything || leagueIndex <= 0) return true;
            List<LeagueDefinition> leagues = Catalog != null ? Catalog.Leagues : null;
            if (leagues == null || leagueIndex >= leagues.Count) return false;
            return IsLeagueCleared(leagues[leagueIndex - 1]);
        }

        public static bool IsLeagueCleared(LeagueDefinition league) => LeagueRules.IsLeagueCleared(TrackIds(), Qualified(league));

        /// <summary>Can this track be raced in this league? (The league itself must be open too.)</summary>
        public static bool IsTrackUnlocked(int leagueIndex, int trackIndex)
        {
            if (Everything) return true;
            if (!IsLeagueUnlocked(leagueIndex)) return false;
            LeagueDefinition league = LeagueAt(leagueIndex);
            return LeagueRules.IsTrackUnlocked(TrackIds(), trackIndex, Qualified(league));
        }

        /// <summary>The track before <paramref name="trackIndex"/> (the one to qualify on), or null.</summary>
        public static TrackDefinition PreviousTrack(int trackIndex)
        {
            if (Catalog == null) return null;
            for (int i = Mathf.Min(trackIndex, Catalog.tracks.Count) - 1; i >= 0; i--)
                if (Catalog.tracks[i] != null) return Catalog.tracks[i];
            return null;
        }

        /// <summary>
        /// Called by the <see cref="RaceManager"/> when the player crosses the finish line.
        /// Saves the result and tells what it unlocked.
        /// </summary>
        public static UnlockResult RecordFinish(LeagueDefinition league, TrackDefinition track, int position)
        {
            var result = new UnlockResult();
            // Track not in the catalog (e.g. a test scene) or no leagues: no progress, nothing shown
            if (league == null || track == null || Catalog == null)
            {
                Debug.Log($"[HoverRacer] Race result not recorded: league={(league != null ? league.Id : "none")}, " +
                          $"track={(track != null ? track.Id : "not in the Content Catalog")}");
                return result;
            }
            result.neededPlace = league.UnlockPlace(Catalog);
            result.qualified = LeagueRules.Qualifies(position, result.neededPlace);
            List<string> ids = TrackIds();
            HashSet<string> qualified = Qualified(league);
            result.alreadyQualified = qualified.Contains(track.Id);
            Debug.Log($"[HoverRacer] Race result: place {position} on '{track.Id}' in league '{league.Id}' " +
                      $"(needed: {result.neededPlace}, qualified: {result.qualified}, already before: {result.alreadyQualified})");
            if (!result.qualified || result.alreadyQualified) return result; // nothing new
            qualified.Add(track.Id);

            int leagueIndex = Catalog.Leagues.IndexOf(league);
            bool nextLeagueWasOpen = leagueIndex >= 0 && IsLeagueUnlocked(leagueIndex + 1);
            PlayerPrefs.SetString(Key(league), string.Join(Separator.ToString(), qualified));
            PlayerPrefs.Save();
            Debug.Log($"[HoverRacer] Saved progress of league '{league.Id}': {string.Join(", ", qualified)}");

            result.leagueCleared = LeagueRules.IsLeagueCleared(ids, qualified);
            int next = LeagueRules.NextTrack(ids, ids.IndexOf(track.Id));
            if (next >= 0 && !qualified.Contains(ids[next])) result.newTrack = Catalog.tracks[next];
            if (leagueIndex >= 0 && leagueIndex + 1 < Catalog.Leagues.Count && !nextLeagueWasOpen && IsLeagueUnlocked(leagueIndex + 1))
                result.newLeague = Catalog.Leagues[leagueIndex + 1];
            return result;
        }

        /// <summary>Forgets all progress (editor menu "HoverRacer/Progress/Reset").</summary>
        public static void ResetAll()
        {
            if (Catalog == null) return;
            foreach (LeagueDefinition league in Catalog.Leagues) if (league != null) PlayerPrefs.DeleteKey(Key(league));
            PlayerPrefs.Save();
        }

        /// <summary>Marks every track of every league as qualified (editor menu "HoverRacer/Progress/Unlock All").</summary>
        public static void UnlockAll()
        {
            if (Catalog == null) return;
            var ids = new List<string>();
            foreach (string id in TrackIds()) if (id != null) ids.Add(id);
            foreach (LeagueDefinition league in Catalog.Leagues)
                if (league != null) PlayerPrefs.SetString(Key(league), string.Join(Separator.ToString(), ids));
            PlayerPrefs.Save();
        }

        static LeagueDefinition LeagueAt(int index)
        {
            List<LeagueDefinition> leagues = Catalog != null ? Catalog.Leagues : null;
            return leagues != null && index >= 0 && index < leagues.Count ? leagues[index] : null;
        }

        static string Key(LeagueDefinition league) => PrefPrefix + league.Id + ".Qualified";
    }
}
