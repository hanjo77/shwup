using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// <summary>
    /// "Test drive" from Options > Controls: the Starter Track scene in practice mode, to set up the steering while
    /// really riding (VR lean or phone tilt / head). No opponents, no extras, no energy, no countdown, no finish;
    /// the Controls options float next to the rider (VR, clicked with the controller lasers) or sit on the screen
    /// (phone) - see <see cref="TestDriveOverlay"/>. Leaving goes back to the main menu's Controls tab.
    /// </summary>
    public static class TestDriveMode
    {
        /// <summary>Catalog id of the track used for the test drive.</summary>
        public const string TrackId = "starter";
        const string FallbackScene = "StarterTrack";

        /// <summary>True from <see cref="Begin"/> until the main menu is back (the race scene reads it).</summary>
        public static bool Active { get; private set; }

        /// <summary>Scene of the test drive track (catalog entry with <see cref="TrackId"/>, else the Starter Track scene).</summary>
        public static string SceneName
        {
            get
            {
                ContentCatalog catalog = RaceSelection.Catalog;
                if (catalog != null)
                    foreach (TrackDefinition track in catalog.tracks)
                        if (track != null && track.Id == TrackId && !string.IsNullOrEmpty(track.sceneName)) return track.sceneName;
                return FallbackScene;
            }
        }

        /// <summary>Loads the test drive (button in Options > Controls).</summary>
        public static void Begin()
        {
            string scene = SceneName;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"[HoverRacer] Test drive: scene '{scene}' is not in the build list.");
                return;
            }
            Active = true;
            SceneManager.LoadScene(scene);
        }

        /// <summary>Ends the test drive and opens the main menu on the Controls options.</summary>
        public static void Leave(string menuScene)
        {
            Active = false;
            if (!Application.CanStreamedLevelBeLoaded(menuScene)) return;
            MainMenu.OpenControlsOnLoad = true;
            SceneManager.LoadScene(menuScene);
        }

        /// <summary>The main menu calls this: whatever way the player came back, the test drive is over.</summary>
        public static void End() => Active = false;
    }
}
