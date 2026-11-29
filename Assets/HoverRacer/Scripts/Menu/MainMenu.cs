using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>
    /// Title screen logic: switches between the main panel and the options panel,
    /// starts the race and applies the language choice. The buttons call these methods
    /// through their onClick events (see the MenuButton components in the Inspector).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public GameObject mainPanel;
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

        [Tooltip("Scene loaded by 'Start race' (must be in File > Build Profiles)")]
        public string raceScene = "StarterTrack";

        void OnEnable() => Localization.Changed += RefreshLanguageButtons;
        void OnDisable() => Localization.Changed -= RefreshLanguageButtons;

        void Start()
        {
            ShowMain();
            RefreshLanguageButtons();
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

            if (sensorPanel != null && sensorPanel.activeSelf) RefreshCadence();
        }

        public void StartRace()
        {
            if (!Application.CanStreamedLevelBeLoaded(raceScene))
            {
                Debug.LogWarning($"[HoverRacer] Scene '{raceScene}' is not in the build list. Run 'HoverRacer/Build Starter Scene' first.");
                return;
            }
            SceneManager.LoadScene(raceScene);
        }

        public void ShowMain()
        {
            CloseLanguageList();
            if (mainPanel != null) mainPanel.SetActive(true);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (sensorPanel != null) sensorPanel.SetActive(false);
        }

        public void ShowOptions()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(true);
            if (sensorPanel != null) sensorPanel.SetActive(false);
            CloseLanguageList();
            RefreshLanguageButtons();
            RefreshLaps();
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
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (sensorPanel != null) sensorPanel.SetActive(true);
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
