using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Runs one online race next to the <see cref="RaceManager"/> (added by it when <see cref="OnlineRace.Active"/>).
    /// The lobby (<see cref="OnlineSession"/>) has already decided who races, on which track and how many laps.
    /// Here: wait on the grid until every racer has loaded the track, start the countdown so that "Go!" falls on the
    /// same moment everywhere, send the own bike and show the others.
    ///
    /// How it works ("shared authority"): every device drives its own bike with the normal physics and tells the
    /// others where it is. Nobody waits for the network to steer - that matters in VR. The other bikes are puppets
    /// (<see cref="RemoteBikeDriver"/>) shown a moment in the past and blended smoothly.
    /// </summary>
    public class OnlineRaceSync : MonoBehaviour
    {
        public RaceManager race;

        OnlineGridPanel status;
        RaceProfile profile;
        bool started;          // "Go!" is set and the countdown runs
        bool racingMarked;     // told the others we are racing (after "Go!")
        bool resultsMarked;    // told the others we are at the results
        bool hadOpponents;     // somebody raced with us after the start
        float leaveAt = -1f;   // race cancelled: back to the lobby (or the title page) at this time (real seconds)
        bool connectionLost;
        bool finishedOpponentLeft; // a player who had crossed the line left the round (back to the lobby)
        float goTime = -1f;
        float sendTimer;
        int round;

        /// <summary>Seconds the "race cancelled" message stays before the lobby opens.</summary>
        const float CancelMessageSeconds = 4f;
        /// <summary>Seconds between two sends of the own bike (the transport may send less often).</summary>
        const float SendInterval = 1f / 30f;

        readonly List<OnlinePeer> peers = new List<OnlinePeer>();
        readonly List<int> playerIds = new List<int>();
        readonly Dictionary<int, RemoteBikeDriver> remotes = new Dictionary<int, RemoteBikeDriver>();
        readonly List<int> gone = new List<int>();

        void Start()
        {
            profile = race.Profile;
            round = OnlineSession.Own.round;
            status = OnlineGridPanel.Create(race.bike.transform);
            OnlineSession.MarkLoaded(); // the start waits until everybody has said this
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
        /// and after a moment the lobby opens (the title page without a connection). Not after the own finish - then the
        /// result screen with its LOBBY / LEAVE buttons is up already.
        /// </summary>
        void CancelRace(string reason, bool lost)
        {
            if (leaveAt >= 0f || race.Finished) return;
            Debug.Log("[HoverRacer] Online race cancelled: " + reason);
            leaveAt = Time.realtimeSinceStartup + CancelMessageSeconds;
            connectionLost = lost;
            status.ShowMessage(Localization.Get(lost ? "online.lost" : "online.aborted"));
            if (race.input != null) race.StopBike(race.input);
        }

        void Update()
        {
            if (leaveAt >= 0f)
            {
                if (Time.realtimeSinceStartup < leaveAt) return;
                leaveAt = -1f;
                if (connectionLost) OnlineSession.LeaveToTitle();
                else OnlineSession.EnterLobby();
                return;
            }

            if (!OnlineSession.Connected)
            {
                CancelRace("connection lost (" + OnlineSession.Status + ")", true);
                return;
            }

            UpdateRemoteBikes();
            if (!started) UpdateGrid();
            else
            {
                if (!racingMarked && OnlineSession.NetworkTime >= goTime)
                {
                    racingMarked = true;
                    OnlineSession.MarkRacing();
                }
                if (race.Finished && !resultsMarked)
                {
                    resultsMarked = true;
                    OnlineSession.MarkResults();
                }
                UpdateLastPlace();
                if (peers.Count > 0) hadOpponents = true;
                if (hadOpponents && peers.Count == 0)
                {
                    // Somebody who finished went back to the lobby already: the race is over for us too (no cancel)
                    if (finishedOpponentLeft) race.FinishNow();
                    else CancelRace("all other players left", false);
                }
                if (!hadOpponents && peers.Count == 0 && OnlineSession.NetworkTime > goTime + 2f)
                    CancelRace("nobody else came to the start", false);
            }
            SendOwnBike();
        }

        /// <summary>On the grid: wait until everybody has loaded, then start the countdown towards the shared "Go!".</summary>
        void UpdateGrid()
        {
            float go = OnlineSession.UpdateGoTime();
            if (go >= 0f)
            {
                status.Hide(); // from here on the normal countdown takes over
                StartRace(go);
                return;
            }
            status.ShowWaiting(Localization.Get("online.loading"), LoadingLines());
        }

        readonly List<string> lines = new List<string>();

        /// <summary>"HANJO - READY" / "MAX - LOADING...", one line per racer of this round.</summary>
        List<string> LoadingLines()
        {
            lines.Clear();
            foreach (PlayerRecord r in OnlineSession.Records)
            {
                if (!OnlineLobbyRules.InRound(r, round)) continue;
                string state = Localization.Get(r.loadedRound == round ? "online.state.grid" : "online.state.loading");
                lines.Add(OnlineSession.NameOf(r) + "  -  " + state);
            }
            return lines;
        }

        /// <summary>"Go!" is set: take the grid slot and start the countdown so that it ends on that moment.</summary>
        void StartRace(float go)
        {
            started = true;
            goTime = go;
            playerIds.Clear();
            foreach (PlayerRecord r in OnlineSession.Records)
                if (OnlineLobbyRules.InRound(r, round)) playerIds.Add(r.id);
            if (!playerIds.Contains(OnlineSession.LocalId)) playerIds.Add(OnlineSession.LocalId);
            int slot = OnlineGrid.SlotOf(OnlineSession.LocalId, playerIds);
            race.PlaceOnlineGrid(slot, playerIds.Count);
            race.BeginOnlineCountdown(go - OnlineSession.NetworkTime);
        }

        /// <summary>A bike for every other racer of this round; their newest states go into each bike's buffer.</summary>
        void UpdateRemoteBikes()
        {
            OnlineSession.GetRoundPeers(peers);
            gone.Clear();
            foreach (int id in remotes.Keys) gone.Add(id);

            foreach (OnlinePeer peer in peers)
            {
                gone.Remove(peer.id);
                // Only states of this race: the last state of the previous one stays until the new race sends
                if (!peer.hasState || peer.state.round != round) continue;
                if (!remotes.TryGetValue(peer.id, out RemoteBikeDriver remote))
                {
                    remote = race.TakeRemoteBike(peer.id, peer.bikeIndex, OnlineSession.NameOf(peer.record));
                    if (remote == null) continue; // no opponent bike left in the scene for this player
                    remotes[peer.id] = remote;
                }
                remote.Receive(peer.state);
            }

            // Players who left (the session or the round): their bikes go away (the race goes on without them)
            foreach (int id in gone)
            {
                if (remotes.TryGetValue(id, out RemoteBikeDriver remote) && remote != null)
                {
                    if (remote.Finished) finishedOpponentLeft = true;
                    race.ReleaseRemoteBike(remote);
                }
                remotes.Remove(id);
            }
        }

        void SendOwnBike()
        {
            sendTimer -= Time.unscaledDeltaTime;
            if (sendTimer > 0f) return;
            sendTimer = SendInterval;
            HoverbikeController bike = race.bike;
            if (bike == null || OnlineSession.Transport == null) return;
            OnlineSession.Transport.SendLocalState(new BikeNetState
            {
                time = OnlineSession.NetworkTime,
                position = bike.transform.position,
                rotation = bike.transform.rotation,
                velocity = bike.TryGetComponent(out Rigidbody rb) ? rb.linearVelocity : Vector3.zero,
                steer = bike.input != null ? bike.input.Steer : 0f,
                progress = race.TotalProgress,
                finished = race.Finished,
                round = round,
            });
        }
    }
}
