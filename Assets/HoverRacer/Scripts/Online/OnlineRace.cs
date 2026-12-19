namespace HoverRacer
{
    /// <summary>
    /// "Is this race online?" Read by the <see cref="RaceManager"/> when the race scene loads and by the result screen.
    /// True while the player takes part in a round of the <see cref="OnlineSession"/> (the lobby loaded this track).
    /// </summary>
    public static class OnlineRace
    {
        /// <summary>True when the race scene should race other players instead of the AI.</summary>
        public static bool Active => OnlineSession.InRace && !TestDriveMode.Active;
    }
}
