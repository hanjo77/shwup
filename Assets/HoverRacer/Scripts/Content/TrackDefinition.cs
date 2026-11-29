using UnityEngine;

namespace HoverRacer
{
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
        [Tooltip("Preview picture (16:9 works best). 'Register Open Scene as Track' captures one from the Scene view")]
        public Texture2D preview;

        [Header("Race")]
        [Tooltip("Scene loaded for this track (must be in File > Build Profiles)")]
        public string sceneName;
        [Tooltip("Laps on this track. 0 = use the lap count from the options menu")]
        [Min(0)] public int laps = 0;

        public string Id => string.IsNullOrEmpty(id) ? name : id;

        public string DisplayName => Localized(nameKey, displayName);
        public string Description => Localized(descriptionKey, description);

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
}
