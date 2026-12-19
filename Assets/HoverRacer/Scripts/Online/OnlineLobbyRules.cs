using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Turns the players' records (<see cref="PlayerRecord"/>, own one included) into one shared picture of the lobby.
    /// Nobody "owns" the settings: everybody may change track and laps, the newest change wins. Every device runs these
    /// same rules on the same records, so all of them come to the same answer without asking each other.
    /// No Unity objects: EditMode tests check it.
    /// </summary>
    public static class OnlineLobbyRules
    {
        public struct Settings
        {
            public int trackIndex;
            public int laps;
            /// <summary>Session-clock time (ms) of the change these settings come from (0 = nobody changed anything).</summary>
            public int stamp;
        }

        /// <summary>
        /// The race settings everybody sees: the newest change wins; with equal stamps (e.g. nobody changed anything yet)
        /// the player who joined first.
        /// </summary>
        public static Settings Current(IReadOnlyList<PlayerRecord> all)
        {
            int best = -1;
            for (int i = 0; i < all.Count; i++)
            {
                if (best < 0) { best = i; continue; }
                PlayerRecord r = all[i], b = all[best];
                if (r.settingsStamp > b.settingsStamp || r.settingsStamp == b.settingsStamp && r.id < b.id) best = i;
            }
            if (best < 0) return default;
            return new Settings { trackIndex = all[best].trackIndex, laps = all[best].laps, stamp = all[best].settingsStamp };
        }

        /// <summary>True when the player is in the lobby and pressed READY for exactly these settings.</summary>
        public static bool IsReady(in PlayerRecord r, int settingsStamp) =>
            r.phase == OnlinePhase.Lobby && r.ready && r.readyStamp == settingsStamp;

        /// <summary>
        /// True when at least <paramref name="minPlayers"/> are in the session and every one of them is in the lobby and ready.
        /// (Somebody still looking at the results of the last race keeps the others waiting until they come back or leave.)
        /// </summary>
        public static bool AllReady(IReadOnlyList<PlayerRecord> all, int settingsStamp, int minPlayers)
        {
            if (all.Count < minPlayers) return false;
            for (int i = 0; i < all.Count; i++)
                if (!IsReady(all[i], settingsStamp)) return false;
            return true;
        }

        /// <summary>The newest race round anybody knows of (a new session host carries on counting from here).</summary>
        public static int NewestRound(IReadOnlyList<PlayerRecord> all)
        {
            int round = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].round > round) round = all[i].round;
                if (all[i].isHost && all[i].hostRound > round) round = all[i].hostRound;
            }
            return round;
        }

        /// <summary>The round the session host has started last (0 = none).</summary>
        public static int HostRound(IReadOnlyList<PlayerRecord> all)
        {
            int round = 0;
            for (int i = 0; i < all.Count; i++)
                if (all[i].isHost && all[i].hostRound > round) round = all[i].hostRound;
            return round;
        }

        /// <summary>True for a player who races in <paramref name="round"/> (loading, racing or looking at its results).</summary>
        public static bool InRound(in PlayerRecord r, int round) => round > 0 && r.round == round && r.phase != OnlinePhase.Lobby;

        /// <summary>The race starter of a round: its first player (smallest id). -1 when nobody is in it.</summary>
        public static int StarterOf(IReadOnlyList<PlayerRecord> all, int round)
        {
            int starter = -1;
            for (int i = 0; i < all.Count; i++)
                if (InRound(all[i], round) && (starter < 0 || all[i].id < starter)) starter = all[i].id;
            return starter;
        }

        /// <summary>True when every player of the round has loaded its race scene.</summary>
        public static bool AllLoaded(IReadOnlyList<PlayerRecord> all, int round)
        {
            bool any = false;
            for (int i = 0; i < all.Count; i++)
            {
                if (!InRound(all[i], round)) continue;
                any = true;
                if (all[i].loadedRound != round) return false;
            }
            return any;
        }

        /// <summary>Session-clock time of "Go!" in <paramref name="round"/>, or a negative value while it is not set.</summary>
        public static float GoTime(IReadOnlyList<PlayerRecord> all, int round)
        {
            float go = -1f;
            for (int i = 0; i < all.Count; i++)
                if (all[i].goRound == round && round > 0 && all[i].goTime > go) go = all[i].goTime;
            return go;
        }
    }
}
