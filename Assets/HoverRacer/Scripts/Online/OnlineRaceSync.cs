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
        OnlineLobbyPanel status;
        RaceProfile profile;
        bool started;
        float failedAt = -1f;
        bool hadOpponents;   // somebody raced with us after the start
        float leaveAt = -1f; // race cancelled: back to the track selection at this time (real seconds)

        /// <summary>Seconds the "race cancelled" message stays before the track selection opens.</summary>
        const float CancelMessageSeconds = 4f;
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
            status = OnlineLobbyPanel.Create(race.bike.transform);
            status.onStart = PressStart;
            status.onLaps = ChangeLaps;
            race.OnlineConfirmPressed += PressStart; // A / Enter
            race.EnableMenuPointers();               // VR: controller lasers for the START button
            if (transport == null)
            {
                RaceAlone();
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
            if (race != null) race.OnlineConfirmPressed -= PressStart;
            transport?.Disconnect();
        }

        /// <summary>No connection: say so for a moment and start the race alone.</summary>
        void RaceAlone()
        {
            status.ShowMessage(Localization.Get("online.failed"));
            failedAt = Time.realtimeSinceStartup;
            race.BeginOnlineCountdown(profile.countdownLeadIn + 2f * profile.countdownStep);
            started = true;
        }

        float othersDoneAt = -1f; // when the last other player crossed the line (real seconds)

        /// <summary>
        /// Everybody else has finished: <see cref="RaceProfile.onlineLastPlaceDelay"/> seconds later the race ends for us
        /// too (last place, the result screen comes up) - nobody has to wait for the last one to drive around.
        /// </summary>
        void UpdateLastPlace()
        {
            if (!started || race.Finished || profile.onlineLastPlaceDelay < 0f || remotes.Count == 0) return;
            foreach (RemoteBikeDriver remote in remotes.Values)
                if (remote == null || !remote.Finished)
                {
                    othersDoneAt = -1f;
                    return;
                }
            if (othersDoneAt < 0f) othersDoneAt = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - othersDoneAt >= profile.onlineLastPlaceDelay) race.FinishNow();
        }

        /// <summary>
        /// Nobody left to race against (all others left, or the connection broke): the bike stops, a message says why,
        /// and after a moment the track selection opens. Not after the own finish - then the result screen is up already.
        /// </summary>
        void CancelRace(string reason)
        {
            if (leaveAt >= 0f || race.Finished) return;
            Debug.Log("[HoverRacer] Online race cancelled: " + reason);
            leaveAt = Time.realtimeSinceStartup + CancelMessageSeconds;
            failedAt = -1f;
            status.ShowMessage(Localization.Get("online.aborted"));
            if (race.input != null) race.StopBike(race.input);
        }

        /// <summary>Host: the -/+ buttons change the laps for everybody.</summary>
        void ChangeLaps(int delta)
        {
            if (started || transport == null || !transport.IsSessionHost) return;
            int current = transport.Laps > 0 ? transport.Laps : race.TotalLaps;
            transport.SetLaps(Mathf.Clamp(current + delta, RaceSettings.MinLaps, RaceSettings.MaxLaps));
        }

        /// <summary>Everybody races the host's laps (the own options would differ from player to player).</summary>
        void UseHostLaps()
        {
            if (transport.Laps > 0) race.lapsOverride = transport.Laps;
        }

        /// <summary>START (button, A / Enter): any player may ask, from two players on; the host then sets "Go!".</summary>
        void PressStart()
        {
            if (started || transport == null || transport.Status != OnlineStatus.Connected || transport.PlayerCount < 2) return;
            transport.RequestStart();
        }

        void OnApplicationQuit()
        {
            transport?.Disconnect();
        }

        void Update()
        {
            if (failedAt >= 0f && Time.realtimeSinceStartup - failedAt > FailedMessageSeconds)
            {
                failedAt = -1f;
                status.Hide();
            }
            if (leaveAt >= 0f && Time.realtimeSinceStartup >= leaveAt)
            {
                leaveAt = -1f;
                race.GoToTrackSelect();
                return;
            }
            if (transport == null) return;
            transport.Tick();

            switch (transport.Status)
            {
                case OnlineStatus.Connecting:
                    status.ShowMessage(Localization.Get("online.connecting"));
                    return;
                case OnlineStatus.Failed:
                case OnlineStatus.Offline:
                    if (!started)
                    {
                        Debug.LogWarning("[HoverRacer] Online race: no connection (" + transport.Error + "). Racing alone.");
                        RaceAlone();
                    }
                    else if (hadOpponents) CancelRace("connection lost: " + transport.Error);
                    return;
            }

            UpdateRemoteBikes();
            UpdateLastPlace();
            if (started && peers.Count > 0) hadOpponents = true;
            if (started && hadOpponents && peers.Count == 0) CancelRace("all other players left");
            if (!started) UpdateLobby();
            SendOwnBike();
        }

        const float FailedMessageSeconds = 4f;

        /// <summary>
        /// Before "Go!" is set: the waiting room shows who is there and when the race starts by itself.
        /// The host sets "Go!" when the time is up, the race is full, or someone pressed START (from two players on).
        /// </summary>
        void UpdateLobby()
        {
            int players = transport.PlayerCount;
            float now = transport.NetworkTime;

            if (transport.IsSessionHost && transport.GoTime < 0f)
            {
                // The wait begins when this device becomes host (a new host after the first one left keeps a set time)
                if (transport.LobbyDeadline < 0f) transport.SetLobbyDeadline(now + profile.onlineWaitSeconds);
                if (transport.Laps <= 0) transport.SetLaps(race.TotalLaps); // the host's own choice to begin with
                bool full = players >= profile.onlineMaxPlayers;
                bool timeUp = transport.LobbyDeadline >= 0f && now >= transport.LobbyDeadline;
                bool pressed = transport.StartRequested && players >= 2;
                if (full || timeUp || pressed) transport.ScheduleGo(now + profile.onlineStartDelay);
            }

            UseHostLaps();
            if (transport.GoTime >= 0f)
            {
                status.Hide(); // from here on the normal countdown takes over
                StartRace();
                return;
            }

            float deadline = transport.LobbyDeadline;
            status.ShowLobby(PlayerLines(), race.TotalLaps, transport.IsSessionHost,
                             deadline >= 0f ? Mathf.Max(0f, deadline - now) : -1f, players >= 2);
        }

        readonly List<string> lines = new List<string>();
        readonly List<int> sortedIds = new List<int>();

        /// <summary>"1  PLAYER 1 (YOU) - AIRBOLT", one line per player, in grid order (same numbers on every device).</summary>
        List<string> PlayerLines()
        {
            sortedIds.Clear();
            sortedIds.Add(transport.LocalId);
            foreach (OnlinePeer peer in peers) sortedIds.Add(peer.id);
            sortedIds.Sort();
            lines.Clear();
            for (int i = 0; i < sortedIds.Count; i++)
            {
                int id = sortedIds[i];
                bool own = id == transport.LocalId;
                int bikeIndex = own ? RaceSelection.BikeIndex : BikeIndexOf(id);
                string line = Localization.Format("online.player", i + 1);
                if (own) line += "  " + Localization.Get("online.you");
                string bikeName = BikeName(bikeIndex);
                if (bikeName.Length > 0) line += "  -  " + bikeName;
                lines.Add(line);
            }
            return lines;
        }

        int BikeIndexOf(int playerId)
        {
            foreach (OnlinePeer peer in peers)
                if (peer.id == playerId) return peer.bikeIndex;
            return -1;
        }

        static string BikeName(int bikeIndex)
        {
            ContentCatalog catalog = RaceSelection.Catalog;
            if (catalog == null || bikeIndex < 0 || bikeIndex >= catalog.bikes.Count || catalog.bikes[bikeIndex] == null) return "";
            return catalog.bikes[bikeIndex].DisplayName.ToUpperInvariant();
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
