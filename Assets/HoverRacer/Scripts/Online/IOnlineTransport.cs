using System.Collections.Generic;

namespace HoverRacer
{
    public enum OnlineStatus
    {
        Offline,
        Connecting,
        Connected,
        Failed,
    }

    /// <summary>What the online race asks for when it connects (players with the same request race each other).</summary>
    public struct OnlineMatchRequest
    {
        /// <summary>Only players on the same track (and league) are matched.</summary>
        public string trackId;
        public string leagueId;
        public int maxPlayers;
        /// <summary>Index of the own bike in the Content Catalog (shown to the others).</summary>
        public int bikeIndex;
    }

    /// <summary>
    /// The only door between the game and the network service. <see cref="OnlineRaceSync"/> talks to this interface,
    /// never to Photon directly - moving to another service (e.g. Unity Netcode + Relay) means writing one new class
    /// that implements it, the race code stays the same.
    /// All calls come from the main thread; implementations poll their library in <see cref="Tick"/>.
    /// </summary>
    public interface IOnlineTransport
    {
        OnlineStatus Status { get; }
        /// <summary>Why <see cref="Status"/> is Failed (for the log; the player sees a translated text).</summary>
        string Error { get; }

        /// <summary>Own player id in the session (see <see cref="OnlinePeer.id"/>).</summary>
        int LocalId { get; }
        /// <summary>True on the one device that decides when the race starts (the first in the session; moves on when it leaves).</summary>
        bool IsSessionHost { get; }
        /// <summary>Seconds on the session clock, roughly the same on every device.</summary>
        float NetworkTime { get; }
        /// <summary>Players in the session, own included.</summary>
        int PlayerCount { get; }

        /// <summary>Session-clock time of "Go!", or a negative value while the start is not set yet.</summary>
        float GoTime { get; }
        /// <summary>Session-clock time when the host starts the race by itself (shown as a countdown in the waiting room); negative = not set.</summary>
        float LobbyDeadline { get; }
        /// <summary>True when any player pressed START in the waiting room.</summary>
        bool StartRequested { get; }
        /// <summary>Laps of this race as the session host set them; 0 = not known yet.</summary>
        int Laps { get; }

        /// <summary>Starts connecting and matchmaking (joins an open race with the same request, or opens a new one).</summary>
        void Connect(OnlineMatchRequest request);
        /// <summary>Leaves the session. Safe to call more than once.</summary>
        void Disconnect();
        /// <summary>Called every frame by the race.</summary>
        void Tick();

        /// <summary>The own bike's newest state; the transport sends it at its own rate.</summary>
        void SendLocalState(in BikeNetState state);
        /// <summary>Host only: sets "Go!" for everyone and closes the session to new players.</summary>
        void ScheduleGo(float goNetworkTime);
        /// <summary>Host only: when the race starts by itself if nobody presses START.</summary>
        void SetLobbyDeadline(float networkTime);
        /// <summary>This player pressed START (the host sees it and sets "Go!").</summary>
        void RequestStart();
        /// <summary>Host only: the laps everybody races.</summary>
        void SetLaps(int laps);

        /// <summary>Fills <paramref name="peers"/> with every other player and their latest state.</summary>
        void GetPeers(List<OnlinePeer> peers);
    }

    /// <summary>Which transport the game uses. Without the Photon Fusion SDK in the project there is none (online is hidden).</summary>
    public static class OnlineTransport
    {
        /// <summary>True when an online service is built into the game.</summary>
        public static bool Available
        {
            get
            {
#if HOVER_FUSION
                return FusionTransport.IsConfigured;
#else
                return false;
#endif
            }
        }

        /// <summary>A new, unconnected transport, or null when none is available.</summary>
        public static IOnlineTransport Create()
        {
#if HOVER_FUSION
            return FusionTransport.IsConfigured ? new FusionTransport() : null;
#else
            return null;
#endif
        }
    }
}
