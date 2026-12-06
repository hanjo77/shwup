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

        [Tooltip("Fallback scene for 'Go!' when the content catalog has no tracks (must be in File > Build Profiles)")]
        public string raceScene = "StarterTrack";

        OptionsMenu options;
        GameObject optionsScreen; // flat mode: the options are a screen overlay, like in the pause menu

        void OnEnable() => Localization.Changed += OnLanguageChanged;
        void OnDisable() => Localization.Changed -= OnLanguageChanged;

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
            ShowMain();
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
        }

        /// <summary>Called by "Go!": loads the scene of the chosen track.</summary>
        public void StartRace()
        {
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
            foreach (GameObject p in new[] { mainPanel, trackPanel, optionsPanel })
                if (p != null) p.SetActive(p == panel);
            if (optionsScreen != null) optionsScreen.SetActive(panel == optionsPanel);
        }

        public void ShowMain() => ShowPanel(mainPanel);

        /// <summary>Called by "Start race": opens the track and bike choice.</summary>
        public void ShowTrackSelect()
        {
            ShowPanel(trackPanel);
            RefreshTrackSelect();
        }

        /// <summary>Called by the track arrow buttons with -1 or +1.</summary>
        public void ChangeTrack(int direction)
        {
            RaceSelection.TrackIndex += direction;
            RefreshTrackSelect();
        }

        /// <summary>Called by the bike arrow buttons with -1 or +1.</summary>
        public void ChangeBike(int direction)
        {
            RaceSelection.BikeIndex += direction;
            ShowChosenBikeModel();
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

            TrackDefinition track = RaceSelection.Track;
            int trackCount = RaceSelection.TrackCount;
            Texture2D preview = track != null ? track.preview : null;
            if (trackPreview != null)
            {
                trackPreview.texture = preview;
                // Without a picture the RawImage would be a white box - dim it to a dark plate instead
                trackPreview.color = preview != null ? Color.white : new Color(0.06f, 0.06f, 0.12f);
            }
            if (trackPreviewMissing != null) trackPreviewMissing.gameObject.SetActive(preview == null);
            if (trackName != null) trackName.text = track != null ? track.DisplayName.ToUpperInvariant() : Localization.Get("track.empty");
            if (trackDescription != null)
            {
                string label = track != null ? track.DifficultyLabel : "";
                string description = track != null ? track.Description : "";
                trackDescription.text = string.IsNullOrEmpty(label) ? description
                    : string.IsNullOrEmpty(description) ? label : label + "  ·  " + description;
            }
            if (trackInfo != null)
            {
                int laps = track != null ? track.Laps : RaceSettings.Laps;
                trackInfo.text = Localization.Format("track.counter", RaceSelection.TrackIndex + 1, Mathf.Max(1, trackCount)) +
                                 "  ·  " + Localization.Format("options.laps", laps);
            }

            BikeDefinition bike = RaceSelection.Bike;
            if (bikeLabel != null) bikeLabel.text = Localization.Format("track.bike", bike != null ? bike.DisplayName.ToUpperInvariant() : "-");

            SetVisible(trackPrevButton, trackCount > 1);
            SetVisible(trackNextButton, trackCount > 1);
            SetVisible(bikePrevButton, RaceSelection.BikeCount > 1);
            SetVisible(bikeNextButton, RaceSelection.BikeCount > 1);
        }

        static void SetVisible(MenuButton button, bool visible)
        {
            if (button != null) button.gameObject.SetActive(visible);
        }

        /// <summary>Called by "Options": the shared, tabbed options page (the same as in the phone's pause menu).</summary>
        public void ShowOptions() => ShowPanel(optionsPanel);

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
