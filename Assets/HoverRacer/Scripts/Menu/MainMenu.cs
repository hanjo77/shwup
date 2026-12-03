using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>
    /// Title screen logic: switches between the main panel, the track selection and the options,
    /// starts the race on the chosen track and applies the language choice. The buttons call these methods
    /// through their onClick events (see the MenuButton components in the Inspector).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public GameObject mainPanel;
        [Tooltip("Track and bike choice, opened by 'Start race'")]
        public GameObject trackPanel;
        public GameObject optionsPanel;
        [Tooltip("Sub-page of the options for the cadence sensor")]
        public GameObject sensorPanel;

        [Header("Language dropdown")]
        [Tooltip("Shows the current language; opens/closes the list")]
        public MenuButton languageDropdown;
        [Tooltip("The list that pops up under the dropdown button")]
        public GameObject languageList;
        [Tooltip("One button per language, in Language enum order")]
        public MenuButton[] languageItems;

        [Header("Race")]
        [Tooltip("Shows 'laps: X'")]
        public UnityEngine.UI.Text lapsLabel;
        [Tooltip("Switches the player's own body on the bike on/off")]
        public MenuButton playerBodyButton;
        [Tooltip("Shows 'music: 60 %'")]
        public UnityEngine.UI.Text musicLabel;
        [Tooltip("Shows 'effects: 80 %'")]
        public UnityEngine.UI.Text effectsLabel;
        [Tooltip("Switches the camera shake on hits on/off (off by default)")]
        public MenuButton cameraShakeButton;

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

        [Header("Cadence sensor")]
        [Tooltip("Switches the Bluetooth cadence sensor on/off")]
        public MenuButton cadenceToggleButton;
        [Tooltip("Forgets the paired sensor and connects to the next one found")]
        public MenuButton cadenceSearchButton;
        [Tooltip("Shows the connection state and the current cadence")]
        public UnityEngine.UI.Text cadenceStatus;
        [Tooltip("One button per found Bluetooth device (hidden when unused)")]
        public MenuButton[] cadenceDeviceButtons = new MenuButton[0];
        [Tooltip("Shows 'thrust from X rpm'")]
        public UnityEngine.UI.Text zeroThrustLabel;
        [Tooltip("Shows 'full throttle at X rpm'")]
        public UnityEngine.UI.Text fullThrustLabel;

        [Tooltip("Fallback scene for 'Go!' when the content catalog has no tracks (must be in File > Build Profiles)")]
        public string raceScene = "StarterTrack";

        void OnEnable() => Localization.Changed += OnLanguageChanged;
        void OnDisable() => Localization.Changed -= OnLanguageChanged;

        void Start()
        {
            ShowMain();
            RefreshLanguageButtons();
            ShowChosenBikeModel();
        }

        void OnLanguageChanged()
        {
            RefreshLanguageButtons();
            RefreshTrackSelect();
            RefreshPlayerBody();
        }

        void Update()
        {
            // Esc / gamepad B goes back from the options
            bool back = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) back = true;
            if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) back = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) back = true;
#endif
            if (back && IsLanguageListOpen) CloseLanguageList();
            else if (back && sensorPanel != null && sensorPanel.activeSelf) ShowOptions();
            else if (back && optionsPanel != null && optionsPanel.activeSelf) ShowMain();
            else if (back && trackPanel != null && trackPanel.activeSelf) ShowMain();

            if (sensorPanel != null && sensorPanel.activeSelf) RefreshCadence();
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
            CloseLanguageList();
            foreach (GameObject p in new[] { mainPanel, trackPanel, optionsPanel, sensorPanel })
                if (p != null) p.SetActive(p == panel);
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
            if (trackDescription != null) trackDescription.text = track != null ? track.Description : "";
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

        public void ShowOptions()
        {
            ShowPanel(optionsPanel);
            RefreshLanguageButtons();
            RefreshLaps();
            RefreshPlayerBody();
            RefreshCameraShake();
            RefreshVolumes();
        }

        /// <summary>Called by the - / + buttons of the music volume with -1 or +1.</summary>
        public void ChangeMusicVolume(int direction)
        {
            SoundSettings.MusicVolume = SoundSettings.Step(SoundSettings.MusicVolume, direction);
            RefreshVolumes();
        }

        /// <summary>Called by the - / + buttons of the effects volume with -1 or +1 (plays a sample).</summary>
        public void ChangeEffectsVolume(int direction)
        {
            SoundSettings.EffectsVolume = SoundSettings.Step(SoundSettings.EffectsVolume, direction);
            RefreshVolumes();
            GameAudio.PlayEffect(SoundProfile.Active.Jingle, 1f, SoundProfile.Active.effects.menuClickPitch);
        }

        void RefreshVolumes()
        {
            if (musicLabel != null) musicLabel.text = Localization.Format("options.music", Mathf.RoundToInt(SoundSettings.MusicVolume * 100f));
            if (effectsLabel != null) effectsLabel.text = Localization.Format("options.effects", Mathf.RoundToInt(SoundSettings.EffectsVolume * 100f));
        }

        /// <summary>Called by the "camera shake" button.</summary>
        public void ToggleCameraShake()
        {
            ComfortSettings.CameraShake = !ComfortSettings.CameraShake;
            RefreshCameraShake();
        }

        void RefreshCameraShake()
        {
            if (cameraShakeButton == null) return;
            bool on = ComfortSettings.CameraShake;
            cameraShakeButton.Selected = on;
            if (cameraShakeButton.label != null) cameraShakeButton.label.text = Localization.Get(on ? "options.shake.on" : "options.shake.off");
        }

        /// <summary>Called by the "my body" button.</summary>
        public void TogglePlayerBody()
        {
            RiderSettings.ShowPlayerBody = !RiderSettings.ShowPlayerBody;
            RefreshPlayerBody();
        }

        void RefreshPlayerBody()
        {
            if (playerBodyButton == null) return;
            bool on = RiderSettings.ShowPlayerBody;
            playerBodyButton.Selected = on;
            if (playerBodyButton.label != null) playerBodyButton.label.text = Localization.Get(on ? "options.body.on" : "options.body.off");
        }

        /// <summary>Called by the - / + buttons of the lap count with -1 or +1.</summary>
        public void ChangeLaps(int direction)
        {
            RaceSettings.Laps += direction;
            RefreshLaps();
        }

        void RefreshLaps()
        {
            if (lapsLabel != null) lapsLabel.text = Localization.Format("options.laps", RaceSettings.Laps);
        }

        /// <summary>Opens the cadence sensor page (from the options).</summary>
        public void ShowSensor()
        {
            ShowPanel(sensorPanel);
            RefreshCadence();
        }

        /// <summary>Called by the items of the language list with the <see cref="Language"/> value as int.</summary>
        public void SetLanguage(int language)
        {
            Localization.Current = (Language)language;
            CloseLanguageList();
        }

        bool IsLanguageListOpen => languageList != null && languageList.activeSelf;

        /// <summary>Called by the dropdown button.</summary>
        public void ToggleLanguageList()
        {
            if (languageList == null) return;
            languageList.SetActive(!languageList.activeSelf);
            RefreshLanguageButtons();
        }

        public void CloseLanguageList()
        {
            if (languageList != null) languageList.SetActive(false);
            RefreshLanguageButtons();
        }

        /// <summary>Called by the sensor on/off button.</summary>
        public void ToggleCadenceSensor() => CadenceSensor.Instance.SetEnabled(!CadenceSensor.Enabled);

        /// <summary>Called by the "search again" button.</summary>
        public void SearchNewCadenceSensor() => CadenceSensor.Instance.SearchNewSensor();

        /// <summary>Called by the device buttons with their index in the list.</summary>
        public void SelectCadenceDevice(int index)
        {
            var devices = CadenceSensor.Instance.FoundDevices;
            if (index >= 0 && index < devices.Count) CadenceSensor.Instance.ConnectTo(devices[index]);
        }

        /// <summary>Called by the - / + buttons of "thrust from" with -1 or +1.</summary>
        public void ChangeZeroThrust(int direction) => CadenceSettings.ZeroThrustRpm += direction * CadenceSettings.Step;

        /// <summary>Called by the - / + buttons of "full throttle at" with -1 or +1.</summary>
        public void ChangeFullThrust(int direction) => CadenceSettings.FullThrustRpm += direction * CadenceSettings.Step;

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Updates the sensor page (every frame while it is open: the cadence and the device list change).</summary>
        void RefreshCadence()
        {
            bool on = CadenceSensor.Enabled;
            if (cadenceToggleButton != null)
            {
                cadenceToggleButton.Selected = on;
                if (cadenceToggleButton.label != null)
                    cadenceToggleButton.label.text = Localization.Get(on ? "options.cadence.on" : "options.cadence.off");
            }
            if (cadenceSearchButton != null) cadenceSearchButton.gameObject.SetActive(on);
            if (zeroThrustLabel != null) zeroThrustLabel.text = Localization.Format("cadence.zero", CadenceSettings.ZeroThrustRpm);
            if (fullThrustLabel != null) fullThrustLabel.text = Localization.Format("cadence.full", CadenceSettings.FullThrustRpm);

            // Device list: everything found nearby, standard cadence sensors first; the remembered one is highlighted
            var devices = on ? CadenceSensor.Instance.FoundDevices : null;
            string saved = CadenceSensor.SavedAddress;
            for (int i = 0; i < cadenceDeviceButtons.Length; i++)
            {
                MenuButton b = cadenceDeviceButtons[i];
                if (b == null) continue;
                bool show = devices != null && i < devices.Count;
                b.gameObject.SetActive(show);
                if (!show) continue;
                CadenceDevice d = devices[i];
                b.Selected = d.Address == saved;
                if (b.label != null) b.label.text = d.HasCsc ? Localization.Format("cadence.device.csc", d.Name) : d.Name;
            }

            if (cadenceStatus == null) return;
            if (!on) { cadenceStatus.text = Localization.Get("cadence.off"); return; }
            CadenceSensor sensor = CadenceSensor.Instance;
            cadenceStatus.text = sensor.State switch
            {
                CadenceSensorState.Unsupported => Localization.Get("cadence.unsupported"),
                CadenceSensorState.NoPermission => Localization.Get("cadence.permission"),
                CadenceSensorState.BluetoothOff => Localization.Get("cadence.bluetoothoff"),
                CadenceSensorState.Connecting => Localization.Format("cadence.connecting", sensor.DeviceName),
                CadenceSensorState.Connected => Localization.Format("cadence.connected", sensor.DeviceName, Mathf.RoundToInt(sensor.Rpm)),
                CadenceSensorState.ConnectedUnknown => Localization.Format("cadence.unknown", sensor.DeviceName),
                CadenceSensorState.Off => Localization.Get("cadence.off"),
                _ => Localization.Format("cadence.searching", sensor.SeenDeviceCount),
            };
        }

        void RefreshLanguageButtons()
        {
            RefreshLaps();
            Language current = Localization.Current;
            if (languageDropdown != null)
            {
                languageDropdown.Selected = IsLanguageListOpen;
                if (languageDropdown.label != null)
                    languageDropdown.label.text = Localization.NativeName(current).ToUpperInvariant() + (IsLanguageListOpen ? "  ▲" : "  ▼");
            }
            if (languageItems == null) return;
            for (int i = 0; i < languageItems.Length; i++)
                if (languageItems[i] != null) languageItems[i].Selected = i == (int)current;
        }
    }
}
