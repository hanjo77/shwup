using UnityEngine;

namespace HoverRacer
{
    /// <summary>Comfort settings the player changes in the options menu. Stored in PlayerPrefs.</summary>
    public static class ComfortSettings
    {
        const string PrefCameraShake = "HoverRacer.Comfort.CameraShake";

        /// <summary>
        /// Shake the view a little on hits. Off by default: forced camera motion can make people sick in VR,
        /// so only players who want it ("for the brave") switch it on.
        /// </summary>
        public static bool CameraShake
        {
            get => PlayerPrefs.GetInt(PrefCameraShake, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(PrefCameraShake, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
