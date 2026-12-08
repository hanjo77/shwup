using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The player's own lean steering setup (VR / desktop), changed in Options > Controls and stored in PlayerPrefs.
    /// Bodies differ, so every player can tune how far to lean, how big the dead zone is and how much head tilt counts.
    ///
    /// The values tuned on <see cref="BikeInput"/> in the scenes stay the baseline: sensitivity is a factor on them
    /// (100 % = as tuned), and dead zone, head tilt share and steering mode use the scene's value until the player
    /// changes them (<see cref="ResetToDefaults"/> brings that back).
    /// </summary>
    public static class LeanSettings
    {
        const string Prefix = "HoverRacer.Lean.";

        public const int MinSensitivity = 50, MaxSensitivity = 250, SensitivityStep = 10;
        public const int MaxDeadzone = 30, DeadzoneStep = 2;
        public const int HeadTiltStep = 10;

        /// <summary>Lean sensitivity in percent: 200 % = half the lean distance / head tilt for full steering.</summary>
        public static int SensitivityPercent
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Sensitivity", 100), MinSensitivity, MaxSensitivity);
            set => SetInt("Sensitivity", Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
        }

        /// <summary>Dead zone in percent of full steering; <paramref name="sceneDefault"/> (0..1) until the player sets one.</summary>
        public static int DeadzonePercent(float sceneDefault) =>
            Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Deadzone", Mathf.RoundToInt(sceneDefault * 100f)), 0, MaxDeadzone);

        public static void SetDeadzonePercent(int value) => SetInt("Deadzone", Mathf.Clamp(value, 0, MaxDeadzone));

        /// <summary>Share of head tilt vs. upper body offset in percent (0 = body only, 100 = head tilt only).</summary>
        public static int HeadTiltPercent(float sceneDefault) =>
            Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "HeadTilt", Mathf.RoundToInt(sceneDefault * 100f)), 0, 100);

        public static void SetHeadTiltPercent(int value) => SetInt("HeadTilt", Mathf.Clamp(value, 0, 100));

        /// <summary>Steering mode chosen by the player, or <paramref name="sceneDefault"/> until one is chosen.</summary>
        public static SteeringMode Mode(SteeringMode sceneDefault) =>
            (SteeringMode)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Mode", (int)sceneDefault), 0, 2);

        public static void SetMode(SteeringMode mode) => SetInt("Mode", (int)mode);

        /// <summary>Forgets the player's lean setup: the scene values count again.</summary>
        public static void ResetToDefaults()
        {
            foreach (string key in new[] { "Sensitivity", "Deadzone", "HeadTilt", "Mode" }) PlayerPrefs.DeleteKey(Prefix + key);
            PlayerPrefs.Save();
        }

        static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
