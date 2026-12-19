#if HOVER_FUSION
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Photon Fusion only: the network object every player spawns once per session. The owner (state authority) writes
    /// the [Networked] values, Fusion copies them to everybody else: the player's <see cref="PlayerRecord"/> (lobby and
    /// race state) and their bike's <see cref="BikeNetState"/>. It carries no model - it is just the mailbox.
    /// It survives scene changes (DontDestroyOnLoad), like the session itself.
    /// The prefab is Resources/Online/FusionBikeState (made by the editor script FusionSetup when Fusion is installed).
    /// </summary>
    public class FusionBikeState : NetworkBehaviour
    {
        /// <summary>Every spawned state in the session (own and others).</summary>
        public static readonly List<FusionBikeState> All = new List<FusionBikeState>();

        // ---- Player record ----
        /// <summary>Player id of the device that spawned it (stays when Fusion hands the object to someone else).</summary>
        [Networked] public int OwnerId { get; set; }
        [Networked] public NetworkString<_16> NetName { get; set; }
        [Networked] public int BikeIndex { get; set; }
        [Networked] public int Phase { get; set; }
        [Networked] public int SettingsStamp { get; set; }
        [Networked] public int TrackIndex { get; set; }
        [Networked] public int Laps { get; set; }
        [Networked] public NetworkBool Ready { get; set; }
        [Networked] public int ReadyStamp { get; set; }
        [Networked] public int Round { get; set; }
        [Networked] public int LoadedRound { get; set; }
        [Networked] public NetworkBool IsHost { get; set; }
        [Networked] public int HostRound { get; set; }
        [Networked] public int GoRound { get; set; }
        [Networked] public float GoTime { get; set; }

        // ---- Bike ----
        [Networked] public float StateTime { get; set; }
        [Networked] public Vector3 Position { get; set; }
        [Networked] public Quaternion Rotation { get; set; }
        [Networked] public Vector3 Velocity { get; set; }
        [Networked] public float Steer { get; set; }
        [Networked] public float Progress { get; set; }
        [Networked] public NetworkBool Finished { get; set; }
        [Networked] public int StateRound { get; set; }

        public override void Spawned()
        {
            All.Add(this);
            // The session lives on in the next scene (lobby <-> race), so must its mailboxes
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
            if (HasStateAuthority)
            {
                OwnerId = Runner.LocalPlayer.PlayerId;
                GoTime = -1f;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
        }

        public PlayerRecord ToRecord() => new PlayerRecord
        {
            id = OwnerId,
            name = NetName.ToString(),
            bikeIndex = BikeIndex,
            phase = (OnlinePhase)Phase,
            settingsStamp = SettingsStamp,
            trackIndex = TrackIndex,
            laps = Laps,
            ready = Ready,
            readyStamp = ReadyStamp,
            round = Round,
            loadedRound = LoadedRound,
            isHost = IsHost,
            hostRound = HostRound,
            goRound = GoRound,
            goTime = GoTime,
        };

        public void WriteRecord(in PlayerRecord r)
        {
            string name = r.name ?? "";
            if (NetName.ToString() != name) NetName = name;
            BikeIndex = r.bikeIndex;
            Phase = (int)r.phase;
            SettingsStamp = r.settingsStamp;
            TrackIndex = r.trackIndex;
            Laps = r.laps;
            Ready = r.ready;
            ReadyStamp = r.readyStamp;
            Round = r.round;
            LoadedRound = r.loadedRound;
            IsHost = r.isHost;
            HostRound = r.hostRound;
            GoRound = r.goRound;
            GoTime = r.goTime;
        }

        public BikeNetState ToState() => new BikeNetState
        {
            time = StateTime,
            position = Position,
            rotation = Rotation,
            velocity = Velocity,
            steer = Steer,
            progress = Progress,
            finished = Finished,
            round = StateRound,
        };

        public void Write(in BikeNetState s)
        {
            StateTime = s.time;
            Position = s.position;
            Rotation = s.rotation;
            Velocity = s.velocity;
            Steer = s.steer;
            Progress = s.progress;
            Finished = s.finished;
            StateRound = s.round;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();
    }
}
#endif
