using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The list of everything the player can choose in the menu: tracks and bikes.
    /// There is exactly one, at Assets/HoverRacer/Resources/ContentCatalog.asset, so every scene can load it
    /// (see <see cref="RaceSelection"/>). To add a track or bike, drag its definition into the lists below -
    /// the order here is the order in the menu.
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Content Catalog", fileName = "ContentCatalog")]
    public class ContentCatalog : ScriptableObject
    {
        /// <summary>Path inside a Resources folder (without extension).</summary>
        public const string ResourcePath = "ContentCatalog";

        public List<TrackDefinition> tracks = new List<TrackDefinition>();
        public List<BikeDefinition> bikes = new List<BikeDefinition>();

        /// <summary>Index of the track with this id, or 0 when it is gone (e.g. the asset was deleted).</summary>
        public int IndexOfTrack(string id) => IndexOf(tracks, t => t.Id == id);

        /// <summary>Index of the bike with this id, or 0 when it is gone.</summary>
        public int IndexOfBike(string id) => IndexOf(bikes, b => b.Id == id);

        /// <summary>The track that loads the given scene, or null (used by the race scene to find its own settings).</summary>
        public TrackDefinition FindTrackByScene(string sceneName)
        {
            foreach (TrackDefinition t in tracks)
                if (t != null && t.sceneName == sceneName) return t;
            return null;
        }

        /// <summary>Wraps an index around, so "next" after the last entry is the first one again. Returns 0 for empty lists.</summary>
        public static int Wrap(int index, int count) => count <= 0 ? 0 : ((index % count) + count) % count;

        static int IndexOf<T>(List<T> list, System.Predicate<T> match) where T : Object
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && match(list[i])) return i;
            return 0;
        }
    }
}
