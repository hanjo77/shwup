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

        [Header("Language dropdown")]
        [Tooltip("Shows the current language; opens/closes the list")]
        public MenuButton languageDropdown;
        [Tooltip("The list that pops up under the dropdown button")]
        public GameObject languageList;
        [Tooltip("One button per language, in Language enum order")]
        public MenuButton[] languageItems;

        [Header("Cadence sensor")]
        [Tooltip("Switches the Bluetooth cadence sensor on/off")]
        public MenuButton cadenceToggleButton;
        [Tooltip("Forgets the paired sensor and connects to the next one found")]
        public MenuButton cadenceSearchButton;
        [Tooltip("Shows the connection state and the current cadence")]
        public UnityEngine.UI.Text cadenceStatus;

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
            else if (back && optionsPanel != null && optionsPanel.activeSelf) ShowMain();

            if (optionsPanel != null && optionsPanel.activeSelf) RefreshCadence();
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
        }

        public void ShowOptions()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(true);
            CloseLanguageList();
            RefreshLanguageButtons();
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

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Updates the sensor button and status line (every frame while the options are open, the cadence changes).</summary>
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
                CadenceSensorState.Off => Localization.Get("cadence.off"),
                _ => Localization.Get("cadence.searching"),
            };
        }

        void RefreshLanguageButtons()
        {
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
