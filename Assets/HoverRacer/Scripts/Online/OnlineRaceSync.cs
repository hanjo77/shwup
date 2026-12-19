using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Runs an online race next to the <see cref="RaceManager"/> (added by it when <see cref="OnlineRace.Active"/>):
    /// connects, waits for players, lets the session host set the start, sends the own bike and shows the others.
    ///
    /// How it works ("shared authority"): every device drives its own bike with the normal physics and tells the
    /// others where it is. Nobody waits for the network to steer - that matters in VR. The other bikes are puppets
    /// (<see cref="RemoteBikeDriver"/>) shown a moment in the past and blended smoothly.
    /// The start: the first player in the session (the "host") waits up to <see cref="RaceProfile.onlineWaitSeconds"/>
    /// for others, then sets a "Go!" time on the shared clock. Every device starts its countdown so that "Go!" falls
    /// on that moment, places its bike on its grid slot (sorted by player id) and the session closes for newcomers.
    /// </summary>
    public class OnlineRaceSync : MonoBehaviour
    {
        public RaceManager race;

        IOnlineTransport transport;
        OnlineStatusPanel status;
        RaceProfile profile;
        float hostWaitStart = -1f;
        bool started;
        float sendTimer;

        readonly List<OnlinePeer> peers = new List<OnlinePeer>();
        readonly List<int> playerIds = new List<int>();
        readonly Dictionary<int, RemoteBikeDriver> remotes = new Dictionary<int, RemoteBikeDriver>();
        readonly List<int> gone = new List<int>();

        /// <summary>Seconds between two sends of the own bike (the transport may send less often).</summary>
        const float SendInterval = 1f / 30f;

        void Start()
        {
            profile = race.Profile;
            transport = OnlineTransport.Create();
            status = OnlineStatusPanel.Create(race.bike.transform);
            if (transport == null)
            {
                status.Show(Localization.Get("online.failed"));
                race.BeginOnlineCountdown(profile.countdownLeadIn + 2f * profile.countdownStep); // race alone against nobody
                started = true;
                return;
            }
            ContentCatalog catalog = RaceSelection.Catalog;
            transport.Connect(new OnlineMatchRequest
            {
                trackId = race.TrackId,
                leagueId = race.League != null ? race.League.Id : "",
                maxPlayers = profile.onlineMaxPlayers,
                bikeIndex = catalog != null ? RaceSelection.BikeIndex : -1,
            });
        }

        void OnDestroy()
        {
            transport?.Disconnect();
        }

        void OnApplicationQuit()
        {
            transport?.Disconnect();
        }

        void Update()
        {
            if (transport == null) return;
            transport.Tick();

            switch (transport.Status)
            {
                case OnlineStatus.Connecting:
                    status.Show(Localization.Get("online.connecting"));
                    return;
                case OnlineStatus.Failed:
                case OnlineStatus.Offline:
                    if (!started)
                    {
                        Debug.LogWarning("[HoverRacer] Online race: no connection (" + transport.Error + "). Racing alone.");
                        status.Show(Localization.Get("online.failed"));
                        race.BeginOnlineCountdown(profile.countdownLeadIn + 2f * profile.countdownStep);
                        started = true;
                    }
                    return;
            }

            UpdateRemoteBikes();
            if (!started) UpdateLobby();
            else status.Show(null);
            SendOwnBike();
        }

        /// <summary>Before "Go!" is set: show who is there; the host decides when to start.</summary>
        void UpdateLobby()
        {
            int players = transport.PlayerCount;
            status.Show(Localization.Format("online.waiting", players, profile.onlineMaxPlayers));

            if (transport.IsSessionHost && transport.GoTime < 0f)
            {
                // The wait begins when this device becomes host (also when the first host left)
                if (hostWaitStart < 0f) hostWaitStart = Time.realtimeSinceStartup;
                bool full = players >= profile.onlineMaxPlayers;
                bool waitedEnough = Time.realtimeSinceStartup - hostWaitStart >= profile.onlineWaitSeconds;
                if (full || waitedEnough) transport.ScheduleGo(transport.NetworkTime + profile.onlineStartDelay);
            }

            if (transport.GoTime >= 0f) StartRace();
        }

        /// <summary>"Go!" is set: take the grid slot and start the countdown so that it ends on that moment.</summary>
        void StartRace()
        {
            started = true;
            playerIds.Clear();
            playerIds.Add(transport.LocalId);
            foreach (OnlinePeer peer in peers) playerIds.Add(peer.id);
            int slot = OnlineGrid.SlotOf(transport.LocalId, playerIds);
            race.PlaceOnlineGrid(slot, playerIds.Count);
            race.BeginOnlineCountdown(transport.GoTime - transport.NetworkTime);
        }

        /// <summary>A bike for every other player; their newest states go into each bike's buffer.</summary>
        void UpdateRemoteBikes()
        {
            transport.GetPeers(peers);
            gone.Clear();
            foreach (int id in remotes.Keys) gone.Add(id);

            foreach (OnlinePeer peer in peers)
            {
                gone.Remove(peer.id);
                if (!peer.hasState) continue;
                if (!remotes.TryGetValue(peer.id, out RemoteBikeDriver remote))
                {
                    remote = race.TakeRemoteBike(peer.id, peer.bikeIndex);
                    if (remote == null) continue; // no opponent bike left in the scene for this player
                    remotes[peer.id] = remote;
                }
                remote.Receive(peer.state);
            }

            // Players who left: their bikes go away (the race goes on without them)
            foreach (int id in gone)
            {
                if (remotes.TryGetValue(id, out RemoteBikeDriver remote) && remote != null) race.ReleaseRemoteBike(remote);
                remotes.Remove(id);
            }
        }

        void SendOwnBike()
        {
            sendTimer -= Time.unscaledDeltaTime;
            if (sendTimer > 0f) return;
            sendTimer = SendInterval;
            HoverbikeController bike = race.bike;
            if (bike == null) return;
            transport.SendLocalState(new BikeNetState
            {
                time = transport.NetworkTime,
                position = bike.transform.position,
                rotation = bike.transform.rotation,
                velocity = bike.TryGetComponent(out Rigidbody rb) ? rb.linearVelocity : Vector3.zero,
                steer = bike.input != null ? bike.input.Steer : 0f,
                progress = race.TotalProgress,
                finished = race.Finished,
            });
        }
    }
}
