using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>
    /// Title screen logic: switches between the main panel, the track selection and the options
    /// (the shared <see cref="OptionsMenu"/>, built at runtime), and starts the race on the chosen track. The buttons call these methods
    /// through their onClick events (see the MenuButton components in the Inspector).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public GameObject mainPanel;
        [Tooltip("Track and bike choice, opened by 'Start race'")]
        public GameObject trackPanel;
        [Tooltip("Empty panel the shared options page (OptionsMenu) is built into at runtime. " +
                 "Menu scenes built before the tabbed options still have the old option buttons in it: they are removed at the start")]
        public GameObject optionsPanel;
        [Tooltip("Old separate cadence sensor page (menu scenes built before the tabbed options): removed at the start, " +
                 "the sensor is a tab of the options now")]
        public GameObject sensorPanel;

        [Header("League (chosen first; locked leagues and tracks cannot be started)")]
        [Tooltip("Name of the chosen league, in the league's colour")]
        public UnityEngine.UI.Text leagueName;
        [Tooltip("Icon of the chosen league (placed left of the name)")]
        public UnityEngine.UI.Image leagueIcon;
        public MenuButton leaguePrevButton, leagueNextButton;
        [Tooltip("'Go!' - hidden while the chosen league or track is locked")]
        public MenuButton goButton;
        [Tooltip("Colour of the 'locked' line and the lock icon")]
        public Color lockedTextColor = new Color(1f, 0.2f, 0.2f);
        [Tooltip("Opacity of the preview picture of a locked track (0 = invisible, 1 = normal)")]
        [Range(0f, 1f)] public float lockedPreviewAlpha = 0.35f;
        [Tooltip("Phone in portrait: hide the preview picture while the spinning track model stands on the stage above")]
        public bool hidePreviewInPortrait = false;

        [Header("Track card: best result in the chosen league")]
        [Tooltip("Icon in the top right corner of the preview: trophy (gold/silver/bronze) or red lock. Created at runtime when empty")]
        public UnityEngine.UI.Image trackBadge;
        [Tooltip("Shows 'best place · best time · best lap' in this league")]
        public UnityEngine.UI.Text trackBest;

        [Header("Track selection (content comes from Resources/ContentCatalog)")]
        [Tooltip("Shows the preview picture of the track")]
        public UnityEngine.UI.RawImage trackPreview;
        [Tooltip("Shown instead of the picture when the track has none")]
        public UnityEngine.UI.Text trackPreviewMissing;
        public UnityEngine.UI.Text trackName;
        public UnityEngine.UI.Text trackDescription;
        [Tooltip("Shows 'track 1/3 · laps: 4'")]
        public UnityEngine.UI.Text trackInfo;
        [Tooltip("Shows 'bike: name'")]
        public UnityEngine.UI.Text bikeLabel;
        [Tooltip("Arrow buttons, hidden when there is nothing to switch to")]
        public MenuButton trackPrevButton, trackNextButton, bikePrevButton, bikeNextButton;
        [Tooltip("The turntable bike: shows the model of the chosen bike")]
        public Transform bikeDisplay;

        [Header("Track model and fades")]
        [Tooltip("Spinning model of the chosen track (left of the panel). Created at runtime when empty, mirrored to the bike turntable")]
        public TrackHologram trackModel;
        [Tooltip("Fade-in time of a menu page (s)")]
        [Range(0f, 1f)] public float panelFadeTime = 0.25f;
        [Tooltip("Fade-in time of the track card (picture, name, texts) when the track or league changes (s)")]
        [Range(0f, 1f)] public float cardFadeTime = 0.3f;

        [Tooltip("Fallback scene for 'Go!' when the content catalog has no tracks (must be in File > Build Profiles)")]
        public string raceScene = "StarterTrack";

        /// <summary>Set by the race before it loads the menu: open the league and track selection instead of the title page.</summary>
        public static bool OpenTrackSelectOnLoad;
        /// <summary>Set when a test drive ends: the menu opens on Options > Controls.</summary>
        public static bool OpenControlsOnLoad;
        /// <summary>Set by the online race ("LOBBY"): the menu opens on the online lobby, still connected.</summary>
        public static bool OpenOnlineLobbyOnLoad;

        OptionsMenu options;
        GameObject optionsScreen; // flat mode: the options are a screen overlay, like in the pause menu

        void OnEnable() => Localization.Changed += OnLanguageChanged;
        void OnDisable() => Localization.Changed -= OnLanguageChanged;

        void OnDestroy()
        {
            if (OptionsMenu.EditNameRequested == (System.Action)EditNameFromOptions) OptionsMenu.EditNameRequested = null;
        }

        void Awake()
        {
            if (sensorPanel != null) Destroy(sensorPanel);
            if (optionsPanel == null) return;
            // Old menu scenes: their option buttons are replaced by the shared, tabbed options page
            foreach (Transform child in optionsPanel.transform) Destroy(child.gameObject);
            if (FlatMode.IsActive)
                options = OptionsMenu.CreateOnScreen(transform, 30, ShowMain, out optionsScreen);
            else
                options = OptionsMenu.Create((RectTransform)optionsPanel.transform, false, ShowMain);
        }

        void Start()
        {
            EnsureTrackModel();
            EnsureLeagueRow();
            EnsureOnlinePages();
            // Phone: bike or track on a "stage" above (portrait) or beside (landscape) the panel
            if (FlatMode.IsActive && mainPanel != null)
                stage = FlatMenuStage.Create(this, mainPanel.transform.parent as RectTransform, bikeDisplay, trackModel);
            TestDriveMode.End();
            RaceSelection.ApplyPending(); // after a trophy: open on the next track (or the next league's first track)
            System.Action firstPage = ShowMain;
            if (OpenControlsOnLoad && options != null)
                firstPage = () =>
                {
                    ShowOptions();
                    options.ShowTab(OptionsMenu.Tab.Controls);
                };
            else if (OpenOnlineLobbyOnLoad && OnlineSession.Active && onlinePage != null) firstPage = ShowOnline;
            else if (OpenTrackSelectOnLoad) firstPage = ShowTrackSelect;
            OpenControlsOnLoad = OpenTrackSelectOnLoad = OpenOnlineLobbyOnLoad = false;
            if (!OnlineSession.Active || firstPage != (System.Action)ShowOnline) OnlineSession.Leave(); // not in a lobby: no session

            // Very first start: ask for the player's name before anything else
            if (!PlayerName.IsSet && namePage != null) ShowNameEntry(false, firstPage);
            else firstPage();
            ShowChosenBikeModel();
        }

        void OnLanguageChanged() => RefreshTrackSelect();

        void Update()
        {
            // Esc / gamepad B / Android back goes back from the options and the track selection
            bool back = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) back = true;
            if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) back = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) back = true;
#endif
            if (!back) return;
            if (optionsPanel != null && optionsPanel.activeSelf && options != null) options.Back();
            else if (trackPanel != null && trackPanel.activeSelf) ShowMain();
            else if (namePage != null && namePage.gameObject.activeSelf) namePage.Back();
            else if (onlinePage != null && onlinePage.gameObject.activeSelf) onlinePage.Back();
        }

        /// <summary>Called by "Go!": loads the scene of the chosen track (a race against the AI).</summary>
        public void StartRace()
        {
            if (!ChosenTrackUnlocked) return;
            TrackDefinition track = RaceSelection.Track;
            string scene = track != null && !string.IsNullOrEmpty(track.sceneName) ? track.sceneName : raceScene;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"[HoverRacer] Scene '{scene}' is not in the build list. Add it under File > Build Profiles " +
                                 "(or run 'HoverRacer/Register Open Scene as Track' in that scene).");
                return;
            }
            SceneManager.LoadScene(scene);
        }

        /// <summary>Shows exactly one of the menu pages.</summary>
        void ShowPanel(GameObject panel)
        {
            GameObject onlinePanel = onlinePage != null ? onlinePage.gameObject : null;
            GameObject namePanel = namePage != null ? namePage.gameObject : null;
            foreach (GameObject p in new[] { mainPanel, trackPanel, optionsPanel, onlinePanel, namePanel })
                if (p != null) p.SetActive(p == panel);
            if (optionsScreen != null) optionsScreen.SetActive(panel == optionsPanel);
            bool trackPage = panel == trackPanel || panel != null && panel == onlinePanel;
            if (stage != null) stage.SetTrackPage(trackPage);
            else if (trackModel != null && !trackPage) trackModel.Hide();

            // Fade the new page in (a CanvasGroup dims everything on it at once)
            if (panel != null && panelFadeTime > 0f)
            {
                if (!panel.TryGetComponent(out fadingPanel)) fadingPanel = panel.AddComponent<CanvasGroup>();
                fadingPanel.alpha = 0f;
            }
        }

        CanvasGroup fadingPanel;
        FlatMenuStage stage;

        /// <summary>Shows the chosen track on the spinning model (also called by the phone stage when it swaps bike and track).</summary>
        public void ShowTrackModel()
        {
            if (trackModel == null) return;
            // Online lobby: the track everybody chose together (all tracks are open online)
            if (onlinePage != null && onlinePage.gameObject.activeSelf) trackModel.Show(onlinePage.Track, false);
            else trackModel.Show(RaceSelection.Track, !ChosenTrackUnlocked);
        }

        /// <summary>The chosen track changed: show it on the model (on the phone only while the stage shows the track).</summary>
        public void RefreshTrackModel()
        {
            if (stage == null || stage.TrackVisible) ShowTrackModel();
        }

        void LateUpdate()
        {
            // Phone in portrait: the track stands on the stage above; the picture stays unless hidePreviewInPortrait is on
            if (stage != null && trackPanel != null && trackPanel.activeSelf)
            {
                bool picture = !stage.Portrait || !hidePreviewInPortrait;
                if (trackPreview != null && trackPreview.enabled != picture) trackPreview.enabled = picture;
                if (trackPreviewMissing != null && !picture && trackPreviewMissing.gameObject.activeSelf)
                    trackPreviewMissing.gameObject.SetActive(false);
                else if (trackPreviewMissing != null && picture && trackPreview != null
                         && trackPreviewMissing.gameObject.activeSelf != (trackPreview.texture == null))
                    trackPreviewMissing.gameObject.SetActive(trackPreview.texture == null);
            }

            if (fadingPanel != null && fadingPanel.alpha < 1f)
                fadingPanel.alpha = Mathf.MoveTowards(fadingPanel.alpha, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, panelFadeTime));
        }

        /// <summary>Lets picture, name and texts of the track card fade in again (after a track or league change).</summary>
        void FadeCard()
        {
            if (cardFadeTime <= 0f) return;
            foreach (UnityEngine.UI.Graphic g in new UnityEngine.UI.Graphic[] { trackPreview, trackName, trackDescription, trackBest, trackInfo, trackBadge })
            {
                if (g == null) continue;
                g.canvasRenderer.SetAlpha(0f);
                g.CrossFadeAlpha(1f, cardFadeTime, true);
            }
        }

        /// <summary>
        /// Menu scenes built before the leagues have no league row (and no wired Go button): the league could not be
        /// changed there. Builds the row at runtime in the place of the old "Title" text of the track page,
        /// with arrow buttons cloned from the track arrows. "HoverRacer/Build Menu Scene" builds the proper one.
        /// </summary>
        void EnsureLeagueRow()
        {
            if (trackPanel == null) return;
            if (goButton == null)
            {
                Transform go = trackPanel.transform.Find("Go Button");
                if (go != null) goButton = go.GetComponent<MenuButton>();
            }
            if (leagueName != null) return;

            Transform title = trackPanel.transform.Find("Title");
            if (title == null || !title.TryGetComponent(out leagueName)) return;
            if (title.TryGetComponent(out LocalizedText localized)) localized.enabled = false; // the text is the league name now
            var nameRect = leagueName.rectTransform;
            nameRect.anchoredPosition = new Vector2(0f, 340f);
            nameRect.sizeDelta = new Vector2(560f, 80f);

            var iconGO = new GameObject("League Icon", typeof(RectTransform));
            var iconRect = (RectTransform)iconGO.transform;
            iconRect.SetParent(trackPanel.transform, false);
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(72f, 72f);
            iconRect.anchoredPosition = new Vector2(-200f, 340f);
            leagueIcon = iconGO.AddComponent<UnityEngine.UI.Image>();
            leagueIcon.raycastTarget = false;
            leagueIcon.preserveAspect = true;

            leaguePrevButton = CloneArrow(trackPrevButton, "League Prev", new Vector2(-400f, 340f), "<", -1);
            leagueNextButton = CloneArrow(trackNextButton, "League Next", new Vector2(400f, 340f), ">", 1);
        }

        OnlineLobbyPage onlinePage;
        NameEntryPage namePage;

        /// <summary>
        /// Pages built at runtime, so no menu scene rebuild is needed: the name entry (first start, Options > General),
        /// and - only when an online service is built in (Photon Fusion SDK imported) - "ONLINE" on the title page
        /// (between "Start race" and "Options") with its lobby page, a copy of the track page.
        /// </summary>
        void EnsureOnlinePages()
        {
            if (mainPanel == null) return;
            Transform startT = mainPanel.transform.Find("Start Button");
            Transform optionsT = mainPanel.transform.Find("Options Button");
            MenuButton start = startT != null ? startT.GetComponent<MenuButton>() : null;
            MenuButton optionsButton = optionsT != null ? optionsT.GetComponent<MenuButton>() : null;
            MenuButton template = optionsButton != null ? optionsButton : start != null ? start : goButton;

            if (mainPanel.transform.parent is RectTransform canvas && template != null)
            {
                namePage = NameEntryPage.Create(canvas, template);
                OptionsMenu.EditNameRequested = EditNameFromOptions;
            }

            if (!OnlineTransport.Available || start == null || optionsButton == null) return;
            var startRect = (RectTransform)start.transform;
            var optionsRect = (RectTransform)optionsButton.transform;
            Vector2 gap = optionsRect.anchoredPosition - startRect.anchoredPosition;
            MenuClone.Button(start, (RectTransform)mainPanel.transform, "Online Button", optionsRect.anchoredPosition,
                             startRect.sizeDelta, "track.online", null, ShowOnline);
            optionsRect.anchoredPosition += gap; // Options moves one row down
            onlinePage = OnlineLobbyPage.Create(this, trackPanel);
        }

        /// <summary>Title page "ONLINE": connects (or reconnects after a failure) and opens the lobby.</summary>
        public void ShowOnline()
        {
            if (onlinePage == null) return;
            if (OnlineSession.Active && OnlineSession.Status == OnlineStatus.Failed) OnlineSession.Leave();
            if (!OnlineSession.Active) OnlineSession.Join();
            ShowPanel(onlinePage.gameObject);
            ShowTrackModel();
        }

        /// <summary>Opens the name entry; <paramref name="done"/> runs after OK (or CANCEL when <paramref name="cancel"/>).</summary>
        void ShowNameEntry(bool cancel, System.Action done)
        {
            ShowPanel(namePage.gameObject);
            namePage.Begin(cancel, done);
        }

        /// <summary>Options > General > "NAME": edit, then back to the options.</summary>
        void EditNameFromOptions()
        {
            if (namePage == null) return;
            ShowNameEntry(true, () =>
            {
                ShowOptions();
                options?.ShowTab(OptionsMenu.Tab.General);
            });
        }

        MenuButton CloneArrow(MenuButton template, string name, Vector2 position, string text, int direction)
        {
            if (template == null) return null;
            MenuButton button = Instantiate(template, template.transform.parent);
            button.name = name;
            var rt = (RectTransform)button.transform;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(84f, 72f);
            if (button.label != null)
            {
                button.label.text = text;
                button.label.fontSize = 40;
                button.label.rectTransform.sizeDelta = rt.sizeDelta;
            }
            // The clone carries the track arrow's Inspector wiring: switch it off, then add our own
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                button.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            button.onClick.AddListener(() => ChangeLeague(direction));
            button.FitColliderToRect();
            return button;
        }

        /// <summary>Menu scenes built before the track model: put one opposite the bike turntable.</summary>
        void EnsureTrackModel()
        {
            if (trackModel != null) return;
            var go = new GameObject("Track Model");
            go.transform.position = bikeDisplay != null
                ? new Vector3(-bikeDisplay.position.x, bikeDisplay.position.y + 0.45f, bikeDisplay.position.z)
                : new Vector3(-2.4f, 1.35f, 3.6f);
            trackModel = go.AddComponent<TrackHologram>();
        }

        public void ShowMain() => ShowPanel(mainPanel);

        /// <summary>Called by "Start race": opens the track and bike choice.</summary>
        public void ShowTrackSelect()
        {
            // Start on something playable: an open league, and its furthest open track
            if (!LeagueProgress.IsLeagueUnlocked(RaceSelection.LeagueIndex)) RaceSelection.LeagueIndex = 0;
            if (!ChosenTrackUnlocked) SelectFurthestUnlockedTrack();
            ShowPanel(trackPanel);
            RefreshTrackSelect();
            AnnounceChosenTrack();
        }

        /// <summary>The announcer says the chosen track's name (after a short pause, see <see cref="AnnouncerVoice.SayTrackSoon"/>).</summary>
        static void AnnounceChosenTrack()
        {
            if (SoundProfile.Active.effects.announceTrackInMenu) AnnouncerVoice.SayTrackSoon(RaceSelection.Track);
        }

        /// <summary>Called by the league arrow buttons with -1 or +1. Locked leagues can be looked at, not started.</summary>
        public void ChangeLeague(int direction)
        {
            TrackDefinition before = RaceSelection.Track;
            RaceSelection.LeagueIndex += direction;
            FadeCard();
            if (LeagueProgress.IsLeagueUnlocked(RaceSelection.LeagueIndex) && !ChosenTrackUnlocked) SelectFurthestUnlockedTrack();
            RefreshTrackSelect();
            if (RaceSelection.Track != before) AnnounceChosenTrack();
        }

        static bool ChosenTrackUnlocked =>
            RaceSelection.TrackCount == 0 || LeagueProgress.IsTrackUnlocked(RaceSelection.LeagueIndex, RaceSelection.TrackIndex);

        static void SelectFurthestUnlockedTrack()
        {
            for (int i = RaceSelection.TrackCount - 1; i >= 0; i--)
            {
                if (RaceSelection.Catalog.tracks[i] == null || !LeagueProgress.IsTrackUnlocked(RaceSelection.LeagueIndex, i)) continue;
                RaceSelection.TrackIndex = i;
                return;
            }
        }

        /// <summary>Called by the track arrow buttons with -1 or +1.</summary>
        public void ChangeTrack(int direction)
        {
            RaceSelection.TrackIndex += direction;
            FadeCard();
            RefreshTrackSelect();
            AnnounceChosenTrack();
        }

        /// <summary>Called by the bike arrow buttons with -1 or +1.</summary>
        public void ChangeBike(int direction)
        {
            RaceSelection.BikeIndex += direction;
            ShowChosenBikeModel();
            if (stage != null) stage.PeekBike();
            RefreshTrackSelect();
        }

        void ShowChosenBikeModel()
        {
            BikeDefinition bike = RaceSelection.Bike;
            BikeDefinition.ShowModel(bikeDisplay, bike != null ? bike.modelPrefab : null, bike != null ? bike.PaintColor : (Color?)null);
            BikeDefinition.ShowRider(bikeDisplay, bike != null ? bike.rider : null, bike);
        }

        void RefreshTrackSelect()
        {
            if (trackPanel == null || !trackPanel.activeSelf) return;

            RefreshLeague();
            bool leagueOpen = LeagueProgress.IsLeagueUnlocked(RaceSelection.LeagueIndex);
            bool trackOpen = ChosenTrackUnlocked;

            TrackDefinition track = RaceSelection.Track;
            int trackCount = RaceSelection.TrackCount;
            Texture2D preview = track != null ? track.preview : null;
            if (trackPreview != null)
            {
                trackPreview.texture = preview;
                // Without a picture the RawImage would be a white box - dim it to a dark plate instead.
                // Locked tracks are shown dark too, so the player sees what is waiting
                trackPreview.color = preview == null ? new Color(0.06f, 0.06f, 0.12f, trackOpen ? 1f : lockedPreviewAlpha)
                    : trackOpen ? Color.white : new Color(1f, 1f, 1f, lockedPreviewAlpha);
            }
            RefreshRecord(track, trackOpen);
            if (stage == null || stage.TrackVisible) ShowTrackModel();
            if (trackPreviewMissing != null) trackPreviewMissing.gameObject.SetActive(preview == null);
            if (trackName != null) trackName.text = track != null ? track.DisplayName.ToUpperInvariant() : Localization.Get("track.empty");
            if (trackDescription != null)
            {
                string label = track != null ? track.DifficultyLabel : "";
                string description = track != null ? track.Description : "";
                trackDescription.text = !leagueOpen ? LeagueLockedText()
                    : !trackOpen ? TrackLockedText()
                    : string.IsNullOrEmpty(label) ? description
                    : string.IsNullOrEmpty(description) ? label : label + "  ·  " + description;
                trackDescription.color = trackOpen ? descriptionColor : lockedTextColor;
            }
            if (trackInfo != null)
            {
                int laps = track != null ? track.Laps : RaceSettings.Laps;
                trackInfo.text = Localization.Format("track.counter", RaceSelection.TrackIndex + 1, Mathf.Max(1, trackCount)) +
                                 "  ·  " + Localization.Format("options.laps", laps);
            }

            BikeDefinition bike = RaceSelection.Bike;
            if (bikeLabel != null) bikeLabel.text = Localization.Format("track.bike", bike != null ? bike.DisplayName.ToUpperInvariant() : "-");

            SetVisible(goButton, trackOpen);
            SetVisible(trackPrevButton, trackCount > 1);
            SetVisible(trackNextButton, trackCount > 1);
            SetVisible(bikePrevButton, RaceSelection.BikeCount > 1);
            SetVisible(bikeNextButton, RaceSelection.BikeCount > 1);
        }

        /// <summary>Badge on the preview (trophy in the podium colour, or a red lock) and the best-result line.</summary>
        void RefreshRecord(TrackDefinition track, bool open)
        {
            TrackRecord record = open ? LeagueProgress.Record(RaceSelection.League, track) : TrackRecord.None;
            TrophyProfile trophies = TrophyProfile.Current;
            if (trackBadge == null) trackBadge = CreateBadge();
            if (trackBadge != null)
            {
                bool trophy = record.Exists && record.place <= trophies.maxPlace;
                // Round badges: black disc with a coloured ring and line icon (white in the PNG, tinted here)
                trackBadge.sprite = !open ? ItemIcons.Get("Badge_Lock") : trophy ? ItemIcons.Get("Badge_Trophy") : null;
                trackBadge.color = !open ? lockedTextColor : trophies.ColorFor(record.place);
                trackBadge.enabled = trackBadge.sprite != null;
            }
            if (trackBest != null)
            {
                trackBest.text = record.Exists
                    ? Localization.Format("track.best", record.place, RaceResultScreen.FormatTime(record.raceTime), RaceResultScreen.FormatTime(record.bestLap))
                    : "";
                trackBest.color = record.Exists && record.place <= trophies.maxPlace ? trophies.ColorFor(record.place) : descriptionColor;
            }
        }

        /// <summary>Menu scenes built before the badge existed: put it on the top right corner of the preview frame.</summary>
        UnityEngine.UI.Image CreateBadge()
        {
            if (trackPreview == null) return null;
            var go = new GameObject("Track Badge", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(trackPreview.rectTransform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(84f, 84f);
            rt.anchoredPosition = new Vector2(-10f, -10f); // centred near the corner, half over the frame
            rt.pivot = new Vector2(0.5f, 0.5f);
            var image = go.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        Color descriptionColor = new Color(0.75f, 0.8f, 0.95f);
        bool descriptionColorRead;

        void RefreshLeague()
        {
            if (!descriptionColorRead && trackDescription != null)
            {
                descriptionColor = trackDescription.color; // the colour from the scene, restored after a locked track
                descriptionColorRead = true;
            }
            LeagueDefinition league = RaceSelection.League;
            bool open = LeagueProgress.IsLeagueUnlocked(RaceSelection.LeagueIndex);
            Color color = league != null ? league.color : Color.white;
            if (!open) color = Color.Lerp(color, new Color(0.3f, 0.3f, 0.35f), 0.6f);
            if (leagueName != null)
            {
                leagueName.text = league != null ? league.DisplayName.ToUpperInvariant() : "";
                leagueName.color = color;
            }
            if (leagueIcon != null)
            {
                Sprite icon = league != null ? league.Icon : null;
                leagueIcon.sprite = icon;
                leagueIcon.color = color;
                leagueIcon.enabled = icon != null;
                // Keep the icon just left of the (centred) name, however long the name is in this language
                if (leagueName != null)
                {
                    var iconRect = leagueIcon.rectTransform;
                    float half = Mathf.Min(leagueName.preferredWidth, leagueName.rectTransform.rect.width) * 0.5f;
                    iconRect.anchoredPosition = new Vector2(leagueName.rectTransform.anchoredPosition.x - half - iconRect.rect.width * 0.5f - 16f,
                                                            leagueName.rectTransform.anchoredPosition.y);
                }
            }
            SetVisible(leaguePrevButton, RaceSelection.LeagueCount > 1);
            SetVisible(leagueNextButton, RaceSelection.LeagueCount > 1);
        }

        static string LeagueLockedText()
        {
            int index = RaceSelection.LeagueIndex;
            LeagueDefinition previous = index > 0 ? RaceSelection.Catalog.Leagues[index - 1] : null;
            return Localization.Format("league.locked", previous != null ? previous.DisplayName.ToUpperInvariant() : "-");
        }

        static string TrackLockedText()
        {
            LeagueDefinition league = RaceSelection.League;
            int place = league != null ? league.UnlockPlace(RaceSelection.Catalog) : 3;
            TrackDefinition previous = LeagueProgress.PreviousTrack(RaceSelection.TrackIndex);
            string name = previous != null ? previous.DisplayName.ToUpperInvariant() : "-";
            return place <= 1 ? Localization.Format("track.locked.win", name) : Localization.Format("track.locked", place, name);
        }

        static void SetVisible(MenuButton button, bool visible)
        {
            if (button != null) button.gameObject.SetActive(visible);
        }

        /// <summary>Called by "Options": the shared, tabbed options page (the same as in the phone's pause menu).</summary>
        public void ShowOptions() => ShowPanel(optionsPanel);
    }
}
