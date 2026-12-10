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

        /// <summary>Keeps the better of two records: lower place wins, times are kept separately (lower = better, negative = none).</summary>
        public static TrackRecord Best(TrackRecord old, TrackRecord now)
        {
            if (!old.Exists) return now;
            if (!now.Exists) return old;
            return new TrackRecord
            {
                place = Mathf.Min(old.place, now.place),
                raceTime = MinTime(old.raceTime, now.raceTime),
                bestLap = MinTime(old.bestLap, now.bestLap),
            };
        }

        static float MinTime(float a, float b) => a < 0f ? b : b < 0f ? a : Mathf.Min(a, b);

        /// <summary>Index of the next real track after <paramref name="index"/>, or -1 at the end of the list.</summary>
        public static int NextTrack(IList<string> trackIds, int index)
        {
            for (int i = index + 1; i < trackIds.Count; i++) if (trackIds[i] != null) return i;
            return -1;
        }

        /// <summary>
        /// The race that comes after this one: the next track of the same league, or after its last track
        /// the first track of the next league. Returns false after the last track of the last league.
        /// </summary>
        public static bool NextRace(IList<string> trackIds, int leagueIndex, int trackIndex, int leagueCount,
                                    out int nextLeague, out int nextTrack)
        {
            nextLeague = leagueIndex;
            nextTrack = -1;
            if (trackIds == null || trackIndex < 0 || trackIndex >= trackIds.Count) return false;
            nextTrack = NextTrack(trackIds, trackIndex);
            if (nextTrack >= 0) return true;
            nextLeague = leagueIndex + 1;
            nextTrack = NextTrack(trackIds, -1);
            return leagueIndex >= 0 && nextLeague < leagueCount && nextTrack >= 0;
        }

        static int PreviousTrack(IList<string> trackIds, int index)
        {
            for (int i = index - 1; i >= 0; i--) if (trackIds[i] != null) return i;
            return -1;
        }
    }

    /// <summary>The player's best result on one track in one league (shown on the track card).</summary>
    public struct TrackRecord
    {
        /// <summary>Best finish place (1 = won), 0 = never finished.</summary>
        public int place;
        /// <summary>Best total race time in seconds, negative = none.</summary>
        public float raceTime;
        /// <summary>Best single lap in seconds, negative = none.</summary>
        public float bestLap;

        public bool Exists => place > 0;

        public static TrackRecord None => new TrackRecord { place = 0, raceTime = -1f, bestLap = -1f };

        /// <summary>"place|raceTime|bestLap" with invariant numbers (stored in PlayerPrefs).</summary>
        public string Serialize() => string.Join("|", place.ToString(System.Globalization.CultureInfo.InvariantCulture),
            raceTime.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            bestLap.ToString("R", System.Globalization.CultureInfo.InvariantCulture));

        public static TrackRecord Parse(string text)
        {
            TrackRecord r = None;
            if (string.IsNullOrEmpty(text)) return r;
            string[] parts = text.Split('|');
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (parts.Length != 3 ||
                !int.TryParse(parts[0], System.Globalization.NumberStyles.Integer, inv, out r.place) ||
                !float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out r.raceTime) ||
                !float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out r.bestLap))
                return None;
            return r;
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
        public static UnlockResult RecordFinish(LeagueDefinition league, TrackDefinition track, int position,
                                                float raceTime = -1f, float bestLap = -1f)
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

            // Best place and times for the track card, whatever the place
            var now = new TrackRecord { place = position, raceTime = raceTime, bestLap = bestLap };
            PlayerPrefs.SetString(RecordKey(league, track), LeagueRules.Best(Record(league, track), now).Serialize());
            PlayerPrefs.Save();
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

        /// <summary>
        /// Makes the race after this one the menu's choice (next track, or the next league's first track
        /// after the last one), but only when it is open. Returns false and changes nothing otherwise.
        /// </summary>
        public static bool SelectNextRace(LeagueDefinition league, TrackDefinition track)
        {
            if (!TryGetNextRace(league, track, out int nextLeague, out int nextTrack)) return false;
            RaceSelection.LeagueIndex = nextLeague;
            RaceSelection.TrackIndex = nextTrack;
            return true;
        }

        /// <summary>
        /// The race after this one (league and track index in the catalog), but only when it is open.
        /// False after the last track of the last league, for tracks outside the catalog, or when it is still locked.
        /// </summary>
        public static bool TryGetNextRace(LeagueDefinition league, TrackDefinition track, out int nextLeague, out int nextTrack)
        {
            nextLeague = nextTrack = -1;
            if (Catalog == null || league == null || track == null) return false;
            List<string> ids = TrackIds();
            int leagueIndex = Catalog.Leagues.IndexOf(league);
            return LeagueRules.NextRace(ids, leagueIndex, ids.IndexOf(track.Id), Catalog.Leagues.Count, out nextLeague, out nextTrack)
                   && IsTrackUnlocked(nextLeague, nextTrack);
        }

        /// <summary>The player's best result on this track in this league (<see cref="TrackRecord.None"/> when never finished).</summary>
        public static TrackRecord Record(LeagueDefinition league, TrackDefinition track) =>
            league != null && track != null ? TrackRecord.Parse(PlayerPrefs.GetString(RecordKey(league, track), "")) : TrackRecord.None;

        /// <summary>Forgets all progress and best results (editor menu "HoverRacer/Progress/Reset").</summary>
        public static void ResetAll()
        {
            if (Catalog == null) return;
            foreach (LeagueDefinition league in Catalog.Leagues)
            {
                if (league == null) continue;
                PlayerPrefs.DeleteKey(Key(league));
                foreach (TrackDefinition track in Catalog.tracks) if (track != null) PlayerPrefs.DeleteKey(RecordKey(league, track));
            }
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
        static string RecordKey(LeagueDefinition league, TrackDefinition track) => PrefPrefix + league.Id + ".Best." + track.Id;
    }
}
