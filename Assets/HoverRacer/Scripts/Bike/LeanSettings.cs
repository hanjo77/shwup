using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The player's own lean steering setup (VR / desktop), changed in Options > Controls and stored in PlayerPrefs.
    /// Bodies differ, so every player can tune how far to lean, how big the dead zone is and how much head tilt counts.
    ///
    /// Lean and head tilt are given as real sizes (cm, degrees for full steering) and add up, like the angles of the
    /// phone's tilt and head steering. Until the player changes a value, the one tuned on <see cref="BikeInput"/> in the
    /// scene counts (<see cref="ResetToDefaults"/> brings that back).
    /// </summary>
    public static class LeanSettings
    {
        const string Prefix = "HoverRacer.Lean.";

        public const int MinLeanCm = 5, MaxLeanCm = 80, LeanCmStep = 1;
        public const int MinHeadRoll = 10, MaxHeadRoll = 90, HeadRollStep = 5;
        public const int MaxDeadzone = 30, DeadzoneStep = 2;

        /// <summary>
        /// Sideways lean of the head (cm) for full steering, or 0 = leaning off;
        /// <paramref name="sceneDefault"/> until the player sets one. Head tilt adds to it.
        /// </summary>
        public static int LeanCm(int sceneDefault) => ClampLean(PlayerPrefs.GetInt(Prefix + "LeanCm", sceneDefault));

        public static void SetLeanCm(int value) => SetInt("LeanCm", ClampLean(value));

        /// <summary>Head tilt (degrees) for full steering, or 0 = head tilt off; adds to the lean.</summary>
        public static int HeadRollDegrees(int sceneDefault) => ClampRoll(PlayerPrefs.GetInt(Prefix + "HeadRoll", sceneDefault));

        public static void SetHeadRollDegrees(int value) => SetInt("HeadRoll", ClampRoll(value));

        /// <summary>Stepping below the smallest value switches it off (0); stepping up from 0 starts at the smallest value.</summary>
        public static int Step(int value, int direction, int min, int max, int step)
        {
            if (value <= 0) return direction > 0 ? min : 0;
            int next = value + direction * step;
            return next < min ? 0 : Mathf.Min(max, next);
        }

        static int ClampLean(int v) => v <= 0 ? 0 : Mathf.Clamp(v, MinLeanCm, MaxLeanCm);
        static int ClampRoll(int v) => v <= 0 ? 0 : Mathf.Clamp(v, MinHeadRoll, MaxHeadRoll);

        /// <summary>Dead zone in percent of full steering; <paramref name="sceneDefault"/> (0..1) until the player sets one.</summary>
        public static int DeadzonePercent(float sceneDefault) =>
            Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Deadzone", Mathf.RoundToInt(sceneDefault * 100f)), 0, MaxDeadzone);

        public static void SetDeadzonePercent(int value) => SetInt("Deadzone", Mathf.Clamp(value, 0, MaxDeadzone));

        /// <summary>Steering mode chosen by the player, or <paramref name="sceneDefault"/> until one is chosen.</summary>
        public static SteeringMode Mode(SteeringMode sceneDefault) =>
            (SteeringMode)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Mode", (int)sceneDefault), 0, 2);

        public static void SetMode(SteeringMode mode) => SetInt("Mode", (int)mode);

        /// <summary>Forgets the player's lean setup: the scene values count again.</summary>
        public static void ResetToDefaults()
        {
            foreach (string key in new[] { "LeanCm", "HeadRoll", "Deadzone", "Mode" }) PlayerPrefs.DeleteKey(Prefix + key);
            PlayerPrefs.Save();
        }

        static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
