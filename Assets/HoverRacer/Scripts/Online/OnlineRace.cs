namespace HoverRacer
{
    /// <summary>
    /// "Is the next race online?" Set by the menu's ONLINE button, read by the <see cref="RaceManager"/> when the race
    /// scene loads. Stays on for "Race again" (a new online race on the same track), off again with the normal Go button.
    /// </summary>
    public static class OnlineRace
    {
        /// <summary>True when the race scene should connect and race other players instead of the AI.</summary>
        public static bool Requested { get; set; }

        /// <summary>True when an online race was asked for and a network service is built in.</summary>
        public static bool Active => Requested && OnlineTransport.Available && !TestDriveMode.Active;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Requested = false;
    }
}
