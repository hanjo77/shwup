using System.Collections.Generic;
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
        /// <summary>Race round this state belongs to (the last state of the previous race stays around until the next one is sent).</summary>
        public int round;
    }

    /// <summary>Where a player is right now.</summary>
    public enum OnlinePhase
    {
        /// <summary>In the lobby (main menu, online page).</summary>
        Lobby = 0,
        /// <summary>Loading the race scene, or on the grid waiting for "Go!".</summary>
        Loading = 1,
        /// <summary>Racing.</summary>
        Racing = 2,
        /// <summary>Crossed the line, looking at the result screen.</summary>
        Results = 3,
    }

    /// <summary>
    /// Everything one player tells the others about the lobby and the race (besides the bike itself).
    /// Every player writes only their own record; the rules in <see cref="OnlineLobbyRules"/> turn all records into
    /// one shared picture (chosen track, who is ready, when the race starts) that comes out the same on every device.
    /// </summary>
    public struct PlayerRecord
    {
        /// <summary>Player id in the session (smaller = joined earlier).</summary>
        public int id;
        public string name;
        /// <summary>Index of the chosen bike in the Content Catalog's bike list.</summary>
        public int bikeIndex;
        public OnlinePhase phase;

        /// <summary>
        /// This player's last change of the race settings: when (session clock in milliseconds - a whole number, so it
        /// arrives exactly the same on every device and can be compared with ==), and what. 0 = never changed.
        /// </summary>
        public int settingsStamp;
        public int trackIndex;
        public int laps;

        /// <summary>Pressed READY for the settings with this stamp (a change by anybody makes the stamp newer: not ready any more).</summary>
        public bool ready;
        public int readyStamp;

        /// <summary>Race round this player takes part in (0 = none yet).</summary>
        public int round;
        /// <summary>Round whose race scene this player has loaded (the start waits for everybody).</summary>
        public int loadedRound;

        /// <summary>True on the session host: it starts a new race round when everybody in the lobby is ready.</summary>
        public bool isHost;
        /// <summary>Session host: the newest race round it started.</summary>
        public int hostRound;

        /// <summary>Race starter (the first player of a round): "Go!" of round <see cref="goRound"/> on the session clock; negative = not set.</summary>
        public int goRound;
        public float goTime;
    }

    /// <summary>One other player in the session, as the transport sees them right now.</summary>
    public struct OnlinePeer
    {
        public PlayerRecord record;
        /// <summary>False until the first bike state has arrived.</summary>
        public bool hasState;
        public BikeNetState state;

        public int id => record.id;
        public int bikeIndex => record.bikeIndex;
    }

    /// <summary>Where the start grid places each online player: sorted by id, so every device gets the same order.</summary>
    public static class OnlineGrid
    {
        /// <summary>Grid slot (0 = front) of <paramref name="playerId"/> among all <paramref name="playerIds"/> (own id included).</summary>
        public static int SlotOf(int playerId, IReadOnlyList<int> playerIds)
        {
            int slot = 0;
            for (int i = 0; i < playerIds.Count; i++)
                if (playerIds[i] < playerId) slot++;
            return slot;
        }
    }
}
