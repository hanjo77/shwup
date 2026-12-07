using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// One league = one AI difficulty. All leagues race on the same tracks (in the order of the
    /// <see cref="ContentCatalog"/>), but the opponents drive differently.
    ///
    /// The values here do not replace the opponents' own settings in the race scene, they scale them:
    /// the three opponents keep their individual character (one a bit faster, one a bit braver ...),
    /// the league only makes the whole field calmer or fiercer. All scales at 1 and the extras at their
    /// defaults = exactly the AI as it is built in the scene (that is the middle league).
    ///
    /// Without leagues in the catalog the three built-in ones from <see cref="CreateDefaults"/> are used.
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/League Definition", fileName = "NewLeague")]
    public class LeagueDefinition : ScriptableObject
    {
        [Tooltip("Stable id used for the saved progress. Empty = the asset name (renaming the asset then forgets the progress!)")]
        public string id;

        [Header("Shown in the menu")]
        [Tooltip("Name shown in the menu (used when 'Name Key' is empty or unknown)")]
        public string displayName = "New League";
        [Tooltip("Optional StringTable key for a translated name, e.g. 'league.spark'")]
        public string nameKey;
        [Tooltip("Colour of the league name in the menu")]
        public Color color = new Color(0.1f, 0.9f, 1f);
        [Tooltip("Icon next to the name (white line icon, tinted with the colour above). " +
                 "Empty = Resources/ItemIcons/League_<id>.png (spark, bolt and nova are built in)")]
        public Sprite icon;

        [Header("Unlocking")]
        [Tooltip("Place needed on a track to unlock the next one. 0 = use 'Unlock Place' of the Content Catalog")]
        [Min(0)] public int unlockPlace = 0;

        [Header("Speed class (all bikes, the player's too)")]
        [Tooltip("Top speed and thrust of every bike in this league. 0.85 = 15% slower than the bike's profile, 1.15 = 15% faster")]
        [Range(0.6f, 1.5f)] public float speedClass = 1f;
        [Tooltip("Turn rate grows with the speed class by this share, so faster leagues stay drivable " +
                 "(0 = same steering everywhere, 1 = steering grows as much as the speed)")]
        [Range(0f, 1f)] public float steerFollowsSpeed = 0.5f;

        [Header("Driving (scales the opponents' own values)")]
        [Tooltip("Top speed on straights. 0.9 = 10% slower than in the scene")]
        [Range(0.7f, 1.2f)] public float speedScale = 1f;
        [Tooltip("How fast they dare to take turns. Lower = brake earlier and more")]
        [Range(0.7f, 1.3f)] public float cornerScale = 1f;
        [Tooltip("How late they brake. Lower = brake earlier")]
        [Range(0.5f, 1.5f)] public float brakingScale = 1f;
        [Tooltip("Reaction time at the start. 2 = twice as slow off the line")]
        [Range(0.2f, 3f)] public float launchDelayScale = 1f;
        [Tooltip("Catch-up (rubber banding). Higher = they wait more for you when ahead, push more when behind. 0 = off")]
        [Range(0f, 3f)] public float rubberBandScale = 1f;

        [Header("Aggressiveness")]
        [Tooltip("Sideways gap they keep when passing. Lower = they squeeze past closely")]
        [Range(0.3f, 2f)] public float passingGapScale = 1f;
        [Tooltip("Blocking: an opponent just in front of you moves into your line (0 = never, 1 = hard). " +
                 "They only steer - the player is never pushed by the game itself")]
        [Range(0f, 1f)] public float blocking = 0f;

        [Header("Extras")]
        [Tooltip("How long they think before using an extra. 2 = twice as long")]
        [Range(0.2f, 4f)] public float itemReactionScale = 1f;
        [Tooltip("Chance that they fire a missile or shockwave at all (otherwise they turn it into energy)")]
        [Range(0f, 1f)] public float weaponUse = 1f;
        [Tooltip("Turbo also on gentle turns, not only on straights (1 = very daring)")]
        [Range(0f, 1f)] public float turboDaring = 0f;
        [Tooltip("Chance that they save a missile or shockwave for YOU instead of firing at whoever is near " +
                 "(0 = anybody, 1 = always hunt the player; after a while they fire at anybody anyway)")]
        [Range(0f, 1f)] public float targetPlayer = 0f;

        [Header("Steering fuzziness")]
        [Tooltip("Slow drifting across the track. 1 = as in the scene, 0 = they stick to their lane, 2 = twice as much")]
        [Range(0f, 2f)] public float laneWanderScale = 1f;
        [Tooltip("Quick, small sway of their steering (m to the side). 0 = clean line, 1.5 = clearly wobbly")]
        [Range(0f, 3f)] public float steerWobble = 0f;
        [Tooltip("Steering reaction delay (s). 0 = instant, 0.15 = a bit sluggish, they swing a little wide after turns")]
        [Range(0f, 0.3f)] public float steerDelay = 0f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;

        /// <summary>The league's icon (own sprite or the built-in one for its id), or null.</summary>
        public Sprite Icon => icon != null ? icon : ItemIcons.Get("League_" + Id);

        /// <summary>Translated name ("SPARK LEAGUE", "FUNKEN-LIGA" ...).</summary>
        public string DisplayName => TrackDefinition.Localized(nameKey, displayName);

        /// <summary>Place needed to unlock the next track (own value or the catalog's).</summary>
        public int UnlockPlace(ContentCatalog catalog) =>
            unlockPlace > 0 ? unlockPlace : catalog != null ? Mathf.Max(1, catalog.unlockPlace) : 3;

        /// <summary>
        /// Puts this league's driving style onto an opponent. Call it once per race, before the start
        /// (the values are multiplied, so calling it twice would apply them twice).
        /// </summary>
        public void ApplyTo(AIDriver ai)
        {
            if (ai == null) return;
            ai.speedFactor = Mathf.Clamp(ai.speedFactor * speedScale, 0.5f, 1.1f);
            ai.cornerMargin = Mathf.Clamp(ai.cornerMargin * cornerScale, 0.3f, 1f);
            ai.brakingDecel *= brakingScale;
            ai.launchDelay *= launchDelayScale;
            ai.rubberBand = Mathf.Clamp(ai.rubberBand * rubberBandScale, 0f, 0.3f);
            ai.avoidWidth *= passingGapScale;
            ai.blocking = blocking;
            ai.itemReactionTime *= itemReactionScale;
            ai.weaponUse = weaponUse;
            ai.turboDaring = turboDaring;
            ai.targetPlayer = targetPlayer;
            ai.laneWander *= laneWanderScale;
            ai.steerWobble = steerWobble;
            ai.steerDelay = steerDelay;
        }

        readonly Dictionary<HoverbikeProfile, HoverbikeProfile> scaledProfiles = new Dictionary<HoverbikeProfile, HoverbikeProfile>();

        /// <summary>
        /// Gives a bike this league's speed class. The bike gets an in-memory copy of its profile
        /// (the profile asset itself is never changed); bikes with the same profile share one copy.
        /// </summary>
        public void ApplySpeedClass(HoverbikeController bike)
        {
            if (bike == null || bike.profile == null || Mathf.Approximately(speedClass, 1f)) return;
            HoverbikeProfile source = bike.profile;
            if (!scaledProfiles.TryGetValue(source, out HoverbikeProfile scaled) || scaled == null)
            {
                scaled = Instantiate(source);
                scaled.name = source.name + " (" + Id + ")";
                scaled.hideFlags = HideFlags.DontSave;
                scaled.maxSpeed *= speedClass;
                scaled.thrust *= speedClass; // same time to reach top speed
                scaled.steerRate *= Mathf.Lerp(1f, speedClass, steerFollowsSpeed);
                scaledProfiles[source] = scaled;
            }
            bike.profile = scaled;
        }

        // ======================================================================== Built-in leagues

        /// <summary>
        /// The three built-in leagues, used when the Content Catalog lists none (created in memory, not saved).
        /// To tune them: Assets > Create > HoverRacer > League Definition, copy these values, and drag the assets
        /// into the catalog's "Leagues" list (they then replace all three).
        /// </summary>
        public static List<LeagueDefinition> CreateDefaults()
        {
            // Spark: slower speed class; opponents calm and polite - brake early, gives you room, rarely shoots, steer a bit sloppily
            LeagueDefinition spark = Make("spark", "Spark League", "league.spark", new Color(1f, 0.85f, 0.2f));
            spark.speedClass = 0.85f;
            spark.speedScale = 0.9f;
            spark.cornerScale = 0.88f;
            spark.brakingScale = 0.8f;
            spark.launchDelayScale = 2f;
            spark.rubberBandScale = 1.5f;
            spark.passingGapScale = 1.4f;
            spark.itemReactionScale = 2.2f;
            spark.weaponUse = 0.35f;
            spark.laneWanderScale = 1.3f;
            spark.steerWobble = 1f;
            spark.steerDelay = 0.12f;

            // Bolt: speed and AI as they were before leagues existed (all neutral)
            LeagueDefinition bolt = Make("bolt", "Bolt League", "league.bolt", new Color(0.1f, 0.9f, 1f));

            // Nova: faster speed class; opponents brave in turns, squeezes past, blocks your line, fires at once (mostly at you), tight line
            LeagueDefinition nova = Make("nova", "Nova League", "league.nova", new Color(1f, 0.15f, 0.75f));
            nova.speedClass = 1.15f;
            nova.speedScale = 1.05f;
            nova.cornerScale = 1.1f;
            nova.brakingScale = 1.15f;
            nova.launchDelayScale = 0.5f;
            nova.rubberBandScale = 0.5f;
            nova.passingGapScale = 0.65f;
            nova.blocking = 0.6f;
            nova.itemReactionScale = 0.5f;
            nova.weaponUse = 1f;
            nova.turboDaring = 0.6f;
            nova.targetPlayer = 0.6f;
            nova.laneWanderScale = 0.6f;

            return new List<LeagueDefinition> { spark, bolt, nova };
        }

        static LeagueDefinition Make(string id, string displayName, string nameKey, Color color)
        {
            var league = CreateInstance<LeagueDefinition>();
            league.name = displayName;
            league.id = id;
            league.displayName = displayName;
            league.nameKey = nameKey;
            league.color = color;
            league.hideFlags = HideFlags.DontSave;
            return league;
        }
    }
}
