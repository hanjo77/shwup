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

        [Header("Language buttons")]
        public MenuButton germanButton;
        public MenuButton englishButton;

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
            if (back && optionsPanel != null && optionsPanel.activeSelf) ShowMain();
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
            if (mainPanel != null) mainPanel.SetActive(true);
            if (optionsPanel != null) optionsPanel.SetActive(false);
        }

        public void ShowOptions()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(true);
            RefreshLanguageButtons();
        }

        /// <summary>Called by the language buttons with the <see cref="Language"/> value as int.</summary>
        public void SetLanguage(int language) => Localization.Current = (Language)language;

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void RefreshLanguageButtons()
        {
            if (germanButton != null) germanButton.Selected = Localization.Current == Language.German;
            if (englishButton != null) englishButton.Selected = Localization.Current == Language.English;
        }
    }
}
