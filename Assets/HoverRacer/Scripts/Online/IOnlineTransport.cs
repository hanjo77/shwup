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

    /// <summary>
    /// The only door between the game and the network service. <see cref="OnlineSession"/> talks to this interface,
    /// never to Photon directly - moving to another service (e.g. Unity Netcode + Relay) means writing one new class
    /// that implements it, the rest stays the same.
    /// The transport is deliberately dumb: every player publishes their own <see cref="PlayerRecord"/> and bike state,
    /// and reads everybody else's. All decisions are made from these records (<see cref="OnlineLobbyRules"/>).
    /// It lives across scene changes (lobby in the menu, race in the track scene).
    /// All calls come from the main thread; implementations poll their library in <see cref="Tick"/>.
    /// </summary>
    public interface IOnlineTransport
    {
        OnlineStatus Status { get; }
        /// <summary>Why <see cref="Status"/> is Failed (for the log; the player sees a translated text).</summary>
        string Error { get; }

        /// <summary>Own player id in the session (see <see cref="PlayerRecord.id"/>).</summary>
        int LocalId { get; }
        /// <summary>True on exactly one device in the session (the first one; moves on when it leaves).</summary>
        bool IsSessionHost { get; }
        /// <summary>Seconds on the session clock, roughly the same on every device.</summary>
        float NetworkTime { get; }

        /// <summary>Starts connecting: joins any open session of this game version, or opens a new one.</summary>
        void Connect(int maxPlayers);
        /// <summary>Leaves the session. Safe to call more than once.</summary>
        void Disconnect();
        /// <summary>Called every frame.</summary>
        void Tick();

        /// <summary>The own record (id is filled in by the transport); sent whenever it changes.</summary>
        void WriteLocalRecord(in PlayerRecord record);
        /// <summary>The own bike's newest state; the transport sends it at its own rate.</summary>
        void SendLocalState(in BikeNetState state);
        /// <summary>Fills <paramref name="peers"/> with every other player who is still in the session.</summary>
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
