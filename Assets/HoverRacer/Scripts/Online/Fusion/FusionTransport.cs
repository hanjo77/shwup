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
    /// their <see cref="FusionBikeState"/>. Matchmaking: any open session of the same game version (track and laps are
    /// chosen together in the lobby afterwards).
    /// The runner lives across scene changes (DontDestroyOnLoad): one session for lobby and races.
    /// Only compiled when the Fusion SDK is in the project (define HOVER_FUSION, set by the editor script FusionSetup).
    /// </summary>
    public class FusionTransport : IOnlineTransport
    {
        /// <summary>Path of the network prefab under Resources.</summary>
        public const string PrefabPath = "Online/FusionBikeState";
        /// <summary>Raise when the online data changes, so old and new builds never meet in one session.</summary>
        const int ProtocolVersion = 2;

        /// <summary>True when the network prefab exists (made by FusionSetup in the editor).</summary>
        public static bool IsConfigured => Resources.Load<NetworkObject>(PrefabPath) != null;

        NetworkRunner runner;
        Task<StartGameResult> starting;
        FusionBikeState local;
        PlayerRecord pendingRecord;
        bool hasPendingRecord;

        public OnlineStatus Status { get; private set; } = OnlineStatus.Offline;
        public string Error { get; private set; } = "";

        public int LocalId => runner != null ? runner.LocalPlayer.PlayerId : -1;
        public bool IsSessionHost => runner != null && runner.IsRunning && runner.IsSharedModeMasterClient;
        public float NetworkTime => runner != null ? runner.SimulationTime : 0f;

        public void Connect(int maxPlayers)
        {
            if (runner != null) return;
            var go = new GameObject("Online Runner (Fusion)");
            Object.DontDestroyOnLoad(go); // one session for the lobby (menu) and the races (track scenes)
            runner = go.AddComponent<NetworkRunner>();
            runner.ProvideInput = false; // every player moves their own bike, no input is sent around

            var properties = new Dictionary<string, SessionProperty> { ["v"] = ProtocolVersion };
            Status = OnlineStatus.Connecting;
            // No session name: Fusion joins a random open session with these properties, or opens a new one
            starting = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionProperties = properties,
                PlayerCount = Mathf.Max(2, maxPlayers),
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
            if (local != null && hasPendingRecord) local.WriteRecord(pendingRecord);
        }

        bool LocalValid => local != null && local.Object != null && local.Object.IsValid;

        public void WriteLocalRecord(in PlayerRecord record)
        {
            pendingRecord = record; // also kept for the moment the own state is spawned
            hasPendingRecord = true;
            if (LocalValid) local.WriteRecord(record);
        }

        public void SendLocalState(in BikeNetState state)
        {
            if (LocalValid) local.Write(state);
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
                    record = s.ToRecord(),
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
            hasPendingRecord = false;
            Status = OnlineStatus.Offline;
            _ = r.Shutdown(); // also removes the runner's GameObject and the spawned states
        }
    }
}
#endif
