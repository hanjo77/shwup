using UnityEngine;

namespace HoverRacer
{
    /// <summary>Race settings the player changes in the options menu. Stored in PlayerPrefs.</summary>
    public static class RaceSettings
    {
        const string PrefLaps = "HoverRacer.Race.Laps";

        public const int DefaultLaps = 3;
        public const int MinLaps = 1;
        public const int MaxLaps = 20;

        /// <summary>Number of laps per race.</summary>
        public static int Laps
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PrefLaps, DefaultLaps), MinLaps, MaxLaps);
            set
            {
                PlayerPrefs.SetInt(PrefLaps, Mathf.Clamp(value, MinLaps, MaxLaps));
                PlayerPrefs.Save();
            }
        }
    }

    /// <summary>How the race result is judged: "Bravo" or "Pfui", and which line of text goes with it.</summary>
    public static class RaceResult
    {
        /// <summary>
        /// True = celebrate. <paramref name="bravoMaxPosition"/> = worst position that still counts as good;
        /// 0 = automatic: the better half of the field (with 4 bikes: places 1 and 2).
        /// The last place is never celebrated (with two racers the loser gets "Pfui", not "Bravo").
        /// </summary>
        public static bool IsBravo(int position, int racers, int bravoMaxPosition = 0)
        {
            if (racers > 1 && position >= racers) return false;
            int limit = bravoMaxPosition > 0 ? bravoMaxPosition : Mathf.Max(1, racers / 2);
            return position <= limit;
        }

        /// <summary>StringTable key of the line under the big title.</summary>
        /// <summary>StringTable key of the line under the big title. Online races have their own lines (people, not the AI).</summary>
        public static string CommentKey(int position, int racers, bool bravo, bool online = false)
        {
            string prefix = online ? "result.online." : "result.comment.";
            if (position == 1) return prefix + "win";
            if (bravo) return prefix + "good";
            if (position >= racers && racers > 1) return prefix + "last";
            return prefix + "bad";
        }
    }
}
