using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The player's current league, track and bike choice. Stored by id in PlayerPrefs, so it survives restarts
    /// and also works when a race scene is started directly in the editor.
    /// </summary>
    public static class RaceSelection
    {
        const string PrefTrack = "HoverRacer.Selection.Track";
        const string PrefBike = "HoverRacer.Selection.Bike";
        const string PrefLeague = "HoverRacer.Selection.League";

        static ContentCatalog catalog;

        /// <summary>The catalog from Resources (null if it does not exist yet - run 'HoverRacer/Build Menu Scene').</summary>
        public static ContentCatalog Catalog
        {
            get
            {
                if (catalog == null) catalog = Resources.Load<ContentCatalog>(ContentCatalog.ResourcePath);
                return catalog;
            }
        }

        public static int TrackCount => Catalog != null ? Catalog.tracks.Count : 0;
        public static int BikeCount => Catalog != null ? Catalog.bikes.Count : 0;
        public static int LeagueCount => Catalog != null ? Catalog.Leagues.Count : 0;

        /// <summary>Chosen league (AI difficulty). Without a saved choice: the first league.</summary>
        public static int LeagueIndex
        {
            get => Catalog != null ? Catalog.IndexOfLeague(PlayerPrefs.GetString(PrefLeague, "")) : 0;
            set => Save(PrefLeague, LeagueCount > 0 ? Catalog.Leagues[ContentCatalog.Wrap(value, LeagueCount)]?.Id : null);
        }

        /// <summary>Chosen league, or null without a catalog.</summary>
        public static LeagueDefinition League => LeagueCount > 0 ? Catalog.Leagues[LeagueIndex] : null;

        public static int TrackIndex
        {
            get => Catalog != null ? Catalog.IndexOfTrack(PlayerPrefs.GetString(PrefTrack, "")) : 0;
            set => Save(PrefTrack, TrackCount > 0 ? Catalog.tracks[ContentCatalog.Wrap(value, TrackCount)]?.Id : null);
        }

        public static int BikeIndex
        {
            get => Catalog != null ? Catalog.IndexOfBike(PlayerPrefs.GetString(PrefBike, "")) : 0;
            set => Save(PrefBike, BikeCount > 0 ? Catalog.bikes[ContentCatalog.Wrap(value, BikeCount)]?.Id : null);
        }

        /// <summary>Chosen track, or null when the catalog has none.</summary>
        public static TrackDefinition Track => TrackCount > 0 ? Catalog.tracks[TrackIndex] : null;

        /// <summary>Chosen bike, or null when the catalog has none.</summary>
        public static BikeDefinition Bike => BikeCount > 0 ? Catalog.bikes[BikeIndex] : null;

        // Race to preselect when the menu opens next (set after a trophy finish). Kept in memory only, so it works
        // whichever way the player gets back to the menu, and "Race again" can drop it.
        static string pendingLeague, pendingTrack;

        /// <summary>The menu should open on this league and track the next time it loads (see <see cref="ApplyPending"/>).</summary>
        public static void SetPending(int leagueIndex, int trackIndex)
        {
            if (LeagueCount == 0 || TrackCount == 0) return;
            pendingLeague = Catalog.Leagues[ContentCatalog.Wrap(leagueIndex, LeagueCount)]?.Id;
            pendingTrack = Catalog.tracks[ContentCatalog.Wrap(trackIndex, TrackCount)]?.Id;
        }

        public static void ClearPending() => pendingLeague = pendingTrack = null;

        /// <summary>Called by the menu when it opens: makes the pending race the current choice. True when one was applied.</summary>
        public static bool ApplyPending()
        {
            if (pendingLeague == null || pendingTrack == null) return false;
            Save(PrefLeague, pendingLeague);
            Save(PrefTrack, pendingTrack);
            Debug.Log($"[HoverRacer] Menu opens on the next race: league '{pendingLeague}', track '{pendingTrack}'");
            ClearPending();
            return true;
        }

        static void Save(string key, string id)
        {
            if (id == null) return;
            PlayerPrefs.SetString(key, id);
            PlayerPrefs.Save();
        }

        // Static fields survive play mode when "Enter Play Mode Options" skips the domain reload - reset them.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            catalog = null;
            pendingLeague = pendingTrack = null;
        }
    }
}
