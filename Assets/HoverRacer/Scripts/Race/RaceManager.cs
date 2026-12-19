using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// <summary>
    /// Simple race loop: start grid, lap counting, lap times, race position, finish + result screen, respawn after a crash.
    /// Progress is measured via the closest point on the spline - no checkpoint triggers needed.
    /// Lap counting itself lives in <see cref="LapTracker"/> (shared with the AI opponents).
    /// </summary>
    [DefaultExecutionOrder(-100)] // places the start grid before the AI drivers start
    public class RaceManager : MonoBehaviour
    {
        public TrackGenerator track;
        public HoverbikeController bike;
        public BikeInput input;
        [Tooltip("Computer opponents (filled in by 'HoverRacer/Add AI Opponents')")]
        public List<AIDriver> opponents = new List<AIDriver>();

        [Tooltip("Shown after the finish; created automatically when empty")]
        public RaceResultScreen resultScreen;

        [Header("This track")]
        [Tooltip("Laps per race. 0 = use the track's Track Definition, or the setting from the options menu (default 4)")]
        [Min(0)] public int lapsOverride = 0;
        [Tooltip("Start position on the track (0..1)")]
        [Range(0f, 1f)] public float startT = 0f;

        // ---- Everything else comes from the Race Profile (central Resources/RaceProfile, or the track's own override).
        //      Same names as the old Inspector fields, so the race code reads them unchanged.
        RaceProfile profile;
        bool testDrive; // test drive: no countdown, energy, extras or ghost, whatever the profile says
        bool online;    // online race (OnlineRaceSync): other players instead of the AI, no extras, no ghost
        bool waitingForOnlinePlayers; // online: on the grid until the session host has set "Go!"

        /// <summary>The race values in use: the track's override, else the central profile.</summary>
        public RaceProfile Profile
        {
            get
            {
                if (profile != null) return profile;
                ContentCatalog catalog = RaceSelection.Catalog;
                profile = RaceProfile.For(catalog != null ? catalog.FindTrackByScene(gameObject.scene.name) : null);
                return profile;
            }
        }

        public float restartLockTime => Profile.restartLockTime;
        public float gridRowSpacing => Profile.gridRowSpacing;
        public float gridLaneOffset => Profile.gridLaneOffset;
        public float gridDistanceBeforeLine => Profile.gridDistanceBeforeLine;
        public bool bikeCollisions => Profile.bikeCollisions;
        public bool startCountdown => !testDrive && Profile.startCountdown;
        public float countdownLeadIn => Profile.countdownLeadIn;
        public float countdownStep => Profile.countdownStep;
        public float countdownGoShown => Profile.countdownGoShown;
        public float stopDeceleration => Profile.stopDeceleration;
        public bool winnerHonourLap => Profile.winnerHonourLap;
        public bool honourLapAutopilot => Profile.honourLapAutopilot;
        public float honourLapSpeed => Profile.honourLapSpeed;
        public bool finishedBikesPassThrough => Profile.finishedBikesPassThrough;
        public bool energyEnabled => !testDrive && Profile.energyEnabled;
        public float failureDuration => Profile.failureDuration;
        public float restartEnergy => Profile.restartEnergy;
        public float respawnEnergyCost => Profile.respawnEnergyCost;
        public bool bestLapGhost => !testDrive && !online && Profile.bestLapGhost;
        public bool itemsEnabled => !testDrive && !online && Profile.itemsEnabled;
        public float respawnAirTime => Profile.respawnAirTime;
        public float jumpAirTime => Profile.jumpAirTime;
        public float maxDistanceFromTrack => Profile.maxDistanceFromTrack;
        public float physicsRate => Profile.physicsRate;
        public string menuScene => Profile.menuScene;

        /// <summary>Raised when a new lap starts (after the previous one was completed, not after the finish).</summary>
        public event System.Action LapStarted;
        /// <summary>Raised when the player completes a lap, with its lap time in seconds (also the last lap of the race).</summary>
        public event System.Action<float> LapCompleted;

        /// <summary>Raised when a countdown call begins (Ready, Set, Go). The bikes are released with Go.</summary>
        public event System.Action<CountdownStep> CountdownStepStarted;

        /// <summary>The countdown call to show right now (None before, between races and once "Go" has faded).</summary>
        public CountdownStep CountdownShown => countdown != null ? countdown.Shown : CountdownStep.None;
        /// <summary>Seconds since <see cref="CountdownShown"/> began (for the HUD's pop-in).</summary>
        public float CountdownAge => countdown != null ? countdown.ShownAge : 0f;
        /// <summary>True while the bikes wait on the grid for "Go".</summary>
        public bool HeldAtStart => waitingForOnlinePlayers || countdown != null && countdown.Holding;

        /// <summary>True in an online race (other players instead of the AI, see <see cref="OnlineRaceSync"/>).</summary>
        public bool IsOnline => online;

        /// <summary>Id of this track: the Track Definition's id, or the scene name when it is not in the catalog.</summary>
        public string TrackId => trackDefinition != null ? trackDefinition.Id : gameObject.scene.name;

        public int Lap => laps.Lap;
        /// <summary>Laps needed to finish.</summary>
        public int TotalLaps => lapsOverride > 0 ? lapsOverride : trackDefinition != null ? trackDefinition.Laps : RaceSettings.Laps;
        public bool Finished { get; private set; }
        /// <summary>The player won and is on the honour lap (stops when crossing the line again).</summary>
        public bool OnHonourLap { get; private set; }
        /// <summary>Total race time; stops at the finish.</summary>
        public float RaceTime { get; private set; }
        public float CurrentLapTime { get; private set; }
        public float LastLapTime { get; private set; } = -1f;
        public float BestLapTime { get; private set; } = -1f;
        public float Progress => laps.T;
        /// <summary>Player progress in laps (see <see cref="LapTracker.Total"/>), used for positions and AI catch-up.</summary>
        public float TotalProgress => laps.Total;
        /// <summary>The player started behind the line and hasn't crossed it yet (lap 1 not started).</summary>
        public bool WaitingForStart => laps.WaitingForStart;
        /// <summary>Player's race position (1 = leading).</summary>
        public int Position { get; private set; } = 1;
        /// <summary>Number of bikes in the race including the player.</summary>
        public int RacerCount => 1 + ActiveOpponentCount + remotes.Count;

        readonly LapTracker laps = new LapTracker();
        RaceCountdown countdown; // null = no countdown (switched off, or already over)
        TrackDefinition trackDefinition; // catalog entry of this scene, null when it is not in the track menu

        /// <summary>League chosen in the menu (sets the opponents' driving style), null without a catalog.</summary>
        public LeagueDefinition League { get; private set; }
        readonly List<float> opponentTotals = new List<float>();
        float lastSafeT;
        float sampleTimer;
        int finishedCount;
        float finishedAt;

        int ActiveOpponentCount
        {
            get
            {
                int n = 0;
                foreach (AIDriver ai in opponents) if (ai != null && ai.isActiveAndEnabled) n++;
                return n;
            }
        }

        void Awake()
        {
            if (TestDriveMode.Active) PrepareTestDrive();
            else if (OnlineRace.Active) PrepareOnline();
            // Phone/tablet build: chase camera, touch controls (before the chosen bike and rider are put on)
            if (FlatMode.IsActive) FlatRaceRig.Setup(this);
            // Desktop and phones: the camera looks up into loops and climbs (never in VR)
            if (SlopeLook.Allowed) gameObject.AddComponent<SlopeLook>().race = this;
            Time.fixedDeltaTime = 1f / physicsRate;
            if (energyEnabled) SetUpEnergy();
            if (itemsEnabled) SetUpItems();
            SetUpAudio();
            ContentCatalog catalog = RaceSelection.Catalog;
            if (catalog == null) return; // no catalog: everything stays as built in the scene
            trackDefinition = catalog.FindTrackByScene(gameObject.scene.name);

            // The bike chosen in the menu (model + handling)
            BikeDefinition chosen = RaceSelection.Bike;
            if (chosen != null) chosen.ApplyTo(bike);

            // Opponent bikes from the catalog's "Opponent Bikes" list, in grid order
            for (int i = 0; i < opponents.Count; i++)
            {
                BikeDefinition opponentBike = catalog.OpponentBike(i);
                if (opponentBike != null && opponents[i] != null) opponentBike.ApplyTo(opponents[i].GetComponent<HoverbikeController>());
            }

            // The chosen league scales how the opponents drive and use their extras
            League = online ? null : RaceSelection.League; // online: no league, everybody races the same speed class
            if (League != null)
            {
                foreach (AIDriver ai in opponents) League.ApplyTo(ai);
                // Speed class: every bike gets faster or slower, the player's too (after the chosen bike's profile is on)
                League.ApplySpeedClass(bike);
                foreach (AIDriver ai in opponents) if (ai != null) League.ApplySpeedClass(ai.GetComponent<HoverbikeController>());
            }
        }

        // ======================================================================== Online race (prototype)

        readonly List<AIDriver> remotePool = new List<AIDriver>();   // opponent bikes waiting to become other players
        readonly List<RemoteBikeDriver> remotes = new List<RemoteBikeDriver>();

        /// <summary>
        /// Online race: the AI opponents are switched off and kept as a pool of bikes - each other player who joins
        /// takes one (<see cref="TakeRemoteBike"/>). The scene needs (max players - 1) opponent bikes.
        /// </summary>
        void PrepareOnline()
        {
            online = true;
            if (OnlineSession.RaceLaps > 0) lapsOverride = OnlineSession.RaceLaps; // chosen together in the lobby
            foreach (AIDriver ai in opponents)
            {
                if (ai == null) continue;
                ai.gameObject.SetActive(false);
                remotePool.Add(ai);
            }
            opponents.Clear();
        }

        /// <summary>
        /// Turns one of the pooled opponent bikes into the bike of player <paramref name="playerId"/>: the AI is removed,
        /// the bike they chose is put on, and from now on the network moves it. Null when no bike is left.
        /// </summary>
        public RemoteBikeDriver TakeRemoteBike(int playerId, int bikeIndex, string playerName)
        {
            if (remotePool.Count == 0)
            {
                Debug.LogWarning($"[HoverRacer] Online race: no opponent bike left for player {playerId}. " +
                                 "Add more AI opponents to the scene (HoverRacer/Add AI Opponents) or lower 'Online Max Players'.");
                return null;
            }
            AIDriver ai = remotePool[0];
            remotePool.RemoveAt(0);
            GameObject go = ai.gameObject;
            var controller = go.GetComponent<HoverbikeController>();
            DestroyImmediate(ai); // the AI must never drive this bike, not even for one frame
            go.SetActive(true);

            var remote = go.AddComponent<RemoteBikeDriver>();
            remote.Init(playerId, controller, this, Profile.onlineInterpolationDelay);

            // After Init: the rider of the chosen bike leans with the remote driver's steering
            ContentCatalog catalog = RaceSelection.Catalog;
            BikeDefinition chosen = catalog != null && bikeIndex >= 0 && bikeIndex < catalog.bikes.Count ? catalog.bikes[bikeIndex] : null;
            chosen = DistinctPaint(chosen);
            if (chosen != null) chosen.ApplyTo(controller);
            remotePaints.Add(chosen);
            AddAudio(controller);
            if (Profile.bikeLightsOpponents) BikeLights.AddTo(controller, chosen, Profile);
            if (!Profile.onlineBikeCollisions && bike != null)
                foreach (Collider a in bike.GetComponentsInChildren<Collider>())
                foreach (Collider b in go.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(a, b);
            remotes.Add(remote);
            if (!string.IsNullOrEmpty(playerName))
            {
                Color tagColor = chosen != null ? Color.Lerp(chosen.PaintColor, Color.white, 0.35f) : Color.white;
                NameTag.Create(go.transform, playerName, tagColor, Profile);
            }
            return remote;
        }

        readonly List<BikeDefinition> remotePaints = new List<BikeDefinition>(); // bike definition shown for each remote player

        /// <summary>
        /// Like the AI opponents, every other player should have their own colour on this screen. When
        /// <paramref name="wanted"/> has the paint of the own bike (or of another player's), the same model in a colour
        /// nobody has yet is taken instead (from the catalog's bikes and opponent bikes). Each device picks its own colours,
        /// so another player may look different on their screen. Unchanged when there is no free colour of that model.
        /// </summary>
        BikeDefinition DistinctPaint(BikeDefinition wanted)
        {
            ContentCatalog catalog = RaceSelection.Catalog;
            if (wanted == null || catalog == null) return wanted;
            if (!PaintTaken(wanted)) return wanted;
            foreach (List<BikeDefinition> list in new[] { catalog.opponentBikes, catalog.bikes })
                foreach (BikeDefinition candidate in list)
                    if (candidate != null && candidate.modelPrefab == wanted.modelPrefab && !PaintTaken(candidate))
                        return candidate;
            return wanted;
        }

        /// <summary>True when the own bike or an earlier remote player already shows this paint.</summary>
        bool PaintTaken(BikeDefinition d)
        {
            if (SamePaint(RaceSelection.Bike, d)) return true;
            for (int i = 0; i < remotePaints.Count; i++)
                if (remotes.Count > i && remotes[i] != null && SamePaint(remotePaints[i], d)) return true;
            return false;
        }

        static bool SamePaint(BikeDefinition a, BikeDefinition b) =>
            a != null && b != null && a.paintColor == b.paintColor && a.paintBright == b.paintBright;

        /// <summary>The player left the online race: their bike disappears.</summary>
        public void ReleaseRemoteBike(RemoteBikeDriver remote)
        {
            int index = remotes.IndexOf(remote);
            if (index >= 0 && index < remotePaints.Count) remotePaints.RemoveAt(index); // the colour is free again
            remotes.Remove(remote);
            if (remote != null) remote.gameObject.SetActive(false);
        }

        /// <summary>Online: puts the player's bike onto grid slot <paramref name="slot"/> of <paramref name="count"/>.</summary>
        public void PlaceOnlineGrid(int slot, int count)
        {
            if (track == null || bike == null) return;
            count = Mathf.Max(1, count);
            slot = Mathf.Clamp(slot, 0, count - 1);
            float length = Mathf.Max(1f, track.Length);
            float lane = count > 1 ? gridLaneOffset : 0f;
            RaceStandings.GridSlot(0, count, gridRowSpacing, lane, out float frontAhead, out _);
            RaceStandings.GridSlot(slot, count, gridRowSpacing, lane, out float ahead, out float lateral);
            float t = RaceStandings.GridT(startT, ahead, frontAhead, gridDistanceBeforeLine, length, track.IsClosed);
            PlaceBike(bike, t, lateral);
            laps.Reset(t);
            lastSafeT = t;
        }

        /// <summary>
        /// Online: starts the countdown so that "Go!" comes in <paramref name="secondsUntilGo"/> seconds
        /// (the same moment on every device). No intro flyover - it would make the devices drift apart.
        /// </summary>
        public void BeginOnlineCountdown(float secondsUntilGo)
        {
            waitingForOnlinePlayers = false;
            countdown = new RaceCountdown(Mathf.Max(0f, secondsUntilGo - 2f * countdownStep), countdownStep, countdownGoShown);
            if (SoundProfile.Active.effects.announceTrackAtStart) AnnouncerVoice.SayTrack(trackDefinition);
            CountdownVoice.Preload();
            HoldBikes(true);
            MusicPlayer.DuckTarget = SoundProfile.Active.effects.countdownMusicVolume;
            EngineAudio.DuckTarget = 1f;
        }

        /// <summary>
        /// Test drive (<see cref="TestDriveMode"/>): just the player on the bare track - opponents and pick-up pads switched off,
        /// no energy, no extras, no countdown, no ghost, and the race never finishes.
        /// </summary>
        void PrepareTestDrive()
        {
            testDrive = true; // no countdown, energy, extras or ghost (see the profile properties)
            foreach (AIDriver ai in opponents)
                if (ai != null) ai.gameObject.SetActive(false);
            opponents.Clear();
            // No pick-up pads: PickupPadTrack builds none while itemsEnabled is off
            // (never switch its GameObject off - it is the track itself)
        }

        void Start()
        {
            opponents.RemoveAll(ai => ai == null);
            if (TestDriveMode.Active) TestDriveOverlay.Create(this);
            lastSafeT = startT;
            laps.Reset(startT); // PlaceStartGrid resets it again with the player's grid position
            PlaceStartGrid();
            if (!bikeCollisions) DisableBikeCollisions();
            // Lights in the lamps of each bike's model (the catalog says which model each bike got in Awake)
            BikeLights.AddTo(bike, RaceSelection.Bike, Profile);
            if (Profile.bikeLightsOpponents)
                for (int i = 0; i < opponents.Count; i++)
                    BikeLights.AddTo(opponents[i].GetComponent<HoverbikeController>(),
                                     RaceSelection.Catalog != null ? RaceSelection.Catalog.OpponentBike(i) : null, Profile);
            if (online)
            {
                // The online race starts its countdown itself, once everyone is there
                waitingForOnlinePlayers = true;
                HoldBikes(true);
                gameObject.AddComponent<OnlineRaceSync>().race = this;
            }
            else if (startCountdown) BeginCountdown();
            if (resultScreen == null && bike != null) resultScreen = RaceResultScreen.Create(bike.transform);
            if (resultScreen != null)
            {
                resultScreen.onAgain = RestartRace;
                resultScreen.onTrackSelect = GoToTrackSelect;
                resultScreen.onNext = StartNextRace;
            }
            if (bestLapGhost && bike != null && track != null && !TryGetComponent(out GhostRace _))
            {
                var ghost = gameObject.AddComponent<GhostRace>();
                ghost.race = this;
                ghost.bike = bike;
            }
        }

        void OnDestroy()
        {
            // Left the race during the countdown (menu, restart): the music must not stay quiet
            if (countdown != null) MusicPlayer.DuckTarget = 1f;
            EngineAudio.DuckTarget = 1f; // engines are back at full volume in the next race
        }

        void BeginCountdown()
        {
            StartIntroFlyover();
            float leadIn = countdownLeadIn;
            EffectSoundSettings fx = SoundProfile.Active.effects;
            if (fx.announceTrackAtStart)
            {
                float said = AnnouncerVoice.SayTrack(trackDefinition);
                // Without the intro flight (VR) the first call would talk over the track name: wait until it is said
                if (intro == null && said > 0f) leadIn = Mathf.Max(leadIn, said + fx.announcerCountdownGap);
            }
            countdown = new RaceCountdown(leadIn, countdownStep, countdownGoShown);
            CountdownVoice.Preload();
            HoldBikes(true);
            MusicPlayer.DuckTarget = SoundProfile.Active.effects.countdownMusicVolume; // music steps back for the calls
            EngineAudio.DuckTarget = 1f;
        }

        IntroFlyover intro;

        /// <summary>Desktop and phones: flight from high above the track down to the player's camera, with the track name.</summary>
        void StartIntroFlyover()
        {
            if (!Profile.introFlyover || TestDriveMode.Active || track == null || bike == null) return;
            if (UnityEngine.XR.XRSettings.isDeviceActive && !FlatMode.IsActive) return; // VR: never move the camera
            Camera cam = PlayerCamera();
            if (cam == null) return;

            var renderers = track.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

            string title = trackDefinition != null ? trackDefinition.DisplayName.ToUpperInvariant() : "";
            string subtitle = League != null ? League.DisplayName.ToUpperInvariant() : "";
            Color subtitleColor = League != null ? League.color : Color.white;
            intro = IntroFlyover.Play(cam, bounds, bike.transform.position, bike.transform.forward, title, subtitle, subtitleColor, Profile,
                                      FindObjectsByType<BikeHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        /// <summary>The camera the player looks through: in the rider's head, or the chase camera on phones.</summary>
        Camera PlayerCamera()
        {
            if (input != null && input.head != null && input.head.TryGetComponent(out Camera headCam)) return headCam;
            var chase = FindFirstObjectByType<FlatChaseCamera>();
            if (chase != null && chase.TryGetComponent(out Camera chaseCam)) return chaseCam;
            Camera inBike = bike.GetComponentInChildren<Camera>();
            return inBike != null ? inBike : Camera.main;
        }

        /// <summary>
        /// Once you cross the finish line the engines step back so the track music comes through: on your
        /// honour lap, or while you roll out / watch the winner's honour lap. They stay lower until the next race.
        /// </summary>
        static void DuckEnginesAfterFinish()
        {
            EngineSoundSettings s = SoundProfile.Active.engineSound;
            EngineAudio.DuckFadeSeconds = s.honourLapFadeSeconds;
            EngineAudio.DuckTarget = 1f - s.honourLapDuck;
            Debug.Log($"[HoverRacer] Finish: engines fade to {EngineAudio.DuckTarget:P0} over {s.honourLapFadeSeconds:0.#} s " +
                      $"(Sound Profile '{SoundProfile.Active.name}', honourLapDuck {s.honourLapDuck:0.##})");
        }

        /// <summary>Holds every bike on its grid slot (or lets them go).</summary>
        void HoldBikes(bool hold)
        {
            if (bike != null && bike.input != null) bike.input.HeldAtStart = hold;
            if (input != null) input.HeldAtStart = hold;
            foreach (AIDriver ai in opponents)
                if (ai != null) ai.HeldAtStart = hold;
        }

        void UpdateCountdown()
        {
            // Clamp the frame time: a loading hitch must not swallow "Ready" or "Set"
            CountdownStep began = countdown.Tick(Mathf.Min(Time.deltaTime, 0.1f));
            if (began != CountdownStep.None)
            {
                if (began == CountdownStep.Go) HoldBikes(false);
                CountdownVoice.Play(began);
                CountdownStepStarted?.Invoke(began);
            }
            if (!countdown.Running)
            {
                countdown = null;
                MusicPlayer.DuckTarget = 1f;
            }
        }

        /// <summary>
        /// Gives every bike its energy (built in code, so existing race scenes need no rebuild)
        /// and the player the hit feedback (vibration, red flash, optional camera shake).
        /// </summary>
        void SetUpEnergy()
        {
            BikeEnergy playerEnergy = AddEnergy(bike);
            foreach (AIDriver ai in opponents)
                if (ai != null) AddEnergy(ai.GetComponent<HoverbikeController>());

            if (playerEnergy != null && !playerEnergy.TryGetComponent(out HitFeedback _))
            {
                var feedback = playerEnergy.gameObject.AddComponent<HitFeedback>();
                feedback.energy = playerEnergy;
                feedback.head = input != null ? input.head : null;
            }
        }

        /// <summary>Gives every bike an extra slot and loads the list of extras (Content Catalog, or the built-in ones).</summary>
        void SetUpItems()
        {
            ContentCatalog catalog = RaceSelection.Catalog;
            items.Clear();
            if (catalog != null)
                foreach (ItemDefinition item in catalog.items)
                    if (item != null && item.IsImplemented) items.Add(item);
            if (items.Count == 0) items.AddRange(ItemDefinition.CreateDefaults());

            var pads = FindFirstObjectByType<PickupPadTrack>();
            Material shield = pads != null ? pads.shieldMaterial : null;
            Material effect = pads != null ? pads.padMaterial : null;
            AddItems(bike, shield, effect);
            foreach (AIDriver ai in opponents)
                if (ai != null) AddItems(ai.GetComponent<HoverbikeController>(), shield, effect);
        }

        static void AddItems(HoverbikeController target, Material shield, Material effect)
        {
            if (target == null) return;
            if (!target.TryGetComponent(out ItemHolder holder)) holder = target.gameObject.AddComponent<ItemHolder>();
            if (holder.shieldMaterial == null) holder.shieldMaterial = shield;
            if (holder.effectMaterial == null) holder.effectMaterial = effect;
        }

        /// <summary>The extras pads can hand out in this race.</summary>
        public IReadOnlyList<ItemDefinition> Items => items;

        /// <summary>The extra of this type in this race, or null when it isn't in the list.</summary>
        public ItemDefinition FindItem(ItemType type)
        {
            foreach (ItemDefinition item in items)
                if (item.type == type) return item;
            return null;
        }

        /// <summary>A random extra, using each one's "random weight" (for pads without a set extra).</summary>
        public ItemDefinition RandomItem()
        {
            if (items.Count == 0) return null;
            itemWeights.Clear();
            foreach (ItemDefinition item in items) itemWeights.Add(item.randomWeight);
            int index = ItemMath.Pick(itemWeights, Random.value);
            return index >= 0 ? items[index] : null;
        }

        /// <summary>
        /// Fills two parallel lists: every bike still racing (player first) and its progress in laps.
        /// Bikes that already finished are left out, so extras don't aim at them.
        /// </summary>
        public void GetRacers(List<HoverbikeController> bikes, List<float> totals)
        {
            bikes.Clear();
            totals.Clear();
            if (bike != null && !IsRaceOver(bike)) { bikes.Add(bike); totals.Add(laps.Total); }
            foreach (AIDriver ai in opponents)
            {
                if (ai == null || !ai.isActiveAndEnabled || ai.RaceOver) continue;
                if (!ai.TryGetComponent(out HoverbikeController c)) continue;
                bikes.Add(c);
                totals.Add(ai.TotalProgress);
            }
        }

        /// <summary>The closest bike in front of <paramref name="shooter"/> (at most <paramref name="maxMeters"/>), or null.</summary>
        public HoverbikeController FindTargetAhead(HoverbikeController shooter, float maxMeters)
        {
            if (track == null) return null;
            GetRacers(racerBikes, racerTotals);
            int own = racerBikes.IndexOf(shooter);
            if (own < 0) return null;
            float ownTotal = racerTotals[own];
            racerBikes.RemoveAt(own);
            racerTotals.RemoveAt(own);
            int i = ItemMath.ClosestAhead(ownTotal, racerTotals, track.Length, maxMeters);
            return i >= 0 ? racerBikes[i] : null;
        }

        readonly List<HoverbikeController> racerBikes = new List<HoverbikeController>();
        readonly List<float> racerTotals = new List<float>();

        /// <summary>Current race position (1 = leading) of any bike in the race, player or AI.</summary>
        public int PositionOf(HoverbikeController target)
        {
            float own = 0f;
            positionTotals.Clear();
            if (bike != null)
            {
                if (bike == target) own = laps.Total;
                else positionTotals.Add(laps.Total);
            }
            foreach (AIDriver ai in opponents)
            {
                if (ai == null || !ai.isActiveAndEnabled) continue;
                if (ai.gameObject == target.gameObject) own = ai.TotalProgress;
                else positionTotals.Add(ai.TotalProgress);
            }
            foreach (RemoteBikeDriver remote in remotes)
            {
                if (remote.gameObject == target.gameObject) own = remote.TotalProgress;
                else positionTotals.Add(remote.TotalProgress);
            }
            return RaceStandings.PositionOf(own, positionTotals);
        }

        readonly List<ItemDefinition> items = new List<ItemDefinition>();
        readonly List<float> itemWeights = new List<float>();
        readonly List<float> positionTotals = new List<float>();

        /// <summary>Engine hum and effect sounds for every bike (built in code, no scene changes needed).</summary>
        void SetUpAudio()
        {
            AddAudio(bike);
            foreach (AIDriver ai in opponents)
                if (ai != null) AddAudio(ai.GetComponent<HoverbikeController>());
        }

        static void AddAudio(HoverbikeController target)
        {
            if (target == null) return;
            if (!target.TryGetComponent(out EngineAudio _)) target.gameObject.AddComponent<EngineAudio>();
            if (!target.TryGetComponent(out BikeSfx _)) target.gameObject.AddComponent<BikeSfx>();
        }

        BikeEnergy AddEnergy(HoverbikeController target)
        {
            if (target == null) return null;
            if (!target.TryGetComponent(out BikeEnergy energy)) energy = target.gameObject.AddComponent<BikeEnergy>();
            energy.failureDuration = failureDuration;
            energy.restartFraction = restartEnergy;
            return energy;
        }

        void PlaceStartGrid()
        {
            if (track == null) return;
            int count = 1 + opponents.Count;
            float length = Mathf.Max(1f, track.Length);
            float lane = count > 1 ? gridLaneOffset : 0f;
            RaceStandings.GridSlot(0, count, gridRowSpacing, lane, out float frontAhead, out _);
            // Opponents take the front slots, the player starts from the back of the grid
            for (int slot = 0; slot < count; slot++)
            {
                RaceStandings.GridSlot(slot, count, gridRowSpacing, lane, out float ahead, out float lateral);
                float t = RaceStandings.GridT(startT, ahead, frontAhead, gridDistanceBeforeLine, length, track.IsClosed);
                if (slot < opponents.Count) opponents[slot].PlaceOnGrid(t, lateral);
                else
                {
                    PlaceBike(bike, t, lateral);
                    laps.Reset(t);
                    lastSafeT = t;
                }
            }
        }

        void DisableBikeCollisions()
        {
            var colliders = new List<Collider>();
            if (bike != null) colliders.AddRange(bike.GetComponentsInChildren<Collider>());
            foreach (AIDriver ai in opponents) colliders.AddRange(ai.GetComponentsInChildren<Collider>());
            for (int i = 0; i < colliders.Count; i++)
            for (int j = i + 1; j < colliders.Count; j++)
                Physics.IgnoreCollision(colliders[i], colliders[j]);
        }

        void Update()
        {
            if (track == null || bike == null) return;

            if (countdown != null && intro == null) UpdateCountdown(); // the countdown waits for the intro flyover
            bool waiting = HeldAtStart; // the clock starts at "Go"
            if (!waiting) CurrentLapTime += Time.deltaTime;
            if (!Finished && !waiting) RaceTime += Time.deltaTime;

            // Always read "confirm", so an old press from the race can't restart instantly after the finish
            bool confirm = input != null && input.ConsumeConfirmRequest();
            if (intro != null && confirm) intro.Skip(); // A / Enter skips the intro
            bool back = input != null && input.ConsumeBackRequest(); // read during the race too, so old presses don't count
            if (Finished && Time.time > finishedAt + restartLockTime)
            {
                if (confirm) { RestartRace(); return; }
                // After the finish, B / Esc / the menu button lead to the track selection instead of the title screen
                if (back || (input != null && input.ConsumeMenuRequest())) { GoToTrackSelect(); return; }
            }

            // No reset on the grid (it would put you onto the centre line, into another bike)
            if (input != null && input.ConsumeResetRequest() && !waiting) Respawn(lastSafeT);
            if (input != null && input.ConsumeMenuRequest() && Application.CanStreamedLevelBeLoaded(menuScene))
            {
                if (TestDriveMode.Active) TestDriveMode.Leave(menuScene); // back to the Controls options
                else if (online) OnlineSession.EnterLobby();             // online: back to the lobby, still connected
                else SceneManager.LoadScene(menuScene);
                return;
            }
            if (bike.TimeAirborne > MaxAirTime) Respawn(lastSafeT);

            // Check progress 10x per second (GetNearestT is not free)
            sampleTimer -= Time.deltaTime;
            if (sampleTimer > 0f) return;
            sampleTimer = 0.1f;

            float t = track.GetNearestT(bike.transform.position, out float distance);
            if (bike.IsGrounded) lastSafeT = t;
            if (laps.Sample(t, track.IsClosed)) CompleteLap();
            if (laps.JustStarted)
            {
                // Crossed the line coming from the grid: lap 1 (and its time) begins now
                CurrentLapTime = 0f;
                LapStarted?.Invoke();
            }

            if (!Finished) UpdatePosition();
            UpdateWrongWay(t, 0.1f);

            if (distance > maxDistanceFromTrack) Respawn(lastSafeT);
        }

        /// <summary>True while the player drives (or stands) against the race direction: the HUD blinks "WRONG WAY!".</summary>
        public bool WrongWay { get; private set; }
        float wrongWayTime;
        Rigidbody bikeBody;

        /// <summary>
        /// Compares the bike's direction with the track's direction at its spot: movement when it is moving, else where its
        /// nose points. More than 90° off for <see cref="RaceProfile.wrongWaySeconds"/> = wrong way.
        /// </summary>
        void UpdateWrongWay(float t, float step)
        {
            if (Finished || HeldAtStart || TestDriveMode.Active)
            {
                wrongWayTime = 0f;
                WrongWay = false;
                return;
            }
            if (bikeBody == null) bikeBody = bike.GetComponent<Rigidbody>();
            Vector3 v = bikeBody != null ? bikeBody.linearVelocity : Vector3.zero;
            Vector3 heading = v.magnitude > Profile.wrongWayMinSpeed ? v.normalized : bike.transform.forward;
            bool backwards = Vector3.Dot(heading, track.GetWorldFrame(t).forward) < 0f;
            wrongWayTime = backwards ? wrongWayTime + step : 0f;
            WrongWay = wrongWayTime >= Profile.wrongWaySeconds;
        }

        void UpdatePosition()
        {
            opponentTotals.Clear();
            foreach (AIDriver ai in opponents)
                if (ai != null && ai.isActiveAndEnabled) opponentTotals.Add(ai.TotalProgress);
            foreach (RemoteBikeDriver remote in remotes) opponentTotals.Add(remote.TotalProgress);
            Position = RaceStandings.PositionOf(laps.Total, opponentTotals);
        }

        void CompleteLap()
        {
            if (Finished)
            {
                // Laps after the finish do not count; crossing the line after the honour lap ends it
                if (OnHonourLap)
                {
                    OnHonourLap = false;
                    if (input != null) StopBike(input);
                }
                return;
            }
            LastLapTime = CurrentLapTime;
            if (BestLapTime < 0f || LastLapTime < BestLapTime) BestLapTime = LastLapTime;
            CurrentLapTime = 0f;
            LapCompleted?.Invoke(LastLapTime);
            if (Lap > TotalLaps && !TestDriveMode.Active) Finish(); // a test drive goes on until the player leaves
            else LapStarted?.Invoke();
        }

        HonourLapCamera orbitCamera;

        /// <summary>
        /// Online: everybody else is through, so the race ends for the player now, wherever they are (last place,
        /// result screen). Nothing happens when the player has already finished.
        /// </summary>
        public void FinishNow()
        {
            if (Finished || TestDriveMode.Active) return;
            Finish();
        }

        void Finish()
        {
            Finished = true;
            finishedAt = Time.time;
            Position = RegisterFinish();
            DuckEnginesAfterFinish();
            if (input != null)
            {
                // Winner: honour lap at capped speed, driven by the autopilot (or by yourself when that is off).
                // Otherwise the bike rolls out and gently comes to a stop (steering and brake still work)
                OnHonourLap = winnerHonourLap && Position == 1;
                BikeFinished(bike, input, OnHonourLap);
                if (OnHonourLap && honourLapAutopilot && bike != null)
                {
                    if (!bike.TryGetComponent(out AutopilotDriver pilot)) pilot = bike.gameObject.AddComponent<AutopilotDriver>();
                    pilot.EngageUntilStopped(); // keeps steering along the track while the bike stops after the lap
                }
            }
            // Online races count for no league: nothing is unlocked, no "next track" (the lobby chooses the next race)
            UnlockResult unlock = online ? default : LeagueProgress.RecordFinish(League, trackDefinition, Position, RaceTime, BestLapTime);
            // After RecordFinish: this race may just have opened the next one
            HasNextRace = !TestDriveMode.Active && !online && NextRaceScene() != null;
            // Trophy: the menu will open on the next race, whichever way the player goes back to it
            // ("Race again" and "Next track" drop this again)
            RaceSelection.ClearPending();
            if (!TestDriveMode.Active && !online && Position >= 1 && Position <= TrophyProfile.Current.maxPlace &&
                LeagueProgress.TryGetNextRace(League, trackDefinition, out int nextLeague, out int nextTrack))
                RaceSelection.SetPending(nextLeague, nextTrack);
            if (resultScreen != null) resultScreen.showNext = HasNextRace;
            // Flat screens: a camera circles the player's bike - on the winner's honour lap, and (optionally) also after
            // any other finish while the bike rolls out. Before Show, so the result panel lands in front of it
            if (!TestDriveMode.Active && (OnHonourLap || Profile.orbitForEveryPlace)) orbitCamera = HonourLapCamera.Begin(bike, PlayerCamera(), Profile);
            if (resultScreen != null) resultScreen.Show(Position, RacerCount, RaceTime, BestLapTime, unlock);
            if (resultScreen != null && orbitCamera != null) resultScreen.RideWith(orbitCamera.Camera, Profile);
            EnableMenuPointers();
        }

        /// <summary>
        /// Makes buttons on the bike clickable in VR (result screen, test drive options): laser pointers on both
        /// controllers (like in the main menu; trigger clicks). Phones have their own buttons.
        /// </summary>
        public void EnableMenuPointers()
        {
            if (FlatMode.IsActive || bike == null) return;
            // The mouse is handled by the result screen itself (screen rectangles); VR needs lasers
            if (!UnityEngine.XR.XRSettings.isDeviceActive) return;
            HeadPoseTracker head = bike.GetComponentInChildren<HeadPoseTracker>();
            if (head == null) head = FindFirstObjectByType<HeadPoseTracker>();
            if (head == null || head.transform.parent == null) return;
            if (head.transform.parent.GetComponentInChildren<MenuPointer>() != null) return; // already there
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var rayMaterial = new Material(shader) { color = new Color(0.1f, 0.9f, 1f) };
            foreach (UnityEngine.XR.XRNode node in new[] { UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.XRNode.RightHand })
            {
                // Same setup as the menu scene's hands: child of the rig (the camera's parent), pose from the controller
                var go = new GameObject("Result Pointer " + node);
                go.transform.SetParent(head.transform.parent, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.widthMultiplier = 0.004f;
                line.sharedMaterial = rayMaterial;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                var pointer = go.AddComponent<MenuPointer>();
                pointer.hand = node;
                pointer.head = head;
                pointer.line = line;
            }
        }

        /// <summary>Same track again (result screen "Race again", A / Enter).</summary>
        public void RestartRace()
        {
            if (online)
            {
                OnlineSession.EnterLobby(); // online: "LOBBY" - back to the same players, the next race is chosen together
                return;
            }
            RaceSelection.ClearPending(); // same league and track again
            SceneManager.LoadScene(gameObject.scene.name);
        }

        /// <summary>Back to the menu, straight onto the league and track selection (result screen "Track selection", B / Esc).</summary>
        public void GoToTrackSelect()
        {
            if (online)
            {
                OnlineSession.LeaveToTitle(); // online: "LEAVE" - out of the session, back to the title page
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(menuScene)) return;
            // After a trophy the menu applies the next race itself (RaceSelection.ApplyPending)
            MainMenu.OpenTrackSelectOnLoad = true;
            SceneManager.LoadScene(menuScene);
        }

        /// <summary>True after the finish when the next race (next track, or the next league's first track) is open.</summary>
        public bool HasNextRace { get; private set; }

        /// <summary>Scene of the next open race, or null (last track of the last league, still locked, not in the build).</summary>
        string NextRaceScene()
        {
            if (!LeagueProgress.TryGetNextRace(League, trackDefinition, out _, out int nextTrack)) return null;
            TrackDefinition next = RaceSelection.Catalog.tracks[nextTrack];
            string scene = next != null ? next.sceneName : null;
            return !string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene) ? scene : null;
        }

        /// <summary>Result screen "Next track": selects the next race (league and track) and loads it.</summary>
        public void StartNextRace()
        {
            if (online) return;
            string scene = NextRaceScene();
            if (scene == null || !LeagueProgress.SelectNextRace(League, trackDefinition)) return;
            RaceSelection.ClearPending();
            SceneManager.LoadScene(scene);
        }

        /// <summary>A bike crossed the line after its last lap. Returns its final position (finish order).</summary>
        public int RegisterFinish() => ++finishedCount;

        /// <summary>True when the bike crossed the line after its last lap (it no longer races).</summary>
        public static bool IsRaceOver(HoverbikeController target) => target != null && target.input != null && target.input.RaceOver;

        /// <summary>
        /// Takes a bike that just finished out of the race (player and AI): no more extras (<see cref="BikeControls.RaceOver"/>), optionally no more collisions,
        /// and either a calm honour lap (<paramref name="honourLap"/>) or a gentle stop.
        /// </summary>
        public void BikeFinished(HoverbikeController target, BikeControls controls, bool honourLap)
        {
            controls.RaceOver = true;
            // Slow after the line: float over jump gaps instead of falling into them
            if (target != null) target.GlideOverGaps(Profile.glideOverGapsAfterFinish ? track : null, Profile.gapGlideMinSpeed);
            if (finishedBikesPassThrough && bikeCollisions) PassThroughOthers(target);
            if (honourLap && target != null && target.Profile != null)
                controls.SpeedLimit = target.Profile.maxSpeed * honourLapSpeed;
            else StopBike(controls);
        }

        /// <summary>No more throttle; the bike slows down by <see cref="stopDeceleration"/> until it stands still.</summary>
        public void StopBike(BikeControls controls)
        {
            controls.Coasting = true;
            controls.SpeedLimit = 0f;
            controls.StopDeceleration = stopDeceleration;
        }

        /// <summary>The colliders of <paramref name="target"/> no longer touch those of any other bike in the race.</summary>
        void PassThroughOthers(HoverbikeController target)
        {
            if (target == null) return;
            Collider[] own = target.GetComponentsInChildren<Collider>();
            var others = new List<Collider>();
            if (bike != null && bike != target) others.AddRange(bike.GetComponentsInChildren<Collider>());
            foreach (AIDriver ai in opponents)
                if (ai != null && ai.gameObject != target.gameObject) others.AddRange(ai.GetComponentsInChildren<Collider>());
            foreach (Collider a in own)
            foreach (Collider b in others)
                Physics.IgnoreCollision(a, b);
        }

        /// <summary>Seconds in the air before a reset: longer on tracks with jump gaps.</summary>
        public float MaxAirTime => track != null && track.HasGaps ? Mathf.Max(respawnAirTime, jumpAirTime) : respawnAirTime;

        /// <summary>Place the bike at t on the road centre, facing the driving direction.</summary>
        public void Respawn(float t)
        {
            PlaceBike(bike, track != null ? track.SafeRespawnT(t) : t, 0f); // never in front of a jump gap
            ChargeRespawn(bike);
        }

        /// <summary>Takes <see cref="respawnEnergyCost"/> from a bike that was just put back on the track (player and AI).</summary>
        public void ChargeRespawn(HoverbikeController target)
        {
            if (target == null || target.Energy == null || respawnEnergyCost <= 0f) return;
            target.Energy.Damage(respawnEnergyCost, target.transform.position, DamageSource.Respawn);
        }

        /// <summary>Place any bike at t, <paramref name="lateral"/> metres right of the centre, facing the driving direction.</summary>
        public void PlaceBike(HoverbikeController target, float t, float lateral)
        {
            if (track == null || target == null) return;
            TrackFrame f = track.GetWorldFrame(t);
            float height = target.Profile != null ? target.Profile.hoverHeight : 1f;
            target.Teleport(f.position + f.right * lateral + f.up * height, Quaternion.LookRotation(f.forward, f.up));
        }
    }
}
