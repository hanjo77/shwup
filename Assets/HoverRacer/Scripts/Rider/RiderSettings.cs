using UnityEngine;

namespace HoverRacer
{
    /// <summary>Rider settings the player changes in the options menu. Stored in PlayerPrefs.</summary>
    public static class RiderSettings
    {
        const string PrefShowBody = "HoverRacer.Rider.ShowPlayerBody";

        /// <summary>Show the player's own body on the bike (arms follow the controllers). Off = an empty seat, like before.</summary>
        public static bool ShowPlayerBody
        {
            get => PlayerPrefs.GetInt(PrefShowBody, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PrefShowBody, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
