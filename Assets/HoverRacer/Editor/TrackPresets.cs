using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>Which kind of scenery the preset builder puts along a track.</summary>
    public enum TrackPropStyle { Palms, Crystals, MagmaRings, Desert, Skyline, Dunes, Rooftops, Canyon }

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
        public bool clouds;                 // noisy cloud band over the horizon (smoke, or white clouds by day)
        public Color cloudDark = new Color(0.07f, 0.02f, 0.02f), cloudLit = new Color(1f, 0.35f, 0.08f);
        public bool mountainPeaks;          // the ring of mesas around the track becomes pointed peaks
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
        public bool hasPitch;   // false = Auto Smooth tangent (the usual case)
        public float pitch;     // degrees, positive = nose up; fixes the tangent so ramp lips and landings keep their angle
        public bool gap;        // jump gap from this knot to the next one (see TrackSection.gap)

        public PresetKnot(float x, float y, float z, float width, float bank = 0f, float arc = 0f, float wallHeight = 1.2f)
        {
            position = new Vector3(x, y, z);
            this.width = width; this.bank = bank; this.arc = arc; this.wallHeight = wallHeight;
            hasPitch = false; pitch = 0f; gap = false;
        }

        /// <summary>Same knot with a fixed slope (Auto Smooth would round a ramp lip off and point it downwards).</summary>
        public PresetKnot Pitch(float degrees) { PresetKnot k = this; k.hasPitch = true; k.pitch = degrees; return k; }

        /// <summary>Same knot as the lip of a jump gap: no road until the next knot.</summary>
        public PresetKnot Gap() { PresetKnot k = this; k.gap = true; return k; }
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
    /// The built-in track presets. The layouts were checked outside Unity for turn radius, slope and the
    /// clearance at the bridge, but not driven yet - they are starting points to tune by hand.
    /// Coordinates are metres; the start/finish line is knot 0 and the track runs from knot 0 to knot 1.
    /// Bank: positive = right edge lower (right turns), negative for left turns.
    /// </summary>
    public static class TrackPresets
    {
        public static readonly TrackPreset[] All = { SunsetLagoon(), AuroraCanyon(), MagmaCore(), DesertMirage(), NeonSkyline(), GlacierKnot(),
            DuneHopper(), RooftopRun(), CanyonLeap() };

        public static TrackPreset Find(string sceneName)
        {
            foreach (TrackPreset p in All) if (p.sceneName == sceneName) return p;
            return null;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        // ------------------------------------------------------------------ Easy

        /// <summary>
        /// Easy: wide (20 m), almost flat (6 m of height in total), soft banks up to 15°. Long start straight, a fast
        /// S-bend, a wide hairpin (radius about 55 m, slightly dished) and a double right onto the straight.
        /// Retro sunset over a dark lagoon, neon palms along the road. About 1.7 km.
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
                new PresetKnot(0, 0, 0, 20, 0, 0, 1.6f),                      // 0
                new PresetKnot(0, 0.1f, 25, 20, 0, 0, 1.6f),                  // 1
                new PresetKnot(0, 0.6f, 100, 20, 0, 0, 1.6f),                 // 2
                new PresetKnot(0, 1, 175, 20, 0, 0, 1.6f),                    // 3
                new PresetKnot(0, 1.2f, 200, 20, 0, 0, 1.6f),                 // 4
                new PresetKnot(14.7f, 1.5f, 255, 20, 8, 0, 1.6f),             // 5
                new PresetKnot(55, 1.8f, 295.3f, 20, 4, 0, 1.6f),             // 6
                new PresetKnot(76.7f, 2, 307.8f, 20, 0, 0, 1.6f),             // 7
                new PresetKnot(107, 2.3f, 325.3f, 20, 0, 0, 1.6f),            // 8
                new PresetKnot(135.7f, 2.7f, 351.6f, 20, -9, 0, 1.6f),        // 9
                new PresetKnot(150.6f, 3, 387.6f, 20, -5, 0, 1.6f),           // 10
                new PresetKnot(164, 3.4f, 421.4f, 20, 9, 0, 1.6f),            // 11
                new PresetKnot(189.8f, 3.7f, 447.1f, 20, 9, 0, 1.6f),         // 12
                new PresetKnot(223.6f, 4.1f, 460.6f, 20, 5, 0, 1.6f),         // 13
                new PresetKnot(248.2f, 4.3f, 464.9f, 20, 0, 0, 1.6f),         // 14
                new PresetKnot(332.7f, 5.1f, 479.8f, 20, 0, 0, 1.6f),         // 15
                new PresetKnot(357.3f, 5.3f, 484.2f, 20, 0, 0, 1.6f),         // 16
                new PresetKnot(387.2f, 5.6f, 481.5f, 22, 14, 20, 1.6f),       // 17
                new PresetKnot(411.8f, 5.9f, 464.3f, 22, 14, 20, 1.6f),       // 18
                new PresetKnot(424.5f, 5.9f, 437.1f, 22, 14, 20, 1.6f),       // 19
                new PresetKnot(421.9f, 5.8f, 407.2f, 22, 14, 20, 1.6f),       // 20
                new PresetKnot(404.7f, 5.7f, 382.6f, 22, 14, 20, 1.6f),       // 21
                new PresetKnot(377.5f, 5.6f, 369.9f, 22, 7, 20, 1.6f),        // 22
                new PresetKnot(352.9f, 5.5f, 365.6f, 20, 0, 0, 1.6f),         // 23
                new PresetKnot(313.5f, 5.3f, 358.6f, 20, 0, 0, 1.6f),         // 24
                new PresetKnot(288.8f, 5.2f, 354.3f, 20, 0, 0, 1.6f),         // 25
                new PresetKnot(232.6f, 4.9f, 328, 20, -7, 0, 1.6f),           // 26
                new PresetKnot(196.9f, 4.2f, 277.2f, 20, -7, 0, 1.6f),        // 27
                new PresetKnot(191.5f, 3.5f, 215.3f, 20, -4, 0, 1.6f),        // 28
                new PresetKnot(195.9f, 3.2f, 190.7f, 20, 0, 0, 1.6f),         // 29
                new PresetKnot(210.1f, 2.2f, 109.6f, 20, 0, 0, 1.6f),         // 30
                new PresetKnot(224.4f, 1.3f, 28.5f, 20, 0, 0, 1.6f),          // 31
                new PresetKnot(228.8f, 1, 3.9f, 20, 0, 0, 1.6f),              // 32
                new PresetKnot(227.3f, 0.9f, -30.7f, 20, 10, 0, 1.6f),        // 33
                new PresetKnot(211.3f, 0.8f, -61.4f, 20, 10, 0, 1.6f),        // 34
                new PresetKnot(183.8f, 0.7f, -82.5f, 20, 10, 0, 1.6f),        // 35
                new PresetKnot(150, 0.6f, -90, 20, 5, 0, 1.6f),               // 36
                new PresetKnot(125, 0.5f, -90, 20, 0, 0, 1.6f),               // 37
                new PresetKnot(90, 0.4f, -90, 20, 0, 0, 1.6f),                // 38
                new PresetKnot(45, 0.3f, -77.9f, 20, 9, 0, 1.6f),             // 39
                new PresetKnot(12.1f, 0.1f, -45, 20, 9, 0, 1.6f),             // 40
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(2.3f, ItemType.Turbo, ItemType.Shield, ItemType.Autopilot),
                new PresetPads(11.7f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(23.1f, ItemType.Shield, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(30.4f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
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
        /// Medium: lopsided figure eight with a bridge (24 m over the lower pass): a twisty right-hand lobe with a hairpin
        /// and kinks, a wide left-hand lobe with a half-pipe sweeper, width 15-22 m, turn radius from about 40 m. Night canyon under an aurora, glowing crystals, a violet torii row.
        /// About 2.2 km.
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
                new PresetKnot(0, 4, 0, 15),                                  // 0
                new PresetKnot(0, 4.7f, 25, 15),                              // 1
                new PresetKnot(0, 7.4f, 125, 15),                             // 2
                new PresetKnot(0, 8, 150, 15),                                // 3
                new PresetKnot(6.6f, 8.9f, 179.6f, 15, 18),                   // 4
                new PresetKnot(25, 9.7f, 203.6f, 15, 18),                     // 5
                new PresetKnot(51.9f, 10.5f, 217.6f, 15, 18),                 // 6
                new PresetKnot(82.2f, 11.3f, 218.9f, 15, 9),                  // 7
                new PresetKnot(113.4f, 12.2f, 218.9f, 15, -14),               // 8
                new PresetKnot(142.8f, 13, 229.6f, 15, -7),                   // 9
                new PresetKnot(164.4f, 12.5f, 242.1f, 15),                    // 10
                new PresetKnot(194.7f, 11.9f, 259.6f, 15),                    // 11
                new PresetKnot(215.3f, 11.5f, 265.6f, 15, 28),                // 12
                new PresetKnot(236.3f, 11.1f, 261.4f, 15, 28),                // 13
                new PresetKnot(252.9f, 10.8f, 248.1f, 15, 28),                // 14
                new PresetKnot(261.6f, 10.4f, 228.5f, 15, 14),                // 15
                new PresetKnot(271.3f, 9.8f, 199.7f, 15, -13),                // 16
                new PresetKnot(289.3f, 9.3f, 175.1f, 15, -6),                 // 17
                new PresetKnot(307.3f, 9.5f, 150.6f, 15, 13),                 // 18
                new PresetKnot(317.1f, 10.6f, 121.8f, 15, 6),                 // 19
                new PresetKnot(321.4f, 11.5f, 97.2f, 15),                     // 20
                new PresetKnot(338.8f, 15.1f, -1.3f, 15),                     // 21
                new PresetKnot(343.1f, 16, -25.9f, 15),                       // 22
                new PresetKnot(341.6f, 17.2f, -60.5f, 15, 16),                // 23
                new PresetKnot(325.6f, 18.5f, -91.3f, 15, 16),                // 24
                new PresetKnot(298.2f, 19.7f, -112.3f, 15, 16),               // 25
                new PresetKnot(264.4f, 21, -119.8f, 15, 8),                   // 26
                new PresetKnot(239.4f, 21.9f, -119.8f, 15),                   // 27
                new PresetKnot(142.1f, 24, -119.8f, 15),                      // 28
                new PresetKnot(44.8f, 24, -119.8f, 15),                       // 29
                new PresetKnot(-52.5f, 24, -119.8f, 15),                      // 30
                new PresetKnot(-77.5f, 24, -119.8f, 15),                      // 31
                new PresetKnot(-137.5f, 23.7f, -135.9f, 22, -10, 120),        // 32
                new PresetKnot(-181.4f, 21.3f, -179.8f, 22, -10, 120),        // 33
                new PresetKnot(-197.5f, 19, -239.8f, 22, -10, 120),           // 34
                new PresetKnot(-181.4f, 16.6f, -299.8f, 22, -10, 120),        // 35
                new PresetKnot(-137.5f, 14.3f, -343.8f, 22, -5, 120),         // 36
                new PresetKnot(-113.5f, 13.1f, -363.8f, 15, 14),              // 37
                new PresetKnot(-97.9f, 11.9f, -390.9f, 15, 7),                // 38
                new PresetKnot(-84.2f, 10.6f, -428.5f, 15),                   // 39
                new PresetKnot(-69, 9.7f, -451.6f, 15, -21),                  // 40
                new PresetKnot(-45.1f, 8.8f, -465.5f, 15, -21),               // 41
                new PresetKnot(-17.4f, 7.9f, -467.1f, 15, -21),               // 42
                new PresetKnot(8, 7, -456.1f, 15, -21),                       // 43
                new PresetKnot(25.8f, 6.1f, -434.9f, 15, -21),                // 44
                new PresetKnot(32.2f, 5.2f, -408, 15, -10),                   // 45
                new PresetKnot(28.1f, 4.2f, -376.9f, 15, -10),                // 46
                new PresetKnot(16.1f, 3.2f, -348, 15, -5),                    // 47
                new PresetKnot(4.1f, 2.2f, -319, 15, 10),                     // 48
                new PresetKnot(0, 1.1f, -288, 15, 5),                         // 49
                new PresetKnot(0, 0.3f, -263, 15),                            // 50
                new PresetKnot(0, 0, -183.7f, 15),                            // 51
                new PresetKnot(0, 0, -104.3f, 15),                            // 52
                new PresetKnot(0, 2.7f, -25, 15),                             // 53
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(3.2f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(17.8f, ItemType.Shockwave, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(27.6f, ItemType.Missile, ItemType.Shield, ItemType.Shockwave),
                new PresetPads(33.4f, ItemType.Turbo, ItemType.Missile, ItemType.Autopilot),
                new PresetPads(44.3f, ItemType.Shield, ItemType.Turbo, ItemType.Shockwave),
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
        /// Hard: narrow (12-13 m), 40 m of climb, a loop right after the start, a switchback (two hairpins, radius about 32 m),
        /// a closed tube on a long downhill sweeper, a half-pipe hairpin and a chicane. Black rock over a lava sea, glowing
        /// rings around the road. About 2.5 km.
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
                new PresetKnot(0, 0, 0, 12, 0, 0, 1),                         // 0
                new PresetKnot(0, 0, 150, 13, 0, 0, 1),                       // 1
                new PresetKnot(18, 0, 299, 12, 0, 0, 1),                      // 2
                new PresetKnot(18, 0, 324, 12, 0, 0, 1),                      // 3
                new PresetKnot(18, 1.4f, 369, 12, 0, 0, 1),                   // 4
                new PresetKnot(21.4f, 2.5f, 385.1f, 12, 40, 0, 1),            // 5
                new PresetKnot(31, 3.6f, 398.5f, 12, 40, 0, 1),               // 6
                new PresetKnot(45.1f, 4.7f, 406.9f, 12, 40, 0, 1),            // 7
                new PresetKnot(61.5f, 5.8f, 408.8f, 12, 20, 0, 1),            // 8
                new PresetKnot(86.4f, 7.4f, 406.7f, 12, 0, 0, 1),             // 9
                new PresetKnot(121.3f, 9.8f, 403.6f, 12, 0, 0, 1),            // 10
                new PresetKnot(136.7f, 10.8f, 406.1f, 12, -40, 0, 1),         // 11
                new PresetKnot(149.1f, 11.9f, 415.6f, 12, -40, 0, 1),         // 12
                new PresetKnot(155.6f, 12.9f, 429.9f, 12, -40, 0, 1),         // 13
                new PresetKnot(154.4f, 13.9f, 445.6f, 12, -40, 0, 1),         // 14
                new PresetKnot(146, 15, 458.8f, 12, -40, 0, 1),               // 15
                new PresetKnot(132.3f, 16, 466.4f, 12, -20, 0, 1),            // 16
                new PresetKnot(108.2f, 17.7f, 472.9f, 12, 0, 0, 1),           // 17
                new PresetKnot(84, 19.4f, 479.3f, 12, 0, 0, 1),               // 18
                new PresetKnot(70.4f, 20.4f, 487, 12, 40, 0, 1),              // 19
                new PresetKnot(61.9f, 21.5f, 500.2f, 12, 40, 0, 1),           // 20
                new PresetKnot(60.8f, 22.5f, 515.8f, 12, 40, 0, 1),           // 21
                new PresetKnot(67.2f, 23.6f, 530.1f, 12, 40, 0, 1),           // 22
                new PresetKnot(79.6f, 24.6f, 539.6f, 12, 40, 0, 1),           // 23
                new PresetKnot(95.1f, 25.6f, 542.1f, 12, 20, 0, 1),           // 24
                new PresetKnot(120, 27.3f, 540, 12, 0, 0, 1),                 // 25
                new PresetKnot(194.7f, 32.3f, 533.4f, 12, 0, 0, 1),           // 26
                new PresetKnot(269.4f, 37.3f, 526.9f, 12, 0, 0, 1),           // 27
                new PresetKnot(294.3f, 39, 524.7f, 12, 0, 0, 1),              // 28
                new PresetKnot(334.9f, 39.4f, 511, 12, 19, 0, 1),             // 29
                new PresetKnot(364.4f, 38.6f, 480, 12, 9, 0, 1),              // 30
                new PresetKnot(390.4f, 37.2f, 417.3f, 26, 6, 300, 1),         // 31
                new PresetKnot(399.3f, 35.9f, 350, 26, 3, 300, 1),            // 32
                new PresetKnot(399.3f, 35.4f, 325, 26, 0, 300, 1),            // 33
                new PresetKnot(399.3f, 30.7f, 215, 26, 0, 300, 1),            // 34
                new PresetKnot(399.3f, 28.7f, 190, 26, 0, 300, 1),            // 35
                new PresetKnot(404.4f, 26, 157, 12, -15, 0, 1),               // 36
                new PresetKnot(419.2f, 23.3f, 127, 12, -8, 0, 1),             // 37
                new PresetKnot(434, 20.6f, 96.9f, 12, 15, 0, 1),              // 38
                new PresetKnot(439.1f, 17.9f, 63.9f, 12, 8, 0, 1),            // 39
                new PresetKnot(439.1f, 15.9f, 38.9f, 12, 0, 0, 1),            // 40
                new PresetKnot(439.1f, 9.8f, -47.5f, 12, 0, 0, 1),            // 41
                new PresetKnot(439.1f, 8, -133.9f, 12, 0, 0, 1),              // 42
                new PresetKnot(439.1f, 6.3f, -220.3f, 12, 0, 0, 1),           // 43
                new PresetKnot(439.1f, 10.6f, -306.7f, 12, 0, 0, 1),          // 44
                new PresetKnot(439.1f, 12.2f, -331.7f, 12, 0, 0, 1),          // 45
                new PresetKnot(433.7f, 13.5f, -351.7f, 18, 40, 160, 1),       // 46
                new PresetKnot(419.1f, 14.8f, -366.4f, 18, 40, 160, 1),       // 47
                new PresetKnot(399.1f, 16.2f, -371.7f, 18, 40, 160, 1),       // 48
                new PresetKnot(379.1f, 17.5f, -366.4f, 18, 40, 160, 1),       // 49
                new PresetKnot(364.4f, 18.8f, -351.7f, 18, 20, 160, 1),       // 50
                new PresetKnot(351.9f, 20.4f, -330.1f, 12, 0, 0, 1),          // 51
                new PresetKnot(334.4f, 21.2f, -299.8f, 12, 0, 0, 1),          // 52
                new PresetKnot(321.3f, 19.6f, -285.4f, 12, -37, 0, 1),        // 53
                new PresetKnot(303.3f, 18, -278, 12, -19, 0, 1),              // 54
                new PresetKnot(285.3f, 16.5f, -270.5f, 12, 37, 0, 1),         // 55
                new PresetKnot(272.1f, 14.9f, -256.1f, 12, 19, 0, 1),         // 56
                new PresetKnot(259.6f, 12.9f, -234.5f, 12, 0, 0, 1),          // 57
                new PresetKnot(227, 8.7f, -178.1f, 12, 0, 0, 1),              // 58
                new PresetKnot(194.5f, 5.8f, -121.7f, 12, 0, 0, 1),           // 59
                new PresetKnot(182, 4.7f, -100, 12, 0, 0, 1),                 // 60
                new PresetKnot(160, 3.3f, -78, 12, -28, 0, 1),                // 61
                new PresetKnot(130, 2, -70, 12, -14, 0, 1),                   // 62
                new PresetKnot(105, 0.8f, -70, 12, 0, 0, 1),                  // 63
                new PresetKnot(70, 0, -70, 12, 0, 0, 1),                      // 64
                new PresetKnot(35, 0, -60.6f, 12, 24, 0, 1),                  // 65
                new PresetKnot(9.4f, 0, -35, 12, 24, 0, 1),                   // 66
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(3f, ItemType.Shield, ItemType.Turbo),
                new PresetPads(13.9f, ItemType.Missile, ItemType.Shockwave),
                new PresetPads(28.2f, ItemType.Turbo, ItemType.Autopilot),
                new PresetPads(35.2f, ItemType.Shield, ItemType.Missile),
                new PresetPads(42.7f, ItemType.Shockwave, ItemType.Turbo),
                new PresetPads(56.1f, ItemType.Autopilot, ItemType.Shield),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#0C0606"), roadGlow = Hex("#FF4A1A") * 0.5f, edgeGlow = Hex("#FF7A1A") * 3f,
                groundBase = Hex("#2A0500"), groundGlow = Hex("#FF4A00") * 2.2f, groundDepth = 45f, groundTiling = 90f,
                props = TrackPropStyle.MagmaRings,
                propNeon = Hex("#FF6A10") * 3f, propNeon2 = Hex("#FFD040") * 2.5f, propBody = Hex("#0E0B0C"),
                skyTop = Hex("#070203"), skyHorizon = Hex("#5A1404"), skyBottom = Hex("#1A0402"),
                sunElevation = 22f, sunAzimuth = -60f, sunSize = 0f,
                clouds = true, stars = 0.05f,
                fog = Hex("#2A0904"), fogDensity = 0.0016f,
                ambient = Hex("#4A2418"),
                lightColor = Hex("#FF9A60"), lightIntensity = 0.7f,
            };
            return p;
        }

        // ------------------------------------------------------------------ Second set: tracks that cross themselves
        // These layouts come from closed curves (limaçon, epicycloid, trefoil knot), sampled into evenly spaced knots.
        // Their heights were solved so every crossing has 18-24 m between the two roads. All turns go left (negative bank).

        /// <summary>
        /// Easy: wide (18-20 m) desert course with one flyover - the track curls into a 270° loop and passes 18 m under itself,
        /// plus S-bends on the way out and back. Gentle climbs (at most 5 %), banks up to 12°, turn radius 50 m and more. Dusk with a low sun, obelisks and cacti. About 2.3 km.
        /// </summary>
        static TrackPreset DesertMirage()
        {
            var p = new TrackPreset
            {
                id = "desert-mirage", sceneName = "DesertMirage", displayName = "Desert Mirage",
                nameKey = "track.desert.name", descriptionKey = "track.desert.desc",
                difficulty = TrackDifficulty.Easy,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 9, 0, 18, 0, 0, 1.5f),                      // 0
                new PresetKnot(0, 9.6f, 25, 18, 0, 0, 1.5f),                  // 1
                new PresetKnot(0, 12.1f, 125, 18, 0, 0, 1.5f),                // 2
                new PresetKnot(0, 12.7f, 150, 18, 0, 0, 1.5f),                // 3
                new PresetKnot(14.1f, 14.3f, 213.4f, 18, 6, 0, 1.5f),         // 4
                new PresetKnot(53.6f, 15.9f, 264.9f, 18, 3, 0, 1.5f),         // 5
                new PresetKnot(68.9f, 16.4f, 277.8f, 18, 0, 0, 1.5f),         // 6
                new PresetKnot(91.2f, 17.3f, 304.4f, 18, -8, 0, 1.5f),        // 7
                new PresetKnot(103.1f, 18, 337, 18, -4, 0, 1.5f),             // 8
                new PresetKnot(128.7f, 18, 396.3f, 18, 6, 0, 1.5f),           // 9
                new PresetKnot(178.1f, 18, 437.8f, 18, 6, 0, 1.5f),           // 10
                new PresetKnot(241, 18, 452.7f, 18, 3, 0, 1.5f),              // 11
                new PresetKnot(260.2f, 18, 452.7f, 18, 0, 0, 1.5f),           // 12
                new PresetKnot(302.7f, 16.3f, 441.3f, 20, 10, 20, 1.5f),      // 13
                new PresetKnot(333.8f, 14.1f, 410.2f, 20, 10, 20, 1.5f),      // 14
                new PresetKnot(345.2f, 12, 367.7f, 20, 10, 20, 1.5f),         // 15
                new PresetKnot(333.8f, 9.8f, 325.2f, 20, 10, 20, 1.5f),       // 16
                new PresetKnot(302.7f, 7.7f, 294.1f, 20, 10, 20, 1.5f),       // 17
                new PresetKnot(260.2f, 5.5f, 282.7f, 20, 10, 20, 1.5f),       // 18
                new PresetKnot(217.7f, 3.4f, 294.1f, 20, 10, 20, 1.5f),       // 19
                new PresetKnot(186.6f, 1.2f, 325.2f, 20, 10, 20, 1.5f),       // 20
                new PresetKnot(175.2f, 0, 367.7f, 20, 5, 20, 1.5f),           // 21
                new PresetKnot(175.2f, 0, 407.7f, 18, 0, 0, 1.5f),            // 22
                new PresetKnot(189.9f, 0, 462.7f, 18, 8, 0, 1.5f),            // 23
                new PresetKnot(230.2f, 0.1f, 503, 18, 8, 0, 1.5f),            // 24
                new PresetKnot(285.2f, 0.5f, 517.7f, 18, 8, 0, 1.5f),         // 25
                new PresetKnot(340.2f, 0.9f, 503, 18, 8, 0, 1.5f),            // 26
                new PresetKnot(380.4f, 1.3f, 462.7f, 18, 8, 0, 1.5f),         // 27
                new PresetKnot(395.2f, 1.7f, 407.7f, 18, 4, 0, 1.5f),         // 28
                new PresetKnot(399.6f, 2, 374, 18, -6, 0, 1.5f),              // 29
                new PresetKnot(412.6f, 2.2f, 342.7f, 18, -3, 0, 1.5f),        // 30
                new PresetKnot(425.6f, 2.5f, 311.3f, 18, 6, 0, 1.5f),         // 31
                new PresetKnot(430, 2.7f, 277.7f, 18, 3, 0, 1.5f),            // 32
                new PresetKnot(430, 2.9f, 252.7f, 18, 0, 0, 1.5f),            // 33
                new PresetKnot(430, 3.5f, 168.9f, 18, 0, 0, 1.5f),            // 34
                new PresetKnot(430, 4.1f, 85.2f, 18, 0, 0, 1.5f),             // 35
                new PresetKnot(430, 4.3f, 60.2f, 18, 0, 0, 1.5f),             // 36
                new PresetKnot(413.9f, 4.7f, 0.2f, 18, 7, 0, 1.5f),           // 37
                new PresetKnot(370, 5.2f, -43.7f, 18, 7, 0, 1.5f),            // 38
                new PresetKnot(310, 5.7f, -59.8f, 18, 4, 0, 1.5f),            // 39
                new PresetKnot(271.2f, 6.1f, -64.9f, 18, -6, 0, 1.5f),        // 40
                new PresetKnot(235, 6.4f, -79.9f, 18, -3, 0, 1.5f),           // 41
                new PresetKnot(198.8f, 6.8f, -94.9f, 18, 6, 0, 1.5f),         // 42
                new PresetKnot(160, 7.1f, -100, 18, 3, 0, 1.5f),              // 43
                new PresetKnot(135, 7.3f, -100, 18, 0, 0, 1.5f),              // 44
                new PresetKnot(100, 7.6f, -100, 18, 0, 0, 1.5f),              // 45
                new PresetKnot(50, 8.1f, -86.6f, 18, 8, 0, 1.5f),             // 46
                new PresetKnot(13.4f, 8.5f, -50, 18, 8, 0, 1.5f),             // 47
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(3.1f, ItemType.Turbo, ItemType.Shield, ItemType.Autopilot),
                new PresetPads(11.7f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(21.4f, ItemType.Shield, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(29.6f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
                new PresetPads(37.9f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#2A1A10"), roadGlow = Hex("#FFB040") * 0.45f, edgeGlow = Hex("#2EE6D6") * 3f,
                groundBase = Hex("#5A3A1E"), groundGlow = Hex("#FF9A3A") * 0.25f, groundDepth = 10f, groundTiling = 100f, groundSmoothness = 0.1f,
                props = TrackPropStyle.Desert,
                propNeon = Hex("#FFB040") * 2.5f, propNeon2 = Hex("#2EE6D6") * 2.2f, propBody = Hex("#6A4024"),
                skyTop = Hex("#1E1240"), skyHorizon = Hex("#FF9A4A"), skyBottom = Hex("#3A2014"),
                sunElevation = 6f, sunAzimuth = 0f, sunSize = 9f,
                sunTop = Hex("#FFF2B0"), sunBottom = Hex("#FF7A30"),
                stars = 0.3f,
                fog = Hex("#B86A3A"), fogDensity = 0.0007f,
                ambient = Hex("#6A4A40"),
                lightColor = Hex("#FFC08A"), lightIntensity = 1f,
            };
            return p;
        }

        /// <summary>
        /// Medium: night city grid with 90° corners and a chicane. Two spiral ramps (450°, radius 34 m, banked 38°, slightly
        /// dished) take you up to an elevated road 27 m high and down again; each spiral crosses itself. Width 15-18 m. About 2.7 km.
        /// </summary>
        static TrackPreset NeonSkyline()
        {
            var p = new TrackPreset
            {
                id = "neon-skyline", sceneName = "NeonSkyline", displayName = "Neon Skyline",
                nameKey = "track.skyline.name", descriptionKey = "track.skyline.desc",
                difficulty = TrackDifficulty.Medium,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 0, 0, 15),                                  // 0
                new PresetKnot(0, 0, 25, 15),                                 // 1
                new PresetKnot(0, 0, 120.9f, 15),                             // 2
                new PresetKnot(0, 0, 216.8f, 15),                             // 3
                new PresetKnot(0, 0, 312.7f, 15),                             // 4
                new PresetKnot(0, 0, 337.7f, 15),                             // 5
                new PresetKnot(5.4f, 0, 357.7f, 15, 32),                      // 6
                new PresetKnot(20, 0, 372.3f, 15, 32),                        // 7
                new PresetKnot(40, 0, 377.7f, 15, 16),                        // 8
                new PresetKnot(65, 0, 377.7f, 15),                            // 9
                new PresetKnot(175, 0, 377.7f, 15),                           // 10
                new PresetKnot(200, 0, 377.7f, 15),                           // 11
                new PresetKnot(223, 0, 382.3f, 15, -21),                      // 12
                new PresetKnot(242.4f, 0, 395.3f, 15, -10),                   // 13
                new PresetKnot(261.9f, 0, 408.3f, 15, 21),                    // 14
                new PresetKnot(284.9f, 0, 412.8f, 15, 10),                    // 15
                new PresetKnot(309.9f, 0, 412.8f, 15),                        // 16
                new PresetKnot(359.9f, 0, 412.8f, 15),                        // 17
                new PresetKnot(384.9f, 0, 412.8f, 15),                        // 18
                new PresetKnot(404.9f, 0, 418.2f, 15, -32),                   // 19
                new PresetKnot(419.5f, 0, 432.8f, 15, -32),                   // 20
                new PresetKnot(424.9f, 0, 452.8f, 15, -16),                   // 21
                new PresetKnot(424.9f, 0, 477.8f, 15),                        // 22
                new PresetKnot(424.9f, 0, 512.8f, 15),                        // 23
                new PresetKnot(429.4f, 1.8f, 529.8f, 18, 38, 40),             // 24
                new PresetKnot(441.9f, 3.6f, 542.3f, 18, 38, 40),             // 25
                new PresetKnot(458.9f, 5.4f, 546.8f, 18, 38, 40),             // 26
                new PresetKnot(475.9f, 7.2f, 542.3f, 18, 38, 40),             // 27
                new PresetKnot(488.3f, 9, 529.8f, 18, 38, 40),                // 28
                new PresetKnot(492.9f, 10.8f, 512.8f, 18, 38, 40),            // 29
                new PresetKnot(488.3f, 12.6f, 495.8f, 18, 38, 40),            // 30
                new PresetKnot(475.9f, 14.4f, 483.4f, 18, 38, 40),            // 31
                new PresetKnot(458.9f, 16.2f, 478.8f, 18, 38, 40),            // 32
                new PresetKnot(441.9f, 18, 483.4f, 18, 38, 40),               // 33
                new PresetKnot(429.4f, 19.8f, 495.8f, 18, 38, 40),            // 34
                new PresetKnot(424.9f, 21.6f, 512.8f, 18, 38, 40),            // 35
                new PresetKnot(429.4f, 23.4f, 529.8f, 18, 38, 40),            // 36
                new PresetKnot(441.9f, 25.2f, 542.3f, 18, 38, 40),            // 37
                new PresetKnot(458.9f, 27, 546.8f, 18, 19, 40),               // 38
                new PresetKnot(483.9f, 27, 546.8f, 15),                       // 39
                new PresetKnot(533.9f, 27, 546.8f, 15),                       // 40
                new PresetKnot(558.9f, 27, 546.8f, 15),                       // 41
                new PresetKnot(581.4f, 27, 540.8f, 15, 28),                   // 42
                new PresetKnot(597.8f, 27, 524.3f, 15, 28),                   // 43
                new PresetKnot(603.9f, 27, 501.8f, 15, 14),                   // 44
                new PresetKnot(603.9f, 27, 476.8f, 15),                       // 45
                new PresetKnot(603.9f, 27, 426.8f, 15),                       // 46
                new PresetKnot(603.9f, 27, 401.8f, 15),                       // 47
                new PresetKnot(608.7f, 27, 374.5f, 15, -16),                  // 48
                new PresetKnot(622.6f, 27, 350.4f, 15, -8),                   // 49
                new PresetKnot(636.5f, 27, 326.4f, 15, 16),                   // 50
                new PresetKnot(641.3f, 27, 299, 15, 8),                       // 51
                new PresetKnot(641.3f, 27, 274, 15),                          // 52
                new PresetKnot(641.3f, 27, 184, 15),                          // 53
                new PresetKnot(641.3f, 27, 159, 15),                          // 54
                new PresetKnot(635.3f, 27, 136.5f, 15, 28),                   // 55
                new PresetKnot(618.8f, 27, 120, 15, 28),                      // 56
                new PresetKnot(596.3f, 27, 114, 15, 14),                      // 57
                new PresetKnot(571.3f, 27, 114, 15),                          // 58
                new PresetKnot(463.9f, 27, 114, 15),                          // 59
                new PresetKnot(356.4f, 27, 114, 15),                          // 60
                new PresetKnot(249, 27, 114, 15),                             // 61
                new PresetKnot(224, 27, 114, 15),                             // 62
                new PresetKnot(207, 25.2f, 109.4f, 18, -38, 40),              // 63
                new PresetKnot(194.6f, 23.4f, 97, 18, -38, 40),               // 64
                new PresetKnot(190, 21.6f, 80, 18, -38, 40),                  // 65
                new PresetKnot(194.6f, 19.8f, 63, 18, -38, 40),               // 66
                new PresetKnot(207, 18, 50.6f, 18, -38, 40),                  // 67
                new PresetKnot(224, 16.2f, 46, 18, -38, 40),                  // 68
                new PresetKnot(241, 14.4f, 50.6f, 18, -38, 40),               // 69
                new PresetKnot(253.4f, 12.6f, 63, 18, -38, 40),               // 70
                new PresetKnot(258, 10.8f, 80, 18, -38, 40),                  // 71
                new PresetKnot(253.4f, 9, 97, 18, -38, 40),                   // 72
                new PresetKnot(241, 7.2f, 109.4f, 18, -38, 40),               // 73
                new PresetKnot(224, 5.4f, 114, 18, -38, 40),                  // 74
                new PresetKnot(207, 3.6f, 109.4f, 18, -38, 40),               // 75
                new PresetKnot(194.6f, 1.8f, 97, 18, -38, 40),                // 76
                new PresetKnot(190, 0, 80, 18, -19, 40),                      // 77
                new PresetKnot(190, 0, 55, 15),                               // 78
                new PresetKnot(190, 0, 25, 15),                               // 79
                new PresetKnot(190, 0, -0, 15),                               // 80
                new PresetKnot(184, 0, -22.5f, 15, 28),                       // 81
                new PresetKnot(167.5f, 0, -39, 15, 28),                       // 82
                new PresetKnot(145, 0, -45, 15, 14),                          // 83
                new PresetKnot(120, 0, -45, 15),                              // 84
                new PresetKnot(70, 0, -45, 15),                               // 85
                new PresetKnot(45, 0, -45, 15),                               // 86
                new PresetKnot(22.5f, 0, -39, 15, 28),                        // 87
                new PresetKnot(6, 0, -22.5f, 15, 28),                         // 88
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(2.7f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(12.7f, ItemType.Shockwave, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(30.7f, ItemType.Missile, ItemType.Shield, ItemType.Shockwave),
                new PresetPads(47.5f, ItemType.Turbo, ItemType.Missile, ItemType.Autopilot),
                new PresetPads(58.7f, ItemType.Shield, ItemType.Turbo, ItemType.Shockwave),
                new PresetPads(70.2f, ItemType.Autopilot, ItemType.Missile, ItemType.Shield),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#0A0A18"), roadGlow = Hex("#FF2E88") * 0.45f, edgeGlow = Hex("#FFE040") * 2.5f,
                groundBase = Hex("#05040C"), groundGlow = Hex("#2EC8FF") * 0.7f, groundDepth = 40f,
                props = TrackPropStyle.Skyline,
                propNeon = Hex("#FF2E88") * 2.5f, propNeon2 = Hex("#2EC8FF") * 2.5f, propBody = Hex("#101428"),
                skyTop = Hex("#05030F"), skyHorizon = Hex("#4A1050"), skyBottom = Hex("#0A0612"),
                sunElevation = 40f, sunAzimuth = 120f, sunSize = 0f,
                stars = 0.35f, clouds = true, cloudDark = Hex("#120818"), cloudLit = Hex("#FF3AA0"),
                fog = Hex("#1E0A2A"), fogDensity = 0.0012f,
                ambient = Hex("#2A2448"),
                lightColor = Hex("#B0A0FF"), lightIntensity = 0.6f,
            };
            return p;
        }

        /// <summary>
        /// Hard: a lopsided trefoil knot - three lobes of different size, the road crosses itself three times (16-21 m apart).
        /// Steep hills (up to 16 %), a closed tube at the start, a half-pipe lobe, an S-bend, banks up to 40°,
        /// width 12 m. A bright day on a glacier: ice spires and snowy peaks. About 1.9 km.
        /// </summary>
        static TrackPreset GlacierKnot()
        {
            var p = new TrackPreset
            {
                id = "glacier-knot", sceneName = "GlacierKnot", displayName = "Glacier Knot",
                nameKey = "track.glacier.name", descriptionKey = "track.glacier.desc",
                difficulty = TrackDifficulty.Hard,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 0, 0, 12, 0, 0, 1),                         // 0
                new PresetKnot(0, 0, 25, 12, 0, 0, 1),                        // 1
                new PresetKnot(0, 0, 123.4f, 12, 0, 0, 1),                    // 2
                new PresetKnot(0, 1.7f, 148.4f, 12, 0, 0, 1),                 // 3
                new PresetKnot(0, 4.3f, 173.4f, 24, 0, 300, 1),               // 4
                new PresetKnot(0, 11.1f, 238.4f, 24, 0, 300, 1),              // 5
                new PresetKnot(0, 15.7f, 303.4f, 24, 0, 300, 1),              // 6
                new PresetKnot(0, 16.8f, 328.4f, 24, 0, 300, 1),              // 7
                new PresetKnot(0, 17.9f, 353.4f, 12, 0, 0, 1),                // 8
                new PresetKnot(0, 19.4f, 388.4f, 12, 0, 0, 1),                // 9
                new PresetKnot(9.4f, 21, 423.4f, 12, 22, 0, 1),               // 10
                new PresetKnot(35, 22.6f, 449, 12, 22, 0, 1),                 // 11
                new PresetKnot(70, 24.2f, 458.4f, 12, 22, 0, 1),              // 12
                new PresetKnot(105, 25.8f, 449, 12, 22, 0, 1),                // 13
                new PresetKnot(130.6f, 26.5f, 423.4f, 12, 22, 0, 1),          // 14
                new PresetKnot(140, 27, 388.4f, 12, 22, 0, 1),                // 15
                new PresetKnot(130.6f, 27.6f, 353.4f, 12, 22, 0, 1),          // 16
                new PresetKnot(105, 28.2f, 327.8f, 12, 11, 0, 1),             // 17
                new PresetKnot(83.3f, 28.5f, 315.3f, 12, 0, 0, 1),            // 18
                new PresetKnot(5.4f, 29.9f, 270.3f, 12, 0, 0, 1),             // 19
                new PresetKnot(-16.2f, 27.1f, 257.8f, 12, 0, 0, 1),           // 20
                new PresetKnot(-43.2f, 22.3f, 237.1f, 12, -12, 0, 1),         // 21
                new PresetKnot(-63.8f, 17.6f, 210.2f, 12, -6, 0, 1),          // 22
                new PresetKnot(-84.5f, 13.1f, 183.3f, 12, 12, 0, 1),          // 23
                new PresetKnot(-111.4f, 14.8f, 162.6f, 12, 6, 0, 1),          // 24
                new PresetKnot(-133.1f, 16.1f, 150.1f, 12, 0, 0, 1),          // 25
                new PresetKnot(-163.4f, 17.9f, 132.6f, 12, 0, 0, 1),          // 26
                new PresetKnot(-190.9f, 19.3f, 125.2f, 18, 28, 150, 1),       // 27
                new PresetKnot(-218.4f, 20.8f, 132.6f, 18, 28, 150, 1),       // 28
                new PresetKnot(-238.6f, 22.2f, 152.7f, 18, 28, 150, 1),       // 29
                new PresetKnot(-245.9f, 23.5f, 180.2f, 18, 28, 150, 1),       // 30
                new PresetKnot(-238.6f, 24.8f, 207.7f, 18, 28, 150, 1),       // 31
                new PresetKnot(-218.4f, 26.2f, 227.9f, 18, 28, 150, 1),       // 32
                new PresetKnot(-190.9f, 27.5f, 235.2f, 18, 28, 150, 1),       // 33
                new PresetKnot(-163.4f, 28.8f, 227.9f, 18, 14, 150, 1),       // 34
                new PresetKnot(-141.8f, 30, 215.4f, 12, 0, 0, 1),             // 35
                new PresetKnot(-61, 29.2f, 168.7f, 12, 0, 0, 1),              // 36
                new PresetKnot(19.9f, 18.7f, 122, 12, 0, 0, 1),               // 37
                new PresetKnot(100.7f, 13.7f, 75.4f, 12, 0, 0, 1),            // 38
                new PresetKnot(122.3f, 12.4f, 62.9f, 12, 0, 0, 1),            // 39
                new PresetKnot(150.6f, 10.3f, 35.3f, 12, 19, 0, 1),           // 40
                new PresetKnot(162.2f, 8.2f, -2.4f, 12, 19, 0, 1),            // 41
                new PresetKnot(154.4f, 6.1f, -41.1f, 12, 19, 0, 1),           // 42
                new PresetKnot(129, 5, -71.4f, 12, 19, 0, 1),                 // 43
                new PresetKnot(92.3f, 3.9f, -85.8f, 12, 19, 0, 1),            // 44
                new PresetKnot(53.1f, 2.8f, -80.9f, 12, 19, 0, 1),            // 45
                new PresetKnot(21.1f, 1.7f, -57.9f, 12, 10, 0, 1),            // 46
                new PresetKnot(5.4f, 0.9f, -30.8f, 12, 17, 0, 1),             // 47
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(2.4f, ItemType.Shield, ItemType.Turbo),
                new PresetPads(10.1f, ItemType.Missile, ItemType.Shockwave),
                new PresetPads(18.2f, ItemType.Turbo, ItemType.Autopilot),
                new PresetPads(26f, ItemType.Shield, ItemType.Missile),
                new PresetPads(35.4f, ItemType.Shockwave, ItemType.Turbo),
                new PresetPads(39.7f, ItemType.Autopilot, ItemType.Shield),
            });
            p.theme = new TrackTheme
            {
                // Daylight: keep base colours below ~0.8 so the sun doesn't push the snow into the bloom
                roadBase = Hex("#8FA8BC"), roadGlow = Hex("#40D8FF") * 0.35f, edgeGlow = Hex("#40D8FF") * 2.2f,
                groundBase = Hex("#B8C8D6"), groundGlow = Hex("#80E0FF") * 0.15f, groundDepth = 30f, groundSmoothness = 0.6f,
                props = TrackPropStyle.Crystals, mountainPeaks = true,
                propNeon = Hex("#60E0FF") * 1.4f, propNeon2 = Hex("#C8F4FF") * 1.1f, propBody = Hex("#9AAABA"),
                skyTop = Hex("#1F5FC8"), skyHorizon = Hex("#CFEAFF"), skyBottom = Hex("#DDEBF5"),
                sunElevation = 35f, sunAzimuth = -40f, sunSize = 2.2f,
                sunTop = Hex("#FFFFFF"), sunBottom = Hex("#FFF4C8"),
                clouds = true, cloudDark = Hex("#AFC4D8"), cloudLit = Hex("#FFFFFF"),
                fog = Hex("#C4DCEE"), fogDensity = 0.0009f,
                ambient = Hex("#8AA4C0"),
                lightColor = Hex("#FFF6E8"), lightIntensity = 1.1f,
            };
            return p;
        }

        // ------------------------------------------------------------------ Jumps

        /// <summary>
        /// Easy jumps: wide (20 m), flat course with S-bends, a wide hairpin and three short gaps (18 m, landing 3 m lower, lip 4°,
        /// landing slope 8°). Cleared from about 25 m/s - you only miss one when you nearly stop. Sunny dunes. About 2.1 km.
        /// Note: the hover probes reach 6 m, so on a crest the bike sticks to the road - air time only comes from gaps.
        /// </summary>
        static TrackPreset DuneHopper()
        {
            var p = new TrackPreset
            {
                id = "dune-hopper", sceneName = "DuneHopper", displayName = "Dune Hopper",
                nameKey = "track.dune.name", descriptionKey = "track.dune.desc",
                difficulty = TrackDifficulty.Easy,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 0, 0, 20),                                  // 0
                new PresetKnot(0, 0, 25, 20),                                 // 1
                new PresetKnot(0, 0, 105, 20),                                // 2
                new PresetKnot(0, 0, 130, 20),                                // 3
                new PresetKnot(0, 4, 205, 20).Pitch(4).Gap(),                 // 4
                new PresetKnot(0, 1, 223, 20).Pitch(-8),                      // 5
                new PresetKnot(0, -4, 293, 20),                               // 6
                new PresetKnot(0, -3, 333, 20),                               // 7
                new PresetKnot(16.1f, -2.7f, 393, 20, 7),                     // 8
                new PresetKnot(60, -2.3f, 436.9f, 20, 7),                     // 9
                new PresetKnot(120, -2, 453, 20, 4),                          // 10
                new PresetKnot(145.9f, -1, 456.4f, 20, -8),                   // 11
                new PresetKnot(170, 0, 466.4f, 20, -4),                       // 12
                new PresetKnot(191.7f, 0.1f, 478.9f, 20),                     // 13
                new PresetKnot(265.3f, 0.5f, 521.4f, 20),                     // 14
                new PresetKnot(338.9f, 0.9f, 563.9f, 20),                     // 15
                new PresetKnot(360.5f, 1, 576.4f, 20),                        // 16
                new PresetKnot(390.5f, 1.2f, 584.4f, 20, 14),                 // 17
                new PresetKnot(420.5f, 1.5f, 576.4f, 20, 14),                 // 18
                new PresetKnot(442.5f, 1.8f, 554.4f, 20, 14),                 // 19
                new PresetKnot(450.5f, 2, 524.4f, 20, 7),                     // 20
                new PresetKnot(450.5f, 1.9f, 499.4f, 20),                     // 21
                new PresetKnot(450.5f, 1.5f, 428.7f, 20),                     // 22
                new PresetKnot(450.5f, 1.1f, 357.9f, 20),                     // 23
                new PresetKnot(450.5f, 1, 332.9f, 20),                        // 24
                new PresetKnot(450.5f, 5, 257.9f, 20).Pitch(4).Gap(),         // 25
                new PresetKnot(450.5f, 2, 239.9f, 20).Pitch(-8),              // 26
                new PresetKnot(450.5f, -3, 169.9f, 20),                       // 27
                new PresetKnot(450.5f, -3, 129.9f, 20),                       // 28
                new PresetKnot(456, -2.5f, 99.1f, 20, -9),                    // 29
                new PresetKnot(471.6f, -2, 72, 20, -5),                       // 30
                new PresetKnot(488.9f, -1.7f, 40, 20, 9),                     // 31
                new PresetKnot(492, -1.3f, 3.7f, 20, 9),                      // 32
                new PresetKnot(480.6f, -1, -30.8f, 20, 5),                    // 33
                new PresetKnot(468.1f, -0.8f, -52.5f, 20),                    // 34
                new PresetKnot(421.3f, -0.2f, -133.5f, 20),                   // 35
                new PresetKnot(408.8f, 0, -155.2f, 20),                       // 36
                new PresetKnot(364.9f, 0, -199.1f, 20, 7),                    // 37
                new PresetKnot(304.9f, 0, -215.2f, 20, 7),                    // 38
                new PresetKnot(244.9f, 0, -199.1f, 20, 4),                    // 39
                new PresetKnot(218.9f, 0, -184.1f, 20),                       // 40
                new PresetKnot(153.9f, 4, -146.6f, 20).Pitch(4).Gap(),        // 41
                new PresetKnot(138.3f, 1, -137.6f, 20).Pitch(-8),             // 42
                new PresetKnot(84.6f, -3, -106.6f, 20),                       // 43
                new PresetKnot(50, -2, -86.6f, 20),                           // 44
                new PresetKnot(13.4f, -1, -50, 20, 8),                        // 45
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(3.3f, ItemType.Turbo, ItemType.Shield, ItemType.Turbo),
                new PresetPads(10.9f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(20.9f, ItemType.Turbo, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(28.7f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
                new PresetPads(37.6f, ItemType.Shield, ItemType.Turbo, ItemType.Autopilot),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#3A2418"), roadGlow = Hex("#FF7A2A") * 0.35f, edgeGlow = Hex("#FF2E9A") * 2.5f,
                groundBase = Hex("#D9A55A"), groundGlow = Hex("#FFD080") * 0.1f, groundDepth = 8f, groundTiling = 60f, groundSmoothness = 0.05f,
                props = TrackPropStyle.Dunes,
                propNeon = Hex("#FF2E9A") * 2.2f, propNeon2 = Hex("#2EE6FF") * 2.2f, propBody = Hex("#C98A48"),
                skyTop = Hex("#1F6FD0"), skyHorizon = Hex("#F6D7A6"), skyBottom = Hex("#C98A48"),
                sunElevation = 38f, sunAzimuth = 200f, sunSize = 3.5f,
                sunTop = Hex("#FFFFF0"), sunBottom = Hex("#FFF2B0"),
                clouds = true, cloudDark = Hex("#A8BCD8"), cloudLit = Hex("#FFFFFF"),
                fog = Hex("#E8C99A"), fogDensity = 0.0006f,
                ambient = Hex("#9A8C80"),
                lightColor = Hex("#FFF0D0"), lightIntensity = 1.3f,
            };
            return p;
        }

        /// <summary>
        /// Medium jumps: the road runs over the roofs of a city at night (16 m wide, a chicane, a block staircase and
        /// 90° street corners with radius about 40 m). Three gaps of 25, 30 and 35 m between the buildings (lip 5°, landing 4-5 m lower,
        /// landing slope 10°); you need about 35 m/s. About 2.3 km.
        /// </summary>
        static TrackPreset RooftopRun()
        {
            var p = new TrackPreset
            {
                id = "rooftop-run", sceneName = "RooftopRun", displayName = "Rooftop Run",
                nameKey = "track.rooftop.name", descriptionKey = "track.rooftop.desc",
                difficulty = TrackDifficulty.Medium,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 30, 0, 16),                                 // 0
                new PresetKnot(0, 30, 25, 16),                                // 1
                new PresetKnot(0, 30, 95, 16),                                // 2
                new PresetKnot(0, 30, 120, 16),                               // 3
                new PresetKnot(0, 34, 200, 16).Pitch(5).Gap(),                // 4
                new PresetKnot(0, 30, 225, 16).Pitch(-10),                    // 5
                new PresetKnot(0, 20, 305, 16),                               // 6
                new PresetKnot(0, 20, 335, 16),                               // 7
                new PresetKnot(-6, 20.5f, 357.5f, 16, -31),                   // 8
                new PresetKnot(-22.5f, 21, 374, 16, -16),                     // 9
                new PresetKnot(-39, 21.5f, 390.4f, 16, 31),                   // 10
                new PresetKnot(-45, 22, 412.9f, 16, 16),                      // 11
                new PresetKnot(-45, 22, 442.9f, 16),                          // 12
                new PresetKnot(-39, 22.3f, 465.4f, 16, 31),                   // 13
                new PresetKnot(-22.5f, 22.7f, 481.9f, 16, 31),                // 14
                new PresetKnot(0, 23, 487.9f, 16, 16),                        // 15
                new PresetKnot(25, 23.3f, 487.9f, 16),                        // 16
                new PresetKnot(110, 24.5f, 487.9f, 16),                       // 17
                new PresetKnot(195, 25.7f, 487.9f, 16),                       // 18
                new PresetKnot(220, 26, 487.9f, 16),                          // 19
                new PresetKnot(260, 29, 487.9f, 16),                          // 20
                new PresetKnot(340, 33, 487.9f, 16).Pitch(5).Gap(),           // 21
                new PresetKnot(370, 29, 487.9f, 16).Pitch(-10),               // 22
                new PresetKnot(450, 19, 487.9f, 16),                          // 23
                new PresetKnot(490, 22, 487.9f, 16),                          // 24
                new PresetKnot(512.5f, 22.3f, 481.9f, 16, 31),                // 25
                new PresetKnot(529, 22.7f, 465.4f, 16, 31),                   // 26
                new PresetKnot(535, 23, 442.9f, 16, 16),                      // 27
                new PresetKnot(535, 23.6f, 417.9f, 16),                       // 28
                new PresetKnot(535, 24.4f, 387.9f, 16),                       // 29
                new PresetKnot(535, 25, 362.9f, 16),                          // 30
                new PresetKnot(529.6f, 25.3f, 342.9f, 16, 35),                // 31
                new PresetKnot(515, 25.7f, 328.3f, 16, 35),                   // 32
                new PresetKnot(495, 26, 322.9f, 16, 18),                      // 33
                new PresetKnot(470, 26.2f, 322.9f, 16),                       // 34
                new PresetKnot(420, 26.8f, 322.9f, 16),                       // 35
                new PresetKnot(395, 27, 322.9f, 16),                          // 36
                new PresetKnot(375, 27.3f, 317.6f, 16, -35),                  // 37
                new PresetKnot(360.4f, 27.7f, 302.9f, 16, -35),               // 38
                new PresetKnot(355, 28, 282.9f, 16, -18),                     // 39
                new PresetKnot(355, 28.1f, 257.9f, 16),                       // 40
                new PresetKnot(355, 28.7f, 157, 16),                          // 41
                new PresetKnot(355, 29.3f, 56, 16),                           // 42
                new PresetKnot(355, 29.9f, -45, 16),                          // 43
                new PresetKnot(355, 30, -70, 16),                             // 44
                new PresetKnot(350.3f, 30.3f, -87.5f, 16, 40),                // 45
                new PresetKnot(337.5f, 30.7f, -100.3f, 16, 40),               // 46
                new PresetKnot(320, 31, -105, 16, 20),                        // 47
                new PresetKnot(290, 33, -105, 16),                            // 48
                new PresetKnot(210, 38, -105, 16).Pitch(5).Gap(),             // 49
                new PresetKnot(175, 33, -105, 16).Pitch(-10),                 // 50
                new PresetKnot(95, 21, -105, 16),                             // 51
                new PresetKnot(70, 21.5f, -105, 16),                          // 52
                new PresetKnot(45, 22, -105, 16),                             // 53
                new PresetKnot(22.5f, 23, -99, 16, 31),                       // 54
                new PresetKnot(6, 24, -82.5f, 16, 31),                        // 55
                new PresetKnot(0, 25, -60, 16, 16),                           // 56
                new PresetKnot(0, 27.1f, -35, 16),                            // 57
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(3.4f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(16.1f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(22.8f, ItemType.Turbo, ItemType.Turbo, ItemType.Autopilot),
                new PresetPads(38f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
                new PresetPads(45.7f, ItemType.Shield, ItemType.Turbo, ItemType.Missile),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#0C1010"), roadGlow = Hex("#FF8A00") * 0.4f, edgeGlow = Hex("#39FF14") * 2.5f,
                groundBase = Hex("#050808"), groundGlow = Hex("#FF8A00") * 0.4f, groundDepth = 30f, groundTiling = 120f,
                props = TrackPropStyle.Rooftops,
                propNeon = Hex("#39FF14") * 2.2f, propNeon2 = Hex("#FF8A00") * 2.4f, propBody = Hex("#121618"),
                skyTop = Hex("#020509"), skyHorizon = Hex("#0F3A3A"), skyBottom = Hex("#04080A"),
                sunElevation = 28f, sunAzimuth = 300f, sunSize = 2.5f,
                sunTop = Hex("#F0FFF0"), sunBottom = Hex("#B0FFD0"),
                stars = 0.25f, clouds = true, cloudDark = Hex("#061212"), cloudLit = Hex("#2AD0A0"),
                fog = Hex("#0A1E1E"), fogDensity = 0.0013f,
                ambient = Hex("#23332F"),
                lightColor = Hex("#C0FFE0"), lightIntensity = 0.5f,
            };
            return p;
        }

        /// <summary>
        /// Hard jumps: narrow (14 m) with a chicane, a serpentine, a switchback and an S-bend. A 30 m gap (about 38 m/s) and the canyon:
        /// a 50 m gap 70 m above the canyon floor (lip 8°, landing 8 m lower, then 120 m downhill at 12°) - take it at
        /// 40 m/s or more. Red rock at dusk. About 2.5 km.
        /// </summary>
        static TrackPreset CanyonLeap()
        {
            var p = new TrackPreset
            {
                id = "canyon-leap", sceneName = "CanyonLeap", displayName = "Canyon Leap",
                nameKey = "track.canyon.name", descriptionKey = "track.canyon.desc",
                difficulty = TrackDifficulty.Hard,
            };
            p.knots.AddRange(new[]
            {
                new PresetKnot(0, 50, 0, 14),                                 // 0
                new PresetKnot(0, 50, 25, 14),                                // 1
                new PresetKnot(0, 50, 75, 14),                                // 2
                new PresetKnot(0, 50, 100, 14),                               // 3
                new PresetKnot(-3.8f, 50, 119.1f, 14, -34),                   // 4
                new PresetKnot(-14.6f, 50, 135.4f, 14, -17),                  // 5
                new PresetKnot(-25.5f, 50.5f, 151.6f, 14, 34),                // 6
                new PresetKnot(-29.3f, 51, 170.7f, 14, 17),                   // 7
                new PresetKnot(-29.3f, 52, 210.7f, 14),                       // 8
                new PresetKnot(-29.3f, 56, 290.7f, 14).Pitch(6).Gap(),        // 9
                new PresetKnot(-29.3f, 51, 320.7f, 14).Pitch(-11),            // 10
                new PresetKnot(-29.3f, 41, 390.7f, 14),                       // 11
                new PresetKnot(-29.3f, 40, 430.7f, 14),                       // 12
                new PresetKnot(-21.9f, 40.3f, 458.2f, 14, 31),                // 13
                new PresetKnot(-1.8f, 40.7f, 478.3f, 14, 31),                 // 14
                new PresetKnot(25.7f, 41, 485.7f, 14, 15),                    // 15
                new PresetKnot(65.7f, 42, 485.7f, 14),                        // 16
                new PresetKnot(90.7f, 42.5f, 492.4f, 14, -34),                // 17
                new PresetKnot(109, 43, 510.7f, 14, -17),                     // 18
                new PresetKnot(125.5f, 43.2f, 527.2f, 14, 37),                // 19
                new PresetKnot(148, 43.5f, 533.2f, 14, 37),                   // 20
                new PresetKnot(170.5f, 43.8f, 527.2f, 14, 37),                // 21
                new PresetKnot(187, 44, 510.7f, 14, 19),                      // 22
                new PresetKnot(205.3f, 44.5f, 492.4f, 14, -34),               // 23
                new PresetKnot(230.3f, 45, 485.7f, 14, -17),                  // 24
                new PresetKnot(255.3f, 45.2f, 485.7f, 14),                    // 25
                new PresetKnot(319.6f, 45.8f, 485.7f, 14),                    // 26
                new PresetKnot(344.6f, 46, 485.7f, 14),                       // 27
                new PresetKnot(369.6f, 46.3f, 479, 14, 34),                   // 28
                new PresetKnot(387.9f, 46.7f, 460.7f, 14, 34),                // 29
                new PresetKnot(394.6f, 47, 435.7f, 14, 17),                   // 30
                new PresetKnot(394.6f, 47.4f, 410.7f, 14),                    // 31
                new PresetKnot(394.6f, 48, 375.7f, 14),                       // 32
                new PresetKnot(394.6f, 54, 275.7f, 14).Pitch(8).Gap(),        // 33
                new PresetKnot(394.6f, 46, 225.7f, 14).Pitch(-12),            // 34
                new PresetKnot(394.6f, 22, 105.7f, 14),                       // 35
                new PresetKnot(394.6f, 21.6f, 80.7f, 14),                     // 36
                new PresetKnot(394.6f, 20.4f, 10.7f, 14),                     // 37
                new PresetKnot(394.6f, 20, -14.3f, 14),                       // 38
                new PresetKnot(398.8f, 20, -41.4f, 14, -19),                  // 39
                new PresetKnot(410.9f, 20, -65.9f, 14, -9),                   // 40
                new PresetKnot(423, 20, -90.5f, 14, 19),                      // 41
                new PresetKnot(427.2f, 20, -117.5f, 14, 9),                   // 42
                new PresetKnot(427.2f, 20, -142.5f, 14),                      // 43
                new PresetKnot(427.2f, 20, -242.5f, 14),                      // 44
                new PresetKnot(427.2f, 20, -267.5f, 14),                      // 45
                new PresetKnot(419.8f, 20.3f, -295, 14, 31),                  // 46
                new PresetKnot(399.7f, 20.7f, -315.2f, 14, 31),               // 47
                new PresetKnot(372.2f, 21, -322.5f, 14, 15),                  // 48
                new PresetKnot(332.2f, 22, -322.5f, 14),                      // 49
                new PresetKnot(315.5f, 22.5f, -318.3f, 14, 40),               // 50
                new PresetKnot(302.9f, 23, -306.8f, 14, 40),                  // 51
                new PresetKnot(297.3f, 23.5f, -290.6f, 14, 40),               // 52
                new PresetKnot(300, 24, -273.7f, 14, 40),                     // 53
                new PresetKnot(310.4f, 24.5f, -260.1f, 14, 40),               // 54
                new PresetKnot(326.1f, 25, -253.1f, 14, 20),                  // 55
                new PresetKnot(341.7f, 25.8f, -246.1f, 14, -40),              // 56
                new PresetKnot(352.1f, 26.7f, -232.5f, 14, -40),              // 57
                new PresetKnot(354.9f, 27.5f, -215.5f, 14, -40),              // 58
                new PresetKnot(349.2f, 28.3f, -199.4f, 14, -40),              // 59
                new PresetKnot(336.6f, 29.2f, -187.8f, 14, -40),              // 60
                new PresetKnot(320, 30, -183.6f, 14, -20),                    // 61
                new PresetKnot(295, 30.8f, -183.6f, 14),                      // 62
                new PresetKnot(190, 34, -183.6f, 14),                         // 63
                new PresetKnot(85, 37.2f, -183.6f, 14),                       // 64
                new PresetKnot(60, 38, -183.6f, 14),                          // 65
                new PresetKnot(30, 39.7f, -175.6f, 14, 28),                   // 66
                new PresetKnot(8, 41.3f, -153.6f, 14, 28),                    // 67
                new PresetKnot(-0, 43, -123.6f, 14, 14),                      // 68
                new PresetKnot(-0, 44.4f, -98.6f, 14),                        // 69
                new PresetKnot(-0, 48.6f, -25, 14),                           // 70
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(6.7f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(18.5f, ItemType.Missile, ItemType.Shockwave, ItemType.Shield),
                new PresetPads(34.8f, ItemType.Turbo, ItemType.Turbo, ItemType.Turbo),
                new PresetPads(43f, ItemType.Shield, ItemType.Missile, ItemType.Autopilot),
                new PresetPads(60.9f, ItemType.Turbo, ItemType.Shockwave, ItemType.Missile),
            });
            p.theme = new TrackTheme
            {
                roadBase = Hex("#1A0E0A"), roadGlow = Hex("#FF4A10") * 0.4f, edgeGlow = Hex("#FFE020") * 2.6f,
                groundBase = Hex("#3A140A"), groundGlow = Hex("#FF4A10") * 0.15f, groundDepth = 40f, groundTiling = 90f, groundSmoothness = 0.1f,
                props = TrackPropStyle.Canyon,
                propNeon = Hex("#FFE020") * 2.4f, propNeon2 = Hex("#FF4A10") * 2.4f, propBody = Hex("#7A2E16"),
                skyTop = Hex("#24103A"), skyHorizon = Hex("#FF6A3A"), skyBottom = Hex("#2A0E08"),
                sunElevation = 4f, sunAzimuth = 180f, sunSize = 7f,
                sunTop = Hex("#FFE8A0"), sunBottom = Hex("#FF5020"),
                stars = 0.15f, clouds = true, cloudDark = Hex("#2A0E18"), cloudLit = Hex("#FF8A40"),
                fog = Hex("#7A3020"), fogDensity = 0.0009f,
                ambient = Hex("#5A3030"),
                lightColor = Hex("#FFB070"), lightIntensity = 1.1f,
            };
            return p;
        }
    }
}
