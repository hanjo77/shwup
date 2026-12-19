using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// <summary>
    /// The online session from the ONLINE button on the title page until the player leaves: one connection for the
    /// lobby (main menu) and every race (track scenes) in between. It keeps the own <see cref="PlayerRecord"/>, offers
    /// the lobby actions (change track or laps, READY, bike) and runs the round logic:
    /// <list type="number">
    /// <item>Everybody in the session is in the lobby and READY for the same settings: the session host starts a new round.</item>
    /// <item>Every ready player joins that round and loads the track.</item>
    /// <item>The round's first player (the "race starter") sets "Go!" once everybody has loaded (<see cref="OnlineRaceSync"/>).</item>
    /// <item>After the finish: result screen, then LOBBY (same people, new settings) or LEAVE.</item>
    /// </list>
    /// All decisions come from the records (<see cref="OnlineLobbyRules"/>), so a new session host can take over any time.
    /// A hidden DontDestroyOnLoad object ticks the transport every frame.
    /// </summary>
    public static class OnlineSession
    {
        static IOnlineTransport transport;
        static PlayerRecord own;
        static bool ownDirty;
        static float loadStartedAt = -1f;

        static readonly List<OnlinePeer> peers = new List<OnlinePeer>();
        static readonly List<PlayerRecord> records = new List<PlayerRecord>();

        /// <summary>True from <see cref="Join"/> until <see cref="Leave"/>.</summary>
        public static bool Active => transport != null;
        public static OnlineStatus Status => transport != null ? transport.Status : OnlineStatus.Offline;
        public static bool Connected => Status == OnlineStatus.Connected;
        public static int LocalId => transport != null ? transport.LocalId : -1;
        public static float NetworkTime => transport != null ? transport.NetworkTime : 0f;
        public static IOnlineTransport Transport => transport;

        /// <summary>The own record as last written.</summary>
        public static PlayerRecord Own => own;
        /// <summary>Every other player (records and bike states), refreshed every frame.</summary>
        public static IReadOnlyList<OnlinePeer> Peers => peers;
        /// <summary>Every player's record, the own one included, sorted by id (= the same order on every device).</summary>
        public static IReadOnlyList<PlayerRecord> Records => records;

        /// <summary>The race settings everybody sees right now (newest change wins).</summary>
        public static OnlineLobbyRules.Settings Settings
        {
            get
            {
                OnlineLobbyRules.Settings s = OnlineLobbyRules.Current(records);
                if (records.Count == 0) s = new OnlineLobbyRules.Settings { trackIndex = own.trackIndex, laps = own.laps, stamp = own.settingsStamp };
                return s;
            }
        }

        /// <summary>True while the own READY counts for the current settings.</summary>
        public static bool IsReady => OnlineLobbyRules.IsReady(own, Settings.stamp);

        /// <summary>True while the player takes part in a race round (loading, racing or looking at the results).</summary>
        public static bool InRace => Active && own.phase != OnlinePhase.Lobby && own.round > 0;

        /// <summary>The settings of the round the player races in (track and laps were fixed when it started).</summary>
        public static int RaceLaps { get; private set; }
        public static int RaceTrackIndex { get; private set; }

        static RaceProfile Profile => RaceProfile.Central;

        // ======================================================================== Session

        /// <summary>Connects (ONLINE button). The lobby starts with the own choice of track and laps.</summary>
        public static void Join()
        {
            if (transport != null) return;
            transport = OnlineTransport.Create();
            if (transport == null) return;
            own = new PlayerRecord
            {
                name = PlayerName.Current,
                bikeIndex = RaceSelection.BikeIndex,
                phase = OnlinePhase.Lobby,
                trackIndex = RaceSelection.TrackIndex,
                laps = RaceSettings.Laps,
                goTime = -1f,
            };
            ownDirty = true;
            records.Clear();
            peers.Clear();
            OnlineSessionTicker.Ensure();
            transport.Connect(Profile.onlineMaxPlayers);
        }

        /// <summary>Leaves the session (LEAVE, back to the title page). Safe to call when not connected.</summary>
        public static void Leave()
        {
            if (transport == null) return;
            transport.Disconnect();
            transport = null;
            records.Clear();
            peers.Clear();
            OnlineSessionTicker.Remove();
        }

        /// <summary>Called every frame by the ticker.</summary>
        internal static void Tick()
        {
            if (transport == null) return;
            transport.Tick();
            if (transport.Status != OnlineStatus.Connected) return;

            transport.GetPeers(peers);
            own.id = transport.LocalId;
            records.Clear();
            records.Add(own);
            foreach (OnlinePeer p in peers) records.Add(p.record);
            records.Sort((a, b) => a.id.CompareTo(b.id));

            UpdateHost();
            UpdateJoinRound();

            if (ownDirty)
            {
                ownDirty = false;
                transport.WriteLocalRecord(own);
            }
        }

        static void Write()
        {
            ownDirty = true;
            // Also into the list right away, so the menu shows the change in this frame
            for (int i = 0; i < records.Count; i++)
                if (records[i].id == own.id) records[i] = own;
        }

        // ======================================================================== Lobby actions

        /// <summary>Track arrows (-1 / +1): a new choice for everybody, every READY is gone.</summary>
        public static void ChangeTrack(int direction)
        {
            int count = Mathf.Max(1, RaceSelection.TrackCount);
            OnlineLobbyRules.Settings s = Settings;
            ChangeSettings(ContentCatalog.Wrap(s.trackIndex + direction, count), s.laps > 0 ? s.laps : RaceSettings.Laps);
        }

        /// <summary>Laps -/+: a new choice for everybody, every READY is gone.</summary>
        public static void ChangeLaps(int delta)
        {
            OnlineLobbyRules.Settings s = Settings;
            int laps = Mathf.Clamp((s.laps > 0 ? s.laps : RaceSettings.Laps) + delta, RaceSettings.MinLaps, RaceSettings.MaxLaps);
            ChangeSettings(s.trackIndex, laps);
        }

        static void ChangeSettings(int trackIndex, int laps)
        {
            if (!Active || own.phase != OnlinePhase.Lobby) return;
            // Newer than every change so far, even if the clocks disagree a little
            int stamp = Mathf.Max(Mathf.RoundToInt(NetworkTime * 1000f), Settings.stamp + 1);
            own.trackIndex = trackIndex;
            own.laps = laps;
            own.settingsStamp = stamp;
            own.ready = false;
            Write();
        }

        /// <summary>READY on / off (for the settings everybody sees right now).</summary>
        public static void ToggleReady()
        {
            if (!Connected || own.phase != OnlinePhase.Lobby) return;
            bool ready = !IsReady;
            own.ready = ready;
            own.readyStamp = Settings.stamp;
            Write();
        }

        /// <summary>The bike arrows in the lobby: the others see the new bike (READY stays, the bike is everyone's own business).</summary>
        public static void SetBike(int bikeIndex)
        {
            if (!Active) return;
            own.bikeIndex = bikeIndex;
            Write();
        }

        /// <summary>A new name in the options while connected.</summary>
        public static void SetName(string name)
        {
            if (!Active) return;
            own.name = name;
            Write();
        }

        // ======================================================================== Rounds

        /// <summary>Session host: everybody is ready, so a new round begins.</summary>
        static void UpdateHost()
        {
            bool host = transport.IsSessionHost;
            if (own.isHost != host)
            {
                own.isHost = host;
                if (host) own.hostRound = Mathf.Max(own.hostRound, OnlineLobbyRules.NewestRound(records));
                Write();
            }
            if (!host) return;
            if (!OnlineLobbyRules.AllReady(records, Settings.stamp, 2)) return;
            own.hostRound = Mathf.Max(own.hostRound, OnlineLobbyRules.NewestRound(records)) + 1;
            Write();
            Debug.Log($"[HoverRacer] Online: everybody is ready, round {own.hostRound} starts.");
        }

        /// <summary>Ready in the lobby and the host has started a round that is still loading: join it and load the track.</summary>
        static void UpdateJoinRound()
        {
            if (own.phase != OnlinePhase.Lobby || !IsReady) return;
            int round = OnlineLobbyRules.HostRound(records);
            if (round <= own.round) return;
            // Too late for a round that has already started racing (e.g. a newcomer who pressed READY meanwhile)
            if (OnlineLobbyRules.GoTime(records, round) >= 0f) return;
            foreach (PlayerRecord r in records)
                if (r.id != own.id && OnlineLobbyRules.InRound(r, round) && r.phase != OnlinePhase.Loading) return;

            OnlineLobbyRules.Settings s = Settings;
            TrackDefinition track = RaceSelection.Catalog != null && s.trackIndex >= 0 && s.trackIndex < RaceSelection.TrackCount
                ? RaceSelection.Catalog.tracks[s.trackIndex] : null;
            string scene = track != null ? track.sceneName : null;
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"[HoverRacer] Online: track {s.trackIndex} is not in this build. Not ready any more.");
                own.ready = false;
                Write();
                return;
            }

            own.round = round;
            own.phase = OnlinePhase.Loading;
            own.ready = false;
            own.loadedRound = 0;
            own.goRound = 0;
            own.goTime = -1f;
            RaceLaps = s.laps > 0 ? s.laps : RaceSettings.Laps;
            RaceTrackIndex = s.trackIndex;
            Write();
            loadStartedAt = Time.realtimeSinceStartup;
            Debug.Log($"[HoverRacer] Online: joining round {round} on {scene}, {RaceLaps} laps.");
            SceneManager.LoadScene(scene);
        }

        /// <summary>The race scene is ready (<see cref="OnlineRaceSync"/>): the start waits for everybody to say this.</summary>
        public static void MarkLoaded()
        {
            if (!InRace) return;
            own.loadedRound = own.round;
            Write();
        }

        /// <summary>The other players in the own round (racing, loading or at the results).</summary>
        public static void GetRoundPeers(List<OnlinePeer> list)
        {
            list.Clear();
            foreach (OnlinePeer p in peers)
                if (OnlineLobbyRules.InRound(p.record, own.round)) list.Add(p);
        }

        /// <summary>
        /// "Go!" of the own round on the session clock, or negative while it is not set. The race starter sets it once
        /// everybody has loaded (or after <see cref="RaceProfile.onlineWaitSeconds"/>, so a crashed device can't block it).
        /// </summary>
        public static float UpdateGoTime()
        {
            if (!InRace) return -1f;
            float go = OnlineLobbyRules.GoTime(records, own.round);
            if (go >= 0f) return go;
            if (OnlineLobbyRules.StarterOf(records, own.round) != own.id || own.loadedRound != own.round) return -1f;
            bool waitedLongEnough = loadStartedAt >= 0f && Time.realtimeSinceStartup - loadStartedAt > Profile.onlineWaitSeconds;
            if (!OnlineLobbyRules.AllLoaded(records, own.round) && !waitedLongEnough) return -1f;
            own.goRound = own.round;
            own.goTime = NetworkTime + Profile.onlineStartDelay;
            Write();
            return own.goTime;
        }

        /// <summary>"Go!" has come: the race is on.</summary>
        public static void MarkRacing()
        {
            if (!InRace || own.phase == OnlinePhase.Racing) return;
            own.phase = OnlinePhase.Racing;
            Write();
        }

        /// <summary>Crossed the line (or the race ended for us): looking at the results.</summary>
        public static void MarkResults()
        {
            if (!InRace) return;
            own.phase = OnlinePhase.Results;
            Write();
        }

        /// <summary>LOBBY (result screen, pause menu, race cancelled): back to the menu's lobby page, same session.</summary>
        public static void EnterLobby()
        {
            if (!Active) return;
            own.phase = OnlinePhase.Lobby;
            own.ready = false;
            Write();
            MainMenu.OpenOnlineLobbyOnLoad = true;
            string menu = Profile.menuScene;
            if (Application.CanStreamedLevelBeLoaded(menu)) SceneManager.LoadScene(menu);
        }

        /// <summary>LEAVE from a race: out of the session, back to the title page.</summary>
        public static void LeaveToTitle()
        {
            Leave();
            string menu = Profile.menuScene;
            if (Application.CanStreamedLevelBeLoaded(menu)) SceneManager.LoadScene(menu);
        }

        // ======================================================================== Names for the screens

        /// <summary>The player's name as the others chose it ("PILOT" when empty).</summary>
        public static string NameOf(in PlayerRecord r) => string.IsNullOrEmpty(r.name) ? "PILOT" : r.name;

        /// <summary>Name of player <paramref name="id"/>, or "" when they are not (any more) in the session.</summary>
        public static string NameOf(int id)
        {
            foreach (PlayerRecord r in records)
                if (r.id == id) return NameOf(r);
            return "";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            transport = null;
            own = default;
            records.Clear();
            peers.Clear();
        }
    }

    /// <summary>Hidden object that ticks the <see cref="OnlineSession"/> every frame, in every scene.</summary>
    public class OnlineSessionTicker : MonoBehaviour
    {
        static OnlineSessionTicker instance;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("Online Session");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<OnlineSessionTicker>();
        }

        public static void Remove()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        // Early, so the menu and the race read this frame's records
        void Update() => OnlineSession.Tick();

        void OnApplicationQuit() => OnlineSession.Leave();
    }
}
