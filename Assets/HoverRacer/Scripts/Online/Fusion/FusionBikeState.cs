#if HOVER_FUSION
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Photon Fusion only: the network object every player spawns for their own bike in the online race.
    /// The owner (state authority) writes the [Networked] values, Fusion copies them to everybody else.
    /// It carries no model - the bike in the scene stays where it is, this is just the "mailbox" for its state.
    /// The prefab is Resources/Online/FusionBikeState (made by the editor script FusionSetup when Fusion is installed).
    /// </summary>
    public class FusionBikeState : NetworkBehaviour
    {
        /// <summary>Every spawned state in the session (own and others).</summary>
        public static readonly List<FusionBikeState> All = new List<FusionBikeState>();

        /// <summary>Player id of the device that spawned it (stays when Fusion hands the object to someone else).</summary>
        [Networked] public int OwnerId { get; set; }
        [Networked] public int BikeIndex { get; set; }

        [Networked] public float StateTime { get; set; }
        [Networked] public Vector3 Position { get; set; }
        [Networked] public Quaternion Rotation { get; set; }
        [Networked] public Vector3 Velocity { get; set; }
        [Networked] public float Steer { get; set; }
        [Networked] public float Progress { get; set; }
        [Networked] public NetworkBool Finished { get; set; }

        /// <summary>Session clock time of "Go!" set by the session host on its own state; negative = not set.</summary>
        [Networked] public float GoTime { get; set; }
        /// <summary>Session clock time of the automatic start, set by the session host; negative = not set.</summary>
        [Networked] public float LobbyDeadline { get; set; }
        /// <summary>True while the owner is the session host (its <see cref="Laps"/> count for everybody).</summary>
        [Networked] public NetworkBool IsHost { get; set; }
        /// <summary>Laps of the race, written by the session host.</summary>
        [Networked] public int Laps { get; set; }
        /// <summary>The owner pressed START in the waiting room.</summary>
        [Networked] public NetworkBool StartRequested { get; set; }

        public override void Spawned()
        {
            All.Add(this);
            if (HasStateAuthority)
            {
                OwnerId = Runner.LocalPlayer.PlayerId;
                GoTime = -1f;
                LobbyDeadline = -1f;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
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
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();
    }
}
#endif
