using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Player settings for the cadence sensor that are changed in the options menu (not in the Inspector,
    /// because every rider is different): from which cadence the bike starts to push, and at which cadence
    /// it reaches full throttle. Stored in PlayerPrefs.
    /// </summary>
    public static class CadenceSettings
    {
        const string PrefZero = "HoverRacer.Cadence.ZeroThrustRpm";
        const string PrefFull = "HoverRacer.Cadence.FullThrustRpm";

        public const int DefaultZeroThrustRpm = 10;
        public const int DefaultFullThrustRpm = 75;
        /// <summary>How much one press of - / + changes a value.</summary>
        public const int Step = 5;
        public const int MaxZeroThrustRpm = 60;
        public const int MaxFullThrustRpm = 150;
        /// <summary>Full throttle must be at least this far above the start of thrust.</summary>
        public const int MinGap = 10;

        /// <summary>Below this cadence (rpm) pedalling gives no thrust.</summary>
        public static int ZeroThrustRpm
        {
            get => PlayerPrefs.GetInt(PrefZero, DefaultZeroThrustRpm);
            set
            {
                int v = Mathf.Clamp(value, 0, MaxZeroThrustRpm);
                PlayerPrefs.SetInt(PrefZero, v);
                if (FullThrustRpm < v + MinGap) PlayerPrefs.SetInt(PrefFull, v + MinGap); // push the other value along
                PlayerPrefs.Save();
            }
        }

        /// <summary>At this cadence (rpm) and above the bike has full throttle.</summary>
        public static int FullThrustRpm
        {
            get => PlayerPrefs.GetInt(PrefFull, DefaultFullThrustRpm);
            set
            {
                int v = Mathf.Clamp(value, ZeroThrustRpm + MinGap, MaxFullThrustRpm);
                PlayerPrefs.SetInt(PrefFull, v);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Cadence to throttle 0..1. <paramref name="response"/> shapes the curve: top speed grows with the
        /// square root of the throttle (see HoverbikeController drag), so 2 makes the speed roughly
        /// proportional to the cadence.
        /// </summary>
        public static float ToThrottle(float rpm, float zeroRpm, float fullRpm, float response)
        {
            float span = Mathf.Max(1f, fullRpm - zeroRpm);
            float n = Mathf.Clamp01((rpm - zeroRpm) / span);
            return Mathf.Pow(n, response);
        }
    }
}
