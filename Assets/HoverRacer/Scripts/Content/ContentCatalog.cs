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
        [Tooltip("Bikes the player can choose in the menu")]
        public List<BikeDefinition> bikes = new List<BikeDefinition>();
        [Tooltip("Bikes of the AI opponents: opponent 1 gets entry 1, opponent 2 entry 2 ... and the list repeats " +
                 "when there are more opponents than entries. Empty list or empty slot = keep the model from the race scene")]
        public List<BikeDefinition> opponentBikes = new List<BikeDefinition>();
        [Tooltip("Extras the pickup pads hand out (Item Definitions). Empty = the built-in Turbo, Shield and Autopilot")]
        public List<ItemDefinition> items = new List<ItemDefinition>();

        [Header("Leagues and unlocking")]
        [Tooltip("Leagues (AI difficulties) from easy to hard. All leagues use the tracks above, in that order. " +
                 "Empty = the built-in Spark / Bolt / Nova leagues")]
        public List<LeagueDefinition> leagues = new List<LeagueDefinition>();
        [Tooltip("Place needed on a track to unlock the next track of the same league (1 = only a win counts). " +
                 "A league can override it. Finishing the last track this way unlocks the next league")]
        [Min(1)] public int unlockPlace = 3;
        [Tooltip("Testing: everything is unlocked (leagues and tracks), progress is still recorded")]
        public bool unlockEverything = false;

        List<LeagueDefinition> builtInLeagues;

        /// <summary>The leagues in use: the list above, or the built-in three when it has no entries.</summary>
        public List<LeagueDefinition> Leagues
        {
            get
            {
                if (leagues.Exists(l => l != null)) return leagues;
                // The built-in leagues live only in memory. Unity can destroy them behind our back (e.g. when the
                // editor leaves play mode without a domain reload); a destroyed one compares equal to null,
                // which made the menu and the race see "no league" - so build them again when that happened.
                if (builtInLeagues == null || builtInLeagues.Exists(l => l == null))
                    builtInLeagues = LeagueDefinition.CreateDefaults();
                return builtInLeagues;
            }
        }

        /// <summary>Index of the league with this id, or 0 when it is gone.</summary>
        public int IndexOfLeague(string id) => IndexOf(Leagues, l => l.Id == id);

        /// <summary>Index of the track with this id, or 0 when it is gone (e.g. the asset was deleted).</summary>
        public int IndexOfTrack(string id) => IndexOf(tracks, t => t.Id == id);

        /// <summary>Index of the bike with this id, or 0 when it is gone.</summary>
        public int IndexOfBike(string id) => IndexOf(bikes, b => b.Id == id);

        /// <summary>Bike for the AI opponent with this index (repeats through the list), or null to keep the scene's bike.</summary>
        public BikeDefinition OpponentBike(int opponentIndex) =>
            opponentBikes.Count > 0 ? opponentBikes[Wrap(opponentIndex, opponentBikes.Count)] : null;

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
