using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>Which kind of scenery the preset builder puts along a track.</summary>
    public enum TrackPropStyle { Palms, Crystals, MagmaRings }

    /// <summary>Colours, sky, fog, light and scenery of one track. All values are only starting points.</summary>
    public class TrackTheme
    {
        // Road (submesh 0) and side walls (submesh 1)
        public Color roadBase, roadGlow, edgeGlow;
        // Ground plane far below the track
        public Color groundBase, groundGlow;
        public float groundDepth = 60f;      // metres below the lowest point of the track
        public float groundTiling = 150f;    // grid repeats across the 3 km plane
        public float groundSmoothness = 0.2f;
        // Scenery
        public TrackPropStyle props;
        public Color propNeon, propNeon2, propBody;
        // Sky (generated into a panoramic texture) and the sun/moon direction
        public Color skyTop, skyHorizon, skyBottom;
        public float sunElevation = 10f, sunAzimuth = 0f; // degrees; azimuth 0 = +z (the start straight)
        public Color sunTop, sunBottom;
        public float sunSize = 0f;          // angular radius in degrees, 0 = no visible disc
        public bool sunStripes;             // horizontal cut-outs in the lower half (retro sunset look)
        public float stars;                 // 0..1 density of stars
        public bool aurora;                 // green/violet curtains
        public bool ashClouds;              // glowing smoke over the horizon
        // Atmosphere
        public Color fog; public float fogDensity = 0.0012f;
        public Color ambient;
        public Color lightColor; public float lightIntensity = 0.8f;
    }

    /// <summary>One knot of a preset track with its cross-section (same values as <see cref="TrackSection"/>).</summary>
    public struct PresetKnot
    {
        public Vector3 position;
        public float width, bank, arc, wallHeight;

        public PresetKnot(float x, float y, float z, float width, float bank = 0f, float arc = 0f, float wallHeight = 1.2f)
        {
            position = new Vector3(x, y, z);
            this.width = width; this.bank = bank; this.arc = arc; this.wallHeight = wallHeight;
        }
    }

    /// <summary>A row of pickup pads, placed by knot index (1.5 = halfway between knot 1 and knot 2 of the preset).</summary>
    public struct PresetPads
    {
        public float knot;
        public ItemType[] items;
        public PresetPads(float knot, params ItemType[] items) { this.knot = knot; this.items = items; }
    }

    /// <summary>Everything the builder needs for one track.</summary>
    public class TrackPreset
    {
        public string id;              // stable id for the Track Definition, the ghosts and the JSON file
        public string sceneName;       // also the folder name under Content/Tracks
        public string displayName;
        public string nameKey, descriptionKey;
        public TrackDifficulty difficulty;
        public List<PresetKnot> knots = new List<PresetKnot>();
        public List<PresetPads> pads = new List<PresetPads>();
        public int loopAfterKnot = -1; // -1 = no loop
        public LoopSettings loop;
        public float loopWidth = 14f, loopArc = 30f;
        public float toriiSpacing = 0f; // 0 = no torii row
        public TrackTheme theme;
    }

    /// <summary>
    /// The three built-in track presets. The layouts were checked outside Unity for turn radius, slope and the
    /// clearance at the bridge, but not driven yet - they are starting points to tune by hand.
    /// Coordinates are metres; the start/finish line is knot 0 and the track runs from knot 0 to knot 1.
    /// Bank: positive = right edge lower (right turns), negative for left turns.
    /// </summary>
    public static class TrackPresets
    {
        public static readonly TrackPreset[] All = { SunsetLagoon(), AuroraCanyon(), MagmaCore() };

        public static TrackPreset Find(string sceneName)
        {
            foreach (TrackPreset p in All) if (p.sceneName == sceneName) return p;
            return null;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        // ------------------------------------------------------------------ Easy

        /// <summary>
        /// Easy: wide (20 m), almost flat (6 m of height in total), soft banks up to 12°, turn radius 80 m and more,
        /// one gentle S-bend. Retro sunset over a dark lagoon, neon palms along the road. About 1.7 km.
        /// </summary>
        static TrackPreset SunsetLagoon()
        {
            var p = new TrackPreset
            {
                id = "sunset-lagoon", sceneName = "SunsetLagoon", displayName = "Sunset Lagoon",
                nameKey = "track.sunset.name", descriptionKey = "track.sunset.desc",
                difficulty = TrackDifficulty.Easy,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 0, 0, 20, wallHeight: 1.6f),            // 0 start/finish
                new PresetKnot(0, 0, 210, 20, wallHeight: 1.6f),          // 1 long start straight
                new PresetKnot(49, 2, 343, 20, 10, wallHeight: 1.6f),     // 2 first right-hander
                new PresetKnot(182, 6, 406, 20, 6, wallHeight: 1.6f),     // 3 crest by the sea
                new PresetKnot(329, 6, 371, 20, 10, wallHeight: 1.6f),    // 4
                new PresetKnot(399, 3, 245, 22, 12, 20, 1.6f),            // 5 slightly dished turn
                new PresetKnot(367, 1, 119, 20, -8, wallHeight: 1.6f),    // 6 S-bend (left)
                new PresetKnot(399, 0, -28, 20, 10, wallHeight: 1.6f),    // 7
                new PresetKnot(343, 0, -175, 20, 10, wallHeight: 1.6f),   // 8
                new PresetKnot(196, 0, -231, 20, 8, wallHeight: 1.6f),    // 9 back straight
                new PresetKnot(63, 0, -168, 20, 6, wallHeight: 1.6f),     // 10 last turn onto the start straight
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(1.0f, ItemType.Turbo, ItemType.Shield, ItemType.Autopilot),
                new PresetPads(3.5f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(7.4f, ItemType.Shield, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(9.5f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#1A0F2E"), roadGlow = Hex("#FF5FA8") * 0.5f, edgeGlow = Hex("#FF8A3D") * 3f,
                groundBase = Hex("#0A0820"), groundGlow = Hex("#FF2FA0") * 0.9f, groundDepth = 8f, groundTiling = 120f, groundSmoothness = 0.85f,
                props = TrackPropStyle.Palms,
                propNeon = Hex("#FF4FB0") * 2.5f, propNeon2 = Hex("#2EF2FF") * 2.5f, propBody = Hex("#1B1030"),
                skyTop = Hex("#1B0B3A"), skyHorizon = Hex("#FF6B6B"), skyBottom = Hex("#2A0E3D"),
                sunElevation = 9f, sunAzimuth = 0f, sunSize = 13f, sunStripes = true,
                sunTop = Hex("#FFE66B"), sunBottom = Hex("#FF3FA4"),
                stars = 0.15f,
                fog = Hex("#7A2E5A"), fogDensity = 0.0008f,
                ambient = Hex("#5A3A6E"),
                lightColor = Hex("#FFB38A"), lightIntensity = 0.9f,
            };
            return p;
        }

        // ------------------------------------------------------------------ Medium

        /// <summary>
        /// Medium: figure eight with a bridge (26 m over the lower pass), banks up to 30°, a half-pipe in the left lobe,
        /// width 14-16 m, turn radius from about 55 m. Night canyon under an aurora, glowing crystals, a violet torii row.
        /// About 2.5 km.
        /// </summary>
        static TrackPreset AuroraCanyon()
        {
            var p = new TrackPreset
            {
                id = "aurora-canyon", sceneName = "AuroraCanyon", displayName = "Aurora Canyon",
                nameKey = "track.aurora.name", descriptionKey = "track.aurora.desc",
                difficulty = TrackDifficulty.Medium,
                toriiSpacing = 45f,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(403, 12, 52, 15),             // 0 start/finish on the east straight
                new PresetKnot(377, 14, -117, 16, 20),       // 1 right
                new PresetKnot(247, 17, -195, 16, 30),       // 2 right, steepest bank
                new PresetKnot(117, 23, -117, 15),           // 3 climb to the bridge
                new PresetKnot(46, 26, -46, 14),             // 4 bridge
                new PresetKnot(-46, 26, 46, 14),             // 5 bridge
                new PresetKnot(-143, 23, 143, 15),           // 6
                new PresetKnot(-299, 16, 208, 16, -30),      // 7 left
                new PresetKnot(-416, 10, 91, 22, 0, 120),    // 8 half-pipe
                new PresetKnot(-390, 4, -117, 22, 0, 120),   // 9 half-pipe
                new PresetKnot(-247, 1, -195, 16, -25),      // 10 left
                new PresetKnot(-117, 0, -117, 15),           // 11 towards the underpass
                new PresetKnot(-46, 0, -46, 14),             // 12 under the bridge
                new PresetKnot(46, 0, 46, 14),               // 13
                new PresetKnot(143, 2, 143, 15),             // 14
                new PresetKnot(299, 6, 221, 16, 25),         // 15 right
                new PresetKnot(396, 9, 182, 16, 30),         // 16 right onto the start straight
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(0.6f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(3.4f, ItemType.Shockwave, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(6.4f, ItemType.Missile, ItemType.Shield, ItemType.Shockwave),
                new PresetPads(11.4f, ItemType.Turbo, ItemType.Missile, ItemType.Autopilot),
                new PresetPads(14.4f, ItemType.Shield, ItemType.Turbo, ItemType.Shockwave),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#081418"), roadGlow = Hex("#2BFFB0") * 0.45f, edgeGlow = Hex("#2BFFB0") * 3f,
                groundBase = Hex("#05060F"), groundGlow = Hex("#7A3CFF") * 0.8f, groundDepth = 35f,
                props = TrackPropStyle.Crystals,
                propNeon = Hex("#2BFFB0") * 2.5f, propNeon2 = Hex("#A060FF") * 2.5f, propBody = Hex("#2A1650"),
                skyTop = Hex("#02030C"), skyHorizon = Hex("#0F2A3A"), skyBottom = Hex("#04060E"),
                sunElevation = 35f, sunAzimuth = 140f, sunSize = 1.6f, // a small moon
                sunTop = Hex("#E8F4FF"), sunBottom = Hex("#B8D8FF"),
                stars = 1f, aurora = true,
                fog = Hex("#0C1E2A"), fogDensity = 0.0011f,
                ambient = Hex("#26344A"),
                lightColor = Hex("#A8D8FF"), lightIntensity = 0.6f,
            };
            return p;
        }

        // ------------------------------------------------------------------ Hard

        /// <summary>
        /// Hard: narrow (12-13 m), 40 m of climb, a loop right after the start, a closed tube, hairpins with banks
        /// up to 50° and a crest before a drop. Black rock over a lava sea, glowing rings around the road. About 2.4 km.
        /// </summary>
        static TrackPreset MagmaCore()
        {
            var p = new TrackPreset
            {
                id = "magma-core", sceneName = "MagmaCore", displayName = "Magma Core",
                nameKey = "track.magma.name", descriptionKey = "track.magma.desc",
                difficulty = TrackDifficulty.Hard,
                loopAfterKnot = 1,
                // Exits 18 m to the right of the entry: knot 2 sits exactly there (x = 18)
                loop = new LoopSettings { radius = 38f, lateralOffset = 18f, offsetToRight = true, turns = 1, knotsPerTurn = 12 },
                loopWidth = 14f, loopArc = 30f,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 0, 0, 13, wallHeight: 1f),         // 0 start/finish
                new PresetKnot(0, 0, 150, 13, wallHeight: 1f),       // 1 loop entry
                new PresetKnot(18, 0, 299, 12, wallHeight: 1f),      // 2 after the loop
                new PresetKnot(69, 12, 379, 12, 35, wallHeight: 1f), // 3 right, climbing
                new PresetKnot(184, 30, 408, 12, 30, wallHeight: 1f),// 4
                new PresetKnot(282, 40, 345, 12, 50, wallHeight: 1f),// 5 hairpin at the top
                new PresetKnot(276, 36, 230, 12, 45, wallHeight: 1f),// 6
                new PresetKnot(172, 28, 195, 12, -40, wallHeight: 1f),// 7 left chicane
                new PresetKnot(138, 20, 103, 12, -45, wallHeight: 1f),// 8
                new PresetKnot(207, 12, 23, 13, -15, wallHeight: 1f),// 9
                new PresetKnot(322, 6, -17, 26, 0, 300),             // 10 tube
                new PresetKnot(437, 4, -46, 24, 0, 300),             // 11 tube
                new PresetKnot(489, 6, -161, 18, 0, 160),            // 12 half-pipe hairpin
                new PresetKnot(397, 14, -259, 12, 40, wallHeight: 1f),// 13 right
                new PresetKnot(259, 22, -230, 12, -30, wallHeight: 1f),// 14 left over the crest
                new PresetKnot(138, 10, -282, 12, 40, wallHeight: 1f),// 15 right after the drop
                new PresetKnot(34, 0, -195, 13, 25, wallHeight: 1f), // 16
                new PresetKnot(0, 0, -92, 13, 10, wallHeight: 1f),   // 17 onto the start straight
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(0.5f, ItemType.Shield, ItemType.Turbo),
                new PresetPads(2.4f, ItemType.Missile, ItemType.Shockwave),
                new PresetPads(4.5f, ItemType.Turbo, ItemType.Autopilot),
                new PresetPads(9.4f, ItemType.Shield, ItemType.Missile),
                new PresetPads(13.5f, ItemType.Shockwave, ItemType.Turbo),
                new PresetPads(16.5f, ItemType.Autopilot, ItemType.Shield),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#0C0606"), roadGlow = Hex("#FF4A1A") * 0.5f, edgeGlow = Hex("#FF7A1A") * 3f,
                groundBase = Hex("#2A0500"), groundGlow = Hex("#FF4A00") * 2.2f, groundDepth = 45f, groundTiling = 90f,
                props = TrackPropStyle.MagmaRings,
                propNeon = Hex("#FF6A10") * 3f, propNeon2 = Hex("#FFD040") * 2.5f, propBody = Hex("#0E0B0C"),
                skyTop = Hex("#070203"), skyHorizon = Hex("#5A1404"), skyBottom = Hex("#1A0402"),
                sunElevation = 22f, sunAzimuth = -60f, sunSize = 0f,
                ashClouds = true, stars = 0.05f,
                fog = Hex("#2A0904"), fogDensity = 0.0016f,
                ambient = Hex("#4A2418"),
                lightColor = Hex("#FF9A60"), lightIntensity = 0.7f,
            };
            return p;
        }
    }
}
