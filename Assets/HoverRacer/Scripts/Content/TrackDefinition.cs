using UnityEngine;

namespace HoverRacer
{
    /// <summary>How demanding a track is. Shown as a label in the track menu.</summary>
    public enum TrackDifficulty { None, Easy, Medium, Hard }

    /// <summary>
    /// One selectable track: which scene to load and how it is shown in the track menu.
    /// Create one with "HoverRacer/Register Open Scene as Track" (or Assets > Create > HoverRacer > Track Definition)
    /// and drag it into the <see cref="ContentCatalog"/> (Assets/HoverRacer/Resources/ContentCatalog).
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Track Definition", fileName = "NewTrack")]
    public class TrackDefinition : ScriptableObject
    {
        [Tooltip("Stable id used to remember the player's choice. Empty = the asset name (renaming the asset then forgets the choice)")]
        public string id;

        [Header("Shown in the menu")]
        [Tooltip("Name shown in the track menu (used when 'Name Key' is empty or unknown)")]
        public string displayName = "New Track";
        [Tooltip("Optional StringTable key for a translated name, e.g. 'track.starter.name'")]
        public string nameKey;
        [Tooltip("Short line under the name")]
        [TextArea(1, 3)] public string description;
        [Tooltip("Optional StringTable key for a translated description")]
        public string descriptionKey;
        [Tooltip("Shown in front of the description in the track menu (None = no label)")]
        public TrackDifficulty difficulty = TrackDifficulty.None;
        [Tooltip("Preview picture (16:9 works best). 'Register Open Scene as Track' captures one from the Scene view")]
        public Texture2D preview;

        [Header("Race")]
        [Tooltip("Scene loaded for this track (must be in File > Build Profiles)")]
        public string sceneName;
        [Tooltip("Laps on this track. 0 = use the lap count from the options menu")]
        [Min(0)] public int laps = 0;
        [Tooltip("Own race rules and values for this track (grid, intro flyover, countdown, respawn ...). " +
                 "Empty = the central Resources/RaceProfile (menu 'HoverRacer/Race Profile Override for Open Track' makes a copy to change)")]
        public RaceProfile raceOverride;

        [Header("Menu model (baked)")]
        [Tooltip("Shape of the track for the spinning model in the menu. Filled by 'HoverRacer/Bake Track Models for Menu' - re-bake after spline edits")]
        public TrackLayout layout = new TrackLayout();

        public string Id => string.IsNullOrEmpty(id) ? name : id;

        public string DisplayName => Localized(nameKey, displayName);
        public string Description => Localized(descriptionKey, description);

        /// <summary>Translated difficulty label ("EASY", "LEICHT", ...), or "" when none is set.</summary>
        public string DifficultyLabel => DifficultyKey(difficulty) is string key ? Localization.Get(key) : "";

        /// <summary>StringTable key of a difficulty, or null for <see cref="TrackDifficulty.None"/>.</summary>
        public static string DifficultyKey(TrackDifficulty difficulty) => difficulty switch
        {
            TrackDifficulty.Easy => "track.difficulty.easy",
            TrackDifficulty.Medium => "track.difficulty.medium",
            TrackDifficulty.Hard => "track.difficulty.hard",
            _ => null
        };

        /// <summary>Laps actually driven on this track (own value or the options setting).</summary>
        public int Laps => laps > 0 ? laps : RaceSettings.Laps;

        internal static string Localized(string key, string fallback)
        {
            if (!string.IsNullOrEmpty(key))
            {
                string text = StringTable.Lookup(key, Localization.Current);
                if (text != null) return text;
            }
            return fallback ?? "";
        }
    }

    /// <summary>
    /// The track's shape as plain points (sampled from the spline in the editor), so the menu can draw a small
    /// model of it without loading the track scene. Positions are in the track scene's world space.
    /// </summary>
    [System.Serializable]
    public class TrackLayout
    {
        public bool closed = true;
        [Tooltip("Road centre at each sample")]
        public Vector3[] centre = new Vector3[0];
        [Tooltip("Half the road width, pointing right")]
        public Vector3[] right = new Vector3[0];
        [Tooltip("Road normal (including banking)")]
        public Vector3[] up = new Vector3[0];
        [Tooltip("False where the sample lies in a jump gap (no road)")]
        public bool[] road = new bool[0];

        public bool IsValid => centre != null && centre.Length >= 4 && right != null && right.Length == centre.Length &&
                               up != null && up.Length == centre.Length && road != null && road.Length == centre.Length;
    }
}
