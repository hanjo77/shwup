using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// What one player tells the others about their bike, many times per second.
    /// Plain data without any network library, so the game code does not depend on Photon Fusion
    /// (a later switch to another service only needs a new <see cref="IOnlineTransport"/>).
    /// </summary>
    public struct BikeNetState
    {
        /// <summary>When the owner wrote this state, on the owner's network clock (seconds).</summary>
        public float time;
        public Vector3 position;
        public Quaternion rotation;
        /// <summary>m/s, used to blend smoothly (curves instead of straight lines) and for the engine sound.</summary>
        public Vector3 velocity;
        /// <summary>-1..1, makes the model and the rider lean like on the owner's screen.</summary>
        public float steer;
        /// <summary>Race progress in laps (<see cref="LapTracker.Total"/>), for the race positions.</summary>
        public float progress;
        /// <summary>True once the owner crossed the line after the last lap.</summary>
        public bool finished;
    }

    /// <summary>One other player in the online race, as the transport sees them right now.</summary>
    public struct OnlinePeer
    {
        /// <summary>Stable id of the player in this session (smaller = joined earlier).</summary>
        public int id;
        /// <summary>Index of the bike they chose in the Content Catalog's bike list (-1 = unknown yet).</summary>
        public int bikeIndex;
        /// <summary>False until the first state has arrived.</summary>
        public bool hasState;
        public BikeNetState state;
    }

    /// <summary>Where the start grid places each online player: sorted by id, so every device gets the same order.</summary>
    public static class OnlineGrid
    {
        /// <summary>Grid slot (0 = front) of <paramref name="playerId"/> among all <paramref name="playerIds"/> (own id included).</summary>
        public static int SlotOf(int playerId, System.Collections.Generic.IReadOnlyList<int> playerIds)
        {
            int slot = 0;
            for (int i = 0; i < playerIds.Count; i++)
                if (playerIds[i] < playerId) slot++;
            return slot;
        }
    }
}
