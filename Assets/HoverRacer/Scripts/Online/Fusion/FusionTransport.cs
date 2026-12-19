#if HOVER_FUSION
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// <see cref="IOnlineTransport"/> on Photon Fusion 2 in Shared Mode: Photon's cloud relays the messages, there is no
    /// server of our own and no host device that everyone depends on. Each player owns ("has state authority over")
    /// their <see cref="FusionBikeState"/>. Matchmaking: players with the same track, league and game version land in
    /// the same session (Fusion joins an open one or opens a new one).
    /// Only compiled when the Fusion SDK is in the project (define HOVER_FUSION, set by the editor script FusionSetup).
    /// </summary>
    public class FusionTransport : IOnlineTransport
    {
        /// <summary>Path of the network prefab under Resources.</summary>
        public const string PrefabPath = "Online/FusionBikeState";
        /// <summary>Raise when the online data changes, so old and new builds never meet in one race.</summary>
        const int ProtocolVersion = 1;

        /// <summary>True when the network prefab exists (made by FusionSetup in the editor).</summary>
        public static bool IsConfigured => Resources.Load<NetworkObject>(PrefabPath) != null;

        NetworkRunner runner;
        Task<StartGameResult> starting;
        FusionBikeState local;
        int bikeIndex;

        public OnlineStatus Status { get; private set; } = OnlineStatus.Offline;
        public string Error { get; private set; } = "";

        public int LocalId => runner != null ? runner.LocalPlayer.PlayerId : -1;
        public bool IsSessionHost => runner != null && runner.IsSharedModeMasterClient;
        public float NetworkTime => runner != null ? runner.SimulationTime : 0f;
        public int PlayerCount => runner != null && runner.SessionInfo != null ? runner.SessionInfo.PlayerCount : 1;

        public float GoTime
        {
            get
            {
                // The host writes "Go!" into its own state; whoever set it, the latest one counts
                float go = -1f;
                foreach (FusionBikeState s in FusionBikeState.All)
                    if (s != null && s.Object != null && s.Object.IsValid && s.GoTime > go) go = s.GoTime;
                return go;
            }
        }

        public float LobbyDeadline
        {
            get
            {
                float deadline = -1f;
                foreach (FusionBikeState s in FusionBikeState.All)
                    if (s != null && s.Object != null && s.Object.IsValid && s.LobbyDeadline > deadline) deadline = s.LobbyDeadline;
                return deadline;
            }
        }

        public bool StartRequested
        {
            get
            {
                foreach (FusionBikeState s in FusionBikeState.All)
                    if (s != null && s.Object != null && s.Object.IsValid && s.StartRequested) return true;
                return false;
            }
        }

        public int Laps
        {
            get
            {
                if (runner == null || !runner.IsRunning) return 0;
                foreach (FusionBikeState s in FusionBikeState.All)
                {
                    if (s == null || s.Object == null || !s.Object.IsValid || !s.IsHost || s.Laps <= 0) continue;
                    // Only the host who is still here (a state handed over after its player left keeps its old flag)
                    foreach (PlayerRef p in runner.ActivePlayers)
                        if (p.PlayerId == s.OwnerId) return s.Laps;
                }
                return 0;
            }
        }

        public void SetLaps(int laps)
        {
            if (local != null && IsSessionHost) local.Laps = laps;
        }

        public void SetLobbyDeadline(float networkTime)
        {
            if (local != null && IsSessionHost) local.LobbyDeadline = networkTime;
        }

        public void RequestStart()
        {
            if (local != null) local.StartRequested = true;
        }

        public void Connect(OnlineMatchRequest request)
        {
            if (runner != null) return;
            bikeIndex = request.bikeIndex;
            var go = new GameObject("Online Runner (Fusion)");
            runner = go.AddComponent<NetworkRunner>();
            runner.ProvideInput = false; // every player moves their own bike, no input is sent around

            var properties = new Dictionary<string, SessionProperty>
            {
                ["track"] = request.trackId ?? "",
                ["league"] = request.leagueId ?? "",
                ["v"] = ProtocolVersion,
            };
            Status = OnlineStatus.Connecting;
            // No session name: Fusion joins a random open session with these properties, or opens a new one
            starting = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionProperties = properties,
                PlayerCount = Mathf.Max(2, request.maxPlayers),
                SceneManager = go.AddComponent<NetworkSceneManagerDefault>(),
            });
        }

        public void Tick()
        {
            if (Status == OnlineStatus.Connecting && starting != null && starting.IsCompleted)
            {
                Task<StartGameResult> done = starting;
                starting = null;
                StartGameResult result = done.IsFaulted || done.IsCanceled ? null : done.Result;
                if (result == null || !result.Ok)
                {
                    Status = OnlineStatus.Failed;
                    Error = result != null ? result.ShutdownReason + " " + result.ErrorMessage : done.Exception?.Message ?? "start failed";
                    return;
                }
                Status = OnlineStatus.Connected;
                SpawnOwnState();
            }
            // The host flag moves with Fusion's "master client" (the next player takes over when the host leaves)
            if (Status == OnlineStatus.Connected && local != null && local.Object != null && local.Object.IsValid)
                local.IsHost = runner.IsSharedModeMasterClient;
            if (Status == OnlineStatus.Connected && (runner == null || !runner.IsRunning))
            {
                Status = OnlineStatus.Failed;
                Error = "connection lost";
            }
        }

        void SpawnOwnState()
        {
            var prefab = Resources.Load<NetworkObject>(PrefabPath);
            NetworkObject obj = runner.Spawn(prefab, Vector3.zero, Quaternion.identity);
            local = obj != null ? obj.GetComponent<FusionBikeState>() : null;
            if (local != null) local.BikeIndex = bikeIndex;
        }

        public void SendLocalState(in BikeNetState state)
        {
            if (local != null && local.Object != null && local.Object.IsValid) local.Write(state);
        }

        public void ScheduleGo(float goNetworkTime)
        {
            if (local == null || !IsSessionHost) return;
            local.GoTime = goNetworkTime;
            if (runner.SessionInfo != null) runner.SessionInfo.IsOpen = false; // nobody joins a race that is starting
        }

        readonly HashSet<int> activeIds = new HashSet<int>();

        public void GetPeers(List<OnlinePeer> peers)
        {
            peers.Clear();
            if (runner == null || !runner.IsRunning) return;
            activeIds.Clear();
            foreach (PlayerRef p in runner.ActivePlayers) activeIds.Add(p.PlayerId);
            int own = LocalId;
            foreach (FusionBikeState s in FusionBikeState.All)
            {
                if (s == null || s.Object == null || !s.Object.IsValid) continue;
                // Skip our own, and states whose player has left (Fusion may hand those to another device)
                if (s.OwnerId == own || !activeIds.Contains(s.OwnerId)) continue;
                peers.Add(new OnlinePeer
                {
                    id = s.OwnerId,
                    bikeIndex = s.BikeIndex,
                    hasState = s.StateTime > 0f,
                    state = s.ToState(),
                });
            }
        }

        public void Disconnect()
        {
            if (runner == null) return;
            NetworkRunner r = runner;
            runner = null;
            local = null;
            Status = OnlineStatus.Offline;
            if (r != null) _ = r.Shutdown(); // also removes the runner's GameObject
        }
    }
}
#endif
