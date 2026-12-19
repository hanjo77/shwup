using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// The online lobby in the main menu: a copy of the track page (same look, no menu scene rebuild), made at runtime.
    /// In the frame of the preview picture: the players with their bike and whether they are READY.
    /// Everybody may change track (arrows) and laps (-/+); every change takes back all READYs. When everybody is ready
    /// the race starts by itself (<see cref="OnlineSession"/>). LEAVE disconnects and goes back to the title page.
    /// No leagues online: all tracks are open, nothing is unlocked.
    /// </summary>
    public class OnlineLobbyPage : MonoBehaviour
    {
        MainMenu menu;
        Text heading, trackName, status, lapsText, bikeLabel;
        MenuButton readyButton, trackPrev, trackNext, lapsMinus, lapsPlus, bikePrev, bikeNext;
        Text[] nameCells, bikeCells, stateCells;
        RawImage preview;

        /// <summary>The track's preview picture behind the player list is darkened by this colour, so the names stay readable.</summary>
        static readonly Color PreviewTint = new Color(0.32f, 0.32f, 0.4f, 1f);
        int shownTrack = -1;

        static readonly Color Cyan = new Color(0.1f, 0.9f, 1f);
        static readonly Color Soft = new Color(0.75f, 0.8f, 0.95f);
        static readonly Color ReadyGreen = new Color(0.3f, 1f, 0.4f);
        static readonly Color Busy = new Color(1f, 0.74f, 0.18f);
        static readonly Color Grey = new Color(0.5f, 0.55f, 0.7f);

        /// <summary>The track everybody sees right now (null without a catalog).</summary>
        public TrackDefinition Track
        {
            get
            {
                ContentCatalog catalog = RaceSelection.Catalog;
                int index = OnlineSession.Settings.trackIndex;
                return catalog != null && index >= 0 && index < catalog.tracks.Count ? catalog.tracks[index] : null;
            }
        }

        /// <summary>Copies <paramref name="trackPanel"/> into a hidden lobby page next to it.</summary>
        public static OnlineLobbyPage Create(MainMenu menu, GameObject trackPanel)
        {
            if (trackPanel == null) return null;
            GameObject copy = Instantiate(trackPanel, trackPanel.transform.parent);
            copy.name = "Online Panel";
            copy.SetActive(false);
            var page = copy.AddComponent<OnlineLobbyPage>();
            page.menu = menu;
            page.Build(trackPanel.transform, menu);
            return page;
        }

        /// <summary>The part of the copy that sits where <paramref name="original"/> sits on the track page.</summary>
        T Twin<T>(Transform originalPanel, Component original) where T : Component
        {
            if (original == null || !original.transform.IsChildOf(originalPanel)) return null;
            string path = PathFrom(originalPanel, original.transform);
            Transform t = path.Length == 0 ? transform : transform.Find(path);
            return t != null ? t.GetComponent<T>() : null;
        }

        static string PathFrom(Transform root, Transform t)
        {
            string path = "";
            while (t != null && t != root)
            {
                path = path.Length == 0 ? t.name : t.name + "/" + path;
                t = t.parent;
            }
            return path;
        }

        static void Hide(Component c)
        {
            if (c != null) c.gameObject.SetActive(false);
        }

        void Build(Transform original, MainMenu m)
        {
            // Every button of the copy still calls the track page's methods: switch that off first
            foreach (MenuButton b in GetComponentsInChildren<MenuButton>(true)) MenuClone.DisableWiring(b);

            heading = Twin<Text>(original, m.leagueName);
            if (heading != null)
            {
                if (!heading.TryGetComponent(out LocalizedText lt)) lt = heading.gameObject.AddComponent<LocalizedText>();
                lt.key = "track.online"; // "ONLINE" instead of the league name
                lt.enabled = true;
                heading.color = Cyan;
            }
            Hide(Twin<Image>(original, m.leagueIcon));
            Hide(Twin<MenuButton>(original, m.leaguePrevButton));
            Hide(Twin<MenuButton>(original, m.leagueNextButton));
            Hide(Twin<Text>(original, m.trackInfo));
            Hide(Twin<Text>(original, m.trackPreviewMissing));
            Hide(Twin<Image>(original, m.trackBadge));

            trackName = Twin<Text>(original, m.trackName);
            status = Twin<Text>(original, m.trackDescription);
            bikeLabel = Twin<Text>(original, m.bikeLabel);
            trackPrev = Twin<MenuButton>(original, m.trackPrevButton);
            trackNext = Twin<MenuButton>(original, m.trackNextButton);
            bikePrev = Twin<MenuButton>(original, m.bikePrevButton);
            bikeNext = Twin<MenuButton>(original, m.bikeNextButton);
            readyButton = Twin<MenuButton>(original, m.goButton);
            MenuButton leave = null;
            Transform back = transform.Find("Back Button");
            if (back != null) leave = back.GetComponent<MenuButton>();

            if (trackPrev != null) trackPrev.onClick.AddListener(() => OnlineSession.ChangeTrack(-1));
            if (trackNext != null) trackNext.onClick.AddListener(() => OnlineSession.ChangeTrack(1));
            if (bikePrev != null) bikePrev.onClick.AddListener(() => ChangeBike(-1));
            if (bikeNext != null) bikeNext.onClick.AddListener(() => ChangeBike(1));
            if (readyButton != null)
            {
                readyButton.onClick.AddListener(OnlineSession.ToggleReady);
                MenuClone.SetLabel(readyButton, "online.ready", null);
            }
            if (leave != null)
            {
                leave.onClick.AddListener(Leave);
                MenuClone.SetLabel(leave, "online.leave", null);
            }

            // Laps row: like the bike row, just above it ("LAPS: 4  [-] [+]")
            Text best = Twin<Text>(original, m.trackBest);
            if (bikeLabel != null)
            {
                lapsText = Instantiate(bikeLabel, bikeLabel.transform.parent);
                lapsText.name = "Laps Label";
                lapsText.rectTransform.anchoredPosition = bikeLabel.rectTransform.anchoredPosition + new Vector2(0f, 62f);
                if (best != null) Hide(best);
            }
            else lapsText = best;
            if (bikePrev != null && bikeNext != null)
            {
                lapsMinus = CloneRowButton(bikePrev, "Laps Minus", "-", () => OnlineSession.ChangeLaps(-1));
                lapsPlus = CloneRowButton(bikeNext, "Laps Plus", "+", () => OnlineSession.ChangeLaps(1));
                // The bike row has arrows, the laps row -/+
                MenuClone.SetLabel(bikePrev, null, "<");
                MenuClone.SetLabel(bikeNext, null, ">");
            }

            BuildPlayerList(Twin<RawImage>(original, m.trackPreview));
        }

        MenuButton CloneRowButton(MenuButton template, string name, string text, UnityEngine.Events.UnityAction action)
        {
            var rt = (RectTransform)template.transform;
            return MenuClone.Button(template, (RectTransform)template.transform.parent, name,
                                    rt.anchoredPosition + new Vector2(0f, 62f), rt.sizeDelta, null, text, action);
        }

        /// <summary>Player rows in the frame of the preview picture: name, bike, state.</summary>
        void BuildPlayerList(RawImage frame)
        {
            int rows = Mathf.Clamp(RaceProfile.Central.onlineMaxPlayers, 2, 8);
            nameCells = new Text[rows];
            bikeCells = new Text[rows];
            stateCells = new Text[rows];
            if (frame == null) return;
            preview = frame;
            frame.texture = null;
            frame.color = new Color(0.06f, 0.06f, 0.12f, 1f);
            RectTransform box = frame.rectTransform;
            // A little wider than the picture, still clear of the track arrows
            box.sizeDelta = new Vector2(Mathf.Max(box.sizeDelta.x, 500f), box.sizeDelta.y);
            float width = box.sizeDelta.x - 30f, height = box.sizeDelta.y - 20f;
            float rowHeight = height / rows;
            int fontSize = Mathf.RoundToInt(Mathf.Min(30f, rowHeight * 0.62f));
            for (int i = 0; i < rows; i++)
            {
                float y = height * 0.5f - rowHeight * (i + 0.5f);
                nameCells[i] = Cell(box, "Name " + i, -width * 0.5f + width * 0.2f, y, width * 0.4f, rowHeight, fontSize, TextAnchor.MiddleLeft);
                bikeCells[i] = Cell(box, "Bike " + i, -width * 0.5f + width * 0.53f, y, width * 0.26f, rowHeight, fontSize, TextAnchor.MiddleLeft);
                stateCells[i] = Cell(box, "State " + i, width * 0.5f - width * 0.17f, y, width * 0.34f, rowHeight, fontSize, TextAnchor.MiddleRight);
            }
        }

        static Text Cell(RectTransform box, string name, float x, float y, float w, float h, int size, TextAnchor anchor)
        {
            Text t = MenuClone.Label(box, name, new Vector2(x, y), new Vector2(w, h), size, Color.white, anchor);
            // One line per cell; long names or long words in some languages shrink instead of running into the next column
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = size;
            return t;
        }

        void ChangeBike(int direction)
        {
            menu.ChangeBike(direction);
            OnlineSession.SetBike(RaceSelection.BikeIndex);
        }

        void Leave()
        {
            OnlineSession.Leave();
            menu.ShowMain();
        }

        /// <summary>Esc / B on the lobby page: leave.</summary>
        public void Back() => Leave();

        void OnEnable()
        {
            shownTrack = -1;
            Refresh();
        }

        void Update() => Refresh();

        void Refresh()
        {
            bool connected = OnlineSession.Connected;
            OnlineLobbyRules.Settings settings = OnlineSession.Settings;
            bool inLobby = connected && OnlineSession.Own.phase == OnlinePhase.Lobby;

            // Track
            TrackDefinition track = Track;
            if (settings.trackIndex != shownTrack)
            {
                bool first = shownTrack < 0;
                shownTrack = settings.trackIndex;
                menu.RefreshTrackModel();
                ShowPreview(track);
                if (!first && SoundProfile.Active.effects.announceTrackInMenu) AnnouncerVoice.SayTrackSoon(track);
            }
            SetText(trackName, track != null ? track.DisplayName.ToUpperInvariant() : Localization.Get("track.empty"));
            int laps = settings.laps > 0 ? settings.laps : RaceSettings.Laps;
            SetText(lapsText, Localization.Format("options.laps", laps));
            BikeDefinition bike = RaceSelection.Bike;
            SetText(bikeLabel, Localization.Format("track.bike", bike != null ? bike.DisplayName.ToUpperInvariant() : "-"));

            bool canChange = inLobby;
            SetVisible(trackPrev, canChange && RaceSelection.TrackCount > 1);
            SetVisible(trackNext, canChange && RaceSelection.TrackCount > 1);
            SetVisible(lapsMinus, canChange);
            SetVisible(lapsPlus, canChange);
            SetVisible(bikePrev, RaceSelection.BikeCount > 1);
            SetVisible(bikeNext, RaceSelection.BikeCount > 1);

            // READY: magenta (the suggested step) while not ready
            bool ready = OnlineSession.IsReady;
            SetVisible(readyButton, inLobby);
            if (readyButton != null)
            {
                string key = ready ? "online.unready" : "online.ready";
                if (readyButton.label != null && readyButton.label.TryGetComponent(out LocalizedText lt) && lt.key != key)
                    MenuClone.SetLabel(readyButton, key, null);
                if (readyButton.Selected == ready) readyButton.Selected = !ready;
            }

            RefreshPlayers(settings.stamp);
            RefreshStatus(settings.stamp, ready);
        }

        void RefreshPlayers(int stamp)
        {
            var records = OnlineSession.Records;
            int own = OnlineSession.LocalId;
            for (int i = 0; i < nameCells.Length; i++)
            {
                bool has = OnlineSession.Connected && i < records.Count;
                PlayerRecord r = has ? records[i] : default;
                string name = has ? OnlineSession.NameOf(r) + (r.id == own ? "  " + Localization.Get("online.you") : "") : "";
                SetText(nameCells[i], name);
                if (nameCells[i] != null) nameCells[i].color = has && r.id == own ? Cyan : Color.white;
                SetText(bikeCells[i], has ? BikeName(r.bikeIndex) : "");
                if (bikeCells[i] != null) bikeCells[i].color = Soft;

                string state = "";
                Color color = Grey;
                if (has)
                {
                    switch (r.phase)
                    {
                        case OnlinePhase.Lobby:
                            bool isReady = OnlineLobbyRules.IsReady(r, stamp);
                            state = Localization.Get(isReady ? "online.state.ready" : "online.state.choosing");
                            color = isReady ? ReadyGreen : Grey;
                            break;
                        case OnlinePhase.Results:
                            state = Localization.Get("online.state.results");
                            color = Busy;
                            break;
                        default:
                            state = Localization.Get("online.state.racing");
                            color = Busy;
                            break;
                    }
                }
                SetText(stateCells[i], state);
                if (stateCells[i] != null) stateCells[i].color = color;
            }
        }

        void RefreshStatus(int stamp, bool ready)
        {
            if (status == null) return;
            string key;
            Color color = Soft;
            switch (OnlineSession.Status)
            {
                case OnlineStatus.Connecting: key = "online.connecting"; break;
                case OnlineStatus.Connected:
                    var records = OnlineSession.Records;
                    bool someoneAway = false;
                    foreach (PlayerRecord r in records)
                        if (r.phase != OnlinePhase.Lobby && r.id != OnlineSession.LocalId) someoneAway = true;
                    if (OnlineSession.Own.phase != OnlinePhase.Lobby) { key = "online.starting"; color = ReadyGreen; }
                    else if (records.Count < 2) key = "online.waiting";
                    else if (someoneAway) { key = "online.waitback"; color = Busy; }
                    else if (!ready) { key = "online.pressready"; color = Cyan; }
                    else key = "online.waitready";
                    break;
                default: key = "online.failed"; color = new Color(1f, 0.3f, 0.3f); break;
            }
            SetText(status, Localization.Get(key));
            status.color = color;
        }

        /// <summary>The chosen track's picture, dimmed, behind the player list (dark plate when it has none).</summary>
        void ShowPreview(TrackDefinition track)
        {
            if (preview == null) return;
            Texture2D picture = track != null ? track.preview : null;
            preview.texture = picture;
            preview.color = picture != null ? PreviewTint : new Color(0.06f, 0.06f, 0.12f, 1f);
        }

        static string BikeName(int bikeIndex)
        {
            ContentCatalog catalog = RaceSelection.Catalog;
            if (catalog == null || bikeIndex < 0 || bikeIndex >= catalog.bikes.Count || catalog.bikes[bikeIndex] == null) return "";
            return catalog.bikes[bikeIndex].DisplayName.ToUpperInvariant();
        }

        static void SetText(Text t, string value)
        {
            if (t != null && t.text != value) t.text = value;
        }

        static void SetVisible(MenuButton button, bool visible)
        {
            if (button != null && button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
        }
    }
}
