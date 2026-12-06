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
        /// Easy: wide (18-20 m) desert loop with one flyover - the track curls into an inner loop and passes 18 m under itself.
        /// Gentle climbs (at most 4 %), banks up to 12°, turn radius 60 m and more. Dusk with a low sun, obelisks and cacti. About 2.4 km.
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
                new PresetKnot(0, 9.1f, 0, 18, -4, 0, 1.5f),              // 0 start/finish, gentle climb
                new PresetKnot(0, 10f, 100, 18, -4, 0, 1.5f),             // 1
                new PresetKnot(-36, 11f, 193, 18, -4, 0, 1.5f),           // 2
                new PresetKnot(-102, 12.2f, 266, 18, -4, 0, 1.5f),        // 3
                new PresetKnot(-192, 13.7f, 309, 18, -4, 0, 1.5f),        // 4
                new PresetKnot(-291, 15.4f, 315, 18, -4, 0, 1.5f),        // 5
                new PresetKnot(-384, 16.9f, 279, 18, -4, 0, 1.5f),        // 6
                new PresetKnot(-452, 18f, 207, 18, -4, 0, 1.5f),          // 7 top of the flyover
                new PresetKnot(-479, 18.2f, 112, 18, -4, 0, 1.5f),        // 8 flyover (the inner loop passes 18 m below)
                new PresetKnot(-452, 17.4f, 17, 18, -8, 0, 1.5f),         // 9
                new PresetKnot(-375, 15.4f, -43, 18, -8, 0, 1.5f),        // 10
                new PresetKnot(-278, 12.5f, -37, 20, -12, 20, 1.5f),      // 11
                new PresetKnot(-220, 9.1f, 41, 20, -12, 20, 1.5f),        // 12 inner loop
                new PresetKnot(-247, 5.7f, 134, 20, -12, 20, 1.5f),       // 13
                new PresetKnot(-335, 2.8f, 175, 18, -8, 0, 1.5f),         // 14
                new PresetKnot(-428, 0.9f, 145, 18, -8, 0, 1.5f),         // 15
                new PresetKnot(-487, 0, 66, 18, -4, 0, 1.5f),             // 16 underpass
                new PresetKnot(-496, 0.3f, -32, 18, -4, 0, 1.5f),         // 17
                new PresetKnot(-458, 1.4f, -123, 18, -4, 0, 1.5f),        // 18
                new PresetKnot(-384, 2.9f, -190, 18, -4, 0, 1.5f),        // 19
                new PresetKnot(-289, 4.5f, -220, 18, -4, 0, 1.5f),        // 20
                new PresetKnot(-190, 6f, -211, 18, -4, 0, 1.5f),          // 21
                new PresetKnot(-102, 7.3f, -167, 18, -4, 0, 1.5f),        // 22
                new PresetKnot(-35, 8.3f, -93, 18, -4, 0, 1.5f),          // 23
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(1.5f, ItemType.Turbo, ItemType.Shield, ItemType.Autopilot),
                new PresetPads(5.5f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(9.5f, ItemType.Shield, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(16.5f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
                new PresetPads(20.5f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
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
        /// Medium: night city highway. Two tight spiral ramps (radius about 35 m, banked 38°, slightly dished) take you up
        /// to an elevated ring road 27 m high and down again; the road crosses itself twice. Width 15-18 m. About 2.9 km.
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
                new PresetKnot(0, 0, 0, 15, -5),                          // 0 start/finish
                new PresetKnot(0, 0, 97, 15, -5),                         // 1
                new PresetKnot(-38, 0, 185, 15, -5),                      // 2
                new PresetKnot(-108, 0.2f, 250, 15, -5),                  // 3
                new PresetKnot(-200, 0.8f, 277, 15, -5),                  // 4 under the ring road
                new PresetKnot(-293, 2.2f, 256, 15, -12),                 // 5
                new PresetKnot(-354, 5.1f, 184, 16, -22),                 // 6 spiral ramp up
                new PresetKnot(-340, 10.2f, 93, 18, -38, 40),             // 7 spiral ramp (curl)
                new PresetKnot(-252, 16.9f, 75, 18, -38, 40),             // 8 curl
                new PresetKnot(-203, 22f, 153, 16, -22),                  // 9
                new PresetKnot(-232, 24.9f, 243, 15, -12),                // 10 over the lower road
                new PresetKnot(-309, 26.3f, 299, 15, -5),                 // 11 elevated ring road (27 m)
                new PresetKnot(-405, 26.9f, 309, 15, -5),                 // 12
                new PresetKnot(-494, 27f, 277, 15, -5),                   // 13
                new PresetKnot(-563, 27.1f, 210, 15, -5),                 // 14
                new PresetKnot(-601, 27.1f, 121, 15, -5),                 // 15
                new PresetKnot(-600, 27.1f, 25, 15, -5),                  // 16
                new PresetKnot(-563, 27f, -63, 15, -5),                   // 17
                new PresetKnot(-493, 26.9f, -128, 15, -5),                // 18
                new PresetKnot(-401, 26.2f, -156, 15, -5),                // 19
                new PresetKnot(-308, 24.8f, -134, 15, -12),               // 20 over the lower road
                new PresetKnot(-246, 22f, -62, 16, -22),                  // 21
                new PresetKnot(-261, 16.9f, 29, 18, -38, 40),             // 22 spiral ramp down
                new PresetKnot(-349, 10.2f, 47, 18, -38, 40),             // 23 curl
                new PresetKnot(-397, 5.1f, -32, 16, -22),                 // 24
                new PresetKnot(-368, 2.2f, -122, 15, -12),                // 25 under the ring road
                new PresetKnot(-291, 0.8f, -178, 15, -5),                 // 26
                new PresetKnot(-196, 0.2f, -188, 15, -5),                 // 27
                new PresetKnot(-106, 0, -155, 15, -5),                    // 28
                new PresetKnot(-37, 0, -88, 15, -5),                      // 29
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(1.5f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(3.5f, ItemType.Shockwave, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(12.5f, ItemType.Missile, ItemType.Shield, ItemType.Shockwave),
                new PresetPads(16.5f, ItemType.Turbo, ItemType.Missile, ItemType.Autopilot),
                new PresetPads(18.5f, ItemType.Shield, ItemType.Turbo, ItemType.Shockwave),
                new PresetPads(27.5f, ItemType.Autopilot, ItemType.Missile, ItemType.Shield),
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
        /// Hard: a trefoil knot - three lobes, the road crosses itself three times, always alternating over and under
        /// (23 m apart). Three steep hills (up to 20 %), a closed tube on the first climb, a half-pipe lobe, banks up to 45°,
        /// width 12 m. A bright day on a glacier: ice spires and snowy peaks. About 2.1 km.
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
                new PresetKnot(0, 0.9f, 0, 12, -10, 0, 1f),               // 0 start/finish
                new PresetKnot(0, 1.9f, 94, 12, -8, 0, 1f),               // 1
                new PresetKnot(-38, 10.4f, 181, 24, 0, 300),              // 2 tube, climbing
                new PresetKnot(-103, 21.2f, 250, 24, 0, 300),             // 3 tube
                new PresetKnot(-187, 29.8f, 294, 12, -8, 0, 1f),          // 4 first summit
                new PresetKnot(-282, 30.9f, 300, 12, -30, 0, 1f),         // 5
                new PresetKnot(-359, 19.1f, 248, 12, -45, 0, 1f),         // 6 lobe 1
                new PresetKnot(-354, 3.4f, 157, 12, -35, 0, 1f),          // 7
                new PresetKnot(-282, 0.4f, 96, 12, -8, 0, 1f),            // 8
                new PresetKnot(-190, 7f, 75, 12, -8, 0, 1f),              // 9
                new PresetKnot(-96, 17.6f, 86, 12, -8, 0, 1f),            // 10
                new PresetKnot(-10, 27.5f, 128, 12, -8, 0, 1f),           // 11
                new PresetKnot(54, 31.7f, 197, 12, -30, 0, 1f),           // 12 second summit
                new PresetKnot(72, 24.5f, 290, 18, 0, 150),               // 13 half-pipe lobe
                new PresetKnot(11, 7.5f, 356, 12, -30, 0, 1f),            // 14
                new PresetKnot(-82, 0, 345, 12, -8, 0, 1f),               // 15
                new PresetKnot(-155, 4.1f, 285, 12, -8, 0, 1f),           // 16
                new PresetKnot(-202, 13.9f, 203, 12, -8, 0, 1f),          // 17
                new PresetKnot(-219, 24.6f, 109, 12, -8, 0, 1f),          // 18
                new PresetKnot(-204, 31.3f, 15, 12, -8, 0, 1f),           // 19 third summit
                new PresetKnot(-148, 28.6f, -60, 12, -35, 0, 1f),         // 20
                new PresetKnot(-58, 13f, -73, 12, -45, 0, 1f),            // 21 lobe 3
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(0.5f, ItemType.Shield, ItemType.Turbo),
                new PresetPads(4.5f, ItemType.Missile, ItemType.Shockwave),
                new PresetPads(8.5f, ItemType.Turbo, ItemType.Autopilot),
                new PresetPads(10.5f, ItemType.Shield, ItemType.Missile),
                new PresetPads(16.5f, ItemType.Shockwave, ItemType.Turbo),
                new PresetPads(18.5f, ItemType.Autopilot, ItemType.Shield),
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
        /// Easy jumps: wide (20 m), flat rounded-rectangle course with three short gaps (18 m, landing 3 m lower, lip 4°,
        /// landing slope 8°). Cleared from about 25 m/s - you only miss one when you nearly stop. Sunny dunes. About 2 km.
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
                new PresetKnot(0, 0, 0, 20, 0),                           // 0 start/finish
                new PresetKnot(0, 0, 25, 20, 0),                          // 1
                new PresetKnot(0, 0, 105, 20, 0),                         // 2
                new PresetKnot(0, 0, 130, 20, 0),                         // 3
                new PresetKnot(0, 4, 205, 20, 0).Pitch(4).Gap(),          // 4 lip, 18 m gap
                new PresetKnot(0, 1, 223, 20, 0).Pitch(-8),               // 5 landing
                new PresetKnot(0, -4, 293, 20, 0),                        // 6
                new PresetKnot(0, -4.6f, 318, 20, 0),                     // 7
                new PresetKnot(0, -5.4f, 358, 20, 0),                     // 8
                new PresetKnot(0, -6, 383, 20, 0),                        // 9
                new PresetKnot(16.1f, -5.7f, 443, 20, 8),                 // 10
                new PresetKnot(60, -5.3f, 486.9f, 20, 8),                 // 11
                new PresetKnot(120, -5, 503, 20, 8),                      // 12
                new PresetKnot(145, -4.5f, 503, 20, 0),                   // 13
                new PresetKnot(255, -2.5f, 503, 20, 0),                   // 14
                new PresetKnot(280, -2, 503, 20, 0),                      // 15
                new PresetKnot(340, -1.3f, 486.9f, 20, 8),                // 16
                new PresetKnot(383.9f, -0.7f, 443, 20, 8),                // 17
                new PresetKnot(400, 0, 383, 20, 8),                       // 18
                new PresetKnot(400, 0.3f, 358, 20, 0),                    // 19
                new PresetKnot(400, 0.7f, 328, 20, 0),                    // 20
                new PresetKnot(400, 1, 303, 20, 0),                       // 21
                new PresetKnot(400, 5, 228, 20, 0).Pitch(4).Gap(),        // 22 lip, 18 m gap
                new PresetKnot(400, 2, 210, 20, 0).Pitch(-8),             // 23 landing
                new PresetKnot(400, -3, 140, 20, 0),                      // 24
                new PresetKnot(400, -3.2f, 115, 20, 0),                   // 25
                new PresetKnot(400, -4, 22.5f, 20, 0),                    // 26
                new PresetKnot(400, -4.8f, -70, 20, 0),                   // 27
                new PresetKnot(400, -5, -95, 20, 0),                      // 28
                new PresetKnot(383.9f, -4, -155, 20, 8),                  // 29
                new PresetKnot(340, -3, -198.9f, 20, 8),                  // 30
                new PresetKnot(280, -2, -215, 20, 8),                     // 31
                new PresetKnot(190, 4, -215, 20, 0).Pitch(4).Gap(),       // 32 lip, 18 m gap
                new PresetKnot(172, 1, -215, 20, 0).Pitch(-8),            // 33 landing
                new PresetKnot(110, -3, -215, 20, 0),                     // 34
                new PresetKnot(55, -2.3f, -200.3f, 20, 8),                // 35
                new PresetKnot(14.7f, -1.7f, -160, 20, 8),                // 36
                new PresetKnot(0, -1, -105, 20, 8),                       // 37
                new PresetKnot(0, -0.8f, -80, 20, 0),                     // 38
                new PresetKnot(0, -0.2f, -25, 20, 0),                     // 39
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(2f, ItemType.Turbo, ItemType.Shield, ItemType.Turbo),
                new PresetPads(14f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(20f, ItemType.Turbo, ItemType.Autopilot, ItemType.Turbo),
                new PresetPads(27f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
                new PresetPads(34f, ItemType.Shield, ItemType.Turbo, ItemType.Autopilot),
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
        /// Medium jumps: the road runs over the roofs of a city at night (16 m wide, 90° street corners with radius
        /// about 40 m, banked 20°). Three gaps of 25, 30 and 35 m between the buildings (lip 5°, landing 4-5 m lower,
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
                new PresetKnot(0, 30, 0, 16, 0),                          // 0 start/finish
                new PresetKnot(0, 30, 25, 16, 0),                         // 1
                new PresetKnot(0, 30, 125, 16, 0),                        // 2
                new PresetKnot(0, 30, 150, 16, 0),                        // 3
                new PresetKnot(0, 34, 230, 16, 0).Pitch(5).Gap(),         // 4 lip, 25 m gap
                new PresetKnot(0, 30, 255, 16, 0).Pitch(-10),             // 5 landing on the next roof
                new PresetKnot(0, 20, 335, 16, 0),                        // 6
                new PresetKnot(0, 20, 360, 16, 0),                        // 7
                new PresetKnot(0, 20, 395, 16, 0),                        // 8
                new PresetKnot(6, 20.7f, 417.5f, 16, 20),                 // 9
                new PresetKnot(22.5f, 21.3f, 434, 16, 20),                // 10
                new PresetKnot(45, 22, 440, 16, 20),                      // 11
                new PresetKnot(70, 22.8f, 440, 16, 0),                    // 12
                new PresetKnot(140, 25.2f, 440, 16, 0),                   // 13
                new PresetKnot(165, 26, 440, 16, 0),                      // 14
                new PresetKnot(187.5f, 26.7f, 434, 16, 20),               // 15
                new PresetKnot(204, 27.3f, 417.5f, 16, 20),               // 16
                new PresetKnot(210, 28, 395, 16, 20),                     // 17
                new PresetKnot(210, 28.5f, 370, 16, 0),                   // 18
                new PresetKnot(210, 29.5f, 320, 16, 0),                   // 19
                new PresetKnot(210, 30, 295, 16, 0),                      // 20
                new PresetKnot(216, 30.7f, 272.5f, 16, -20),              // 21 left-hander
                new PresetKnot(232.5f, 31.3f, 256, 16, -20),              // 22
                new PresetKnot(255, 32, 250, 16, -20),                    // 23
                new PresetKnot(280, 32.4f, 250, 16, 0),                   // 24
                new PresetKnot(325, 33, 250, 16, 0),                      // 25
                new PresetKnot(405, 37, 250, 16, 0).Pitch(5).Gap(),       // 26 lip, 30 m gap
                new PresetKnot(435, 33, 250, 16, 0).Pitch(-10),           // 27 landing
                new PresetKnot(515, 23, 250, 16, 0),                      // 28
                new PresetKnot(540, 23, 250, 16, 0),                      // 29
                new PresetKnot(585, 23, 250, 16, 0),                      // 30
                new PresetKnot(610, 23.3f, 243.3f, 16, 20),               // 31
                new PresetKnot(628.3f, 23.7f, 225, 16, 20),               // 32
                new PresetKnot(635, 24, 200, 16, 20),                     // 33
                new PresetKnot(635, 24.8f, 175, 16, 0),                   // 34
                new PresetKnot(635, 27.2f, 91.7f, 16, 0),                 // 35
                new PresetKnot(635, 29.8f, 8.3f, 16, 0),                  // 36
                new PresetKnot(635, 32.2f, -75, 16, 0),                   // 37
                new PresetKnot(635, 33, -100, 16, 0),                     // 38
                new PresetKnot(628.3f, 33.3f, -125, 16, 20),              // 39
                new PresetKnot(610, 33.7f, -143.3f, 16, 20),              // 40
                new PresetKnot(585, 34, -150, 16, 20),                    // 41
                new PresetKnot(555, 34, -150, 16, 0),                     // 42
                new PresetKnot(475, 39, -150, 16, 0).Pitch(5).Gap(),      // 43 lip, 35 m gap
                new PresetKnot(440, 34, -150, 16, 0).Pitch(-10),          // 44 landing
                new PresetKnot(360, 22, -150, 16, 0),                     // 45
                new PresetKnot(335, 22, -150, 16, 0),                     // 46
                new PresetKnot(248.3f, 22, -150, 16, 0),                  // 47
                new PresetKnot(161.7f, 22, -150, 16, 0),                  // 48
                new PresetKnot(75, 22, -150, 16, 0),                      // 49
                new PresetKnot(50, 22, -150, 16, 0),                      // 50
                new PresetKnot(25, 22.7f, -143.3f, 16, 20),               // 51
                new PresetKnot(6.7f, 23.3f, -125, 16, 20),                // 52
                new PresetKnot(0, 24, -100, 16, 20),                     // 53
                new PresetKnot(0, 25.5f, -75, 16, 0),                    // 54
                new PresetKnot(0, 28.5f, -25, 16, 0),                    // 55
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(2f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(13f, ItemType.Missile, ItemType.Turbo, ItemType.Shield),
                new PresetPads(24f, ItemType.Turbo, ItemType.Turbo, ItemType.Autopilot),
                new PresetPads(35.5f, ItemType.Shockwave, ItemType.Turbo, ItemType.Missile),
                new PresetPads(47.5f, ItemType.Shield, ItemType.Turbo, ItemType.Missile),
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
        /// Hard jumps: narrow (14 m) with a tight chicane and a serpentine. A 30 m gap (about 38 m/s) and the canyon:
        /// a 50 m gap 70 m above the canyon floor (lip 8°, landing 8 m lower, then 120 m downhill at 12°) - take it at
        /// 40 m/s or more. Red rock at dusk. About 2.3 km.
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
                new PresetKnot(0, 50, 0, 14, 0),                          // 0 start/finish on the plateau
                new PresetKnot(0, 50, 25, 14, 0),                         // 1
                new PresetKnot(0, 50, 110, 14, 0),                        // 2
                new PresetKnot(0, 50, 195, 14, 0),                        // 3
                new PresetKnot(0, 50, 220, 14, 0),                        // 4
                new PresetKnot(6, 50.3f, 242.5f, 14, 20),                 // 5 chicane
                new PresetKnot(22.5f, 50.7f, 259, 14, 20),                // 6
                new PresetKnot(45, 51, 265, 14, 20),                      // 7
                new PresetKnot(67.5f, 51.3f, 271, 14, -20),               // 8
                new PresetKnot(84, 51.7f, 287.5f, 14, -20),               // 9
                new PresetKnot(90, 52, 310, 14, -20),                     // 10
                new PresetKnot(90, 52, 350, 14, 0),                       // 11
                new PresetKnot(90, 56, 430, 14, 0).Pitch(6).Gap(),        // 12 lip, 30 m gap
                new PresetKnot(90, 51, 460, 14, 0).Pitch(-11),            // 13 landing
                new PresetKnot(90, 41, 530, 14, 0),                       // 14
                new PresetKnot(90, 40.6f, 555, 14, 0),                    // 15
                new PresetKnot(90, 40, 590, 14, 0),                       // 16
                new PresetKnot(96, 40.3f, 612.5f, 14, 20),                // 17
                new PresetKnot(112.5f, 40.7f, 629, 14, 20),               // 18
                new PresetKnot(135, 41, 635, 14, 20),                     // 19
                new PresetKnot(160, 41.5f, 635, 14, 0),                   // 20
                new PresetKnot(261.4f, 43.5f, 635, 14, 0),                // 21
                new PresetKnot(286.4f, 44, 635, 14, 0),                   // 22
                new PresetKnot(308.9f, 44.7f, 629, 14, 20),               // 23
                new PresetKnot(325.4f, 45.3f, 612.5f, 14, 20),            // 24
                new PresetKnot(331.4f, 46, 590, 14, 20),                  // 25
                new PresetKnot(331.4f, 46.3f, 565, 14, 0),                // 26
                new PresetKnot(331.4f, 47, 495, 14, 0),                   // 27
                new PresetKnot(331.4f, 47.7f, 425, 14, 0),                // 28
                new PresetKnot(331.4f, 48, 400, 14, 0),                   // 29
                new PresetKnot(331.4f, 54, 300, 14, 0).Pitch(8).Gap(),    // 30 lip of the canyon: 50 m gap
                new PresetKnot(331.4f, 46, 250, 14, 0).Pitch(-12),        // 31 landing, long downhill
                new PresetKnot(331.4f, 22, 130, 14, 0),                   // 32
                new PresetKnot(331.4f, 21.8f, 105, 14, 0),                // 33
                new PresetKnot(331.4f, 21.3f, 21.7f, 14, 0),              // 34
                new PresetKnot(331.4f, 20.7f, -61.7f, 14, 0),             // 35
                new PresetKnot(331.4f, 20.2f, -145, 14, 0),               // 36
                new PresetKnot(331.4f, 20, -170, 14, 0),                  // 37
                new PresetKnot(324.7f, 20.7f, -195, 14, 20),              // 38
                new PresetKnot(306.4f, 21.3f, -213.3f, 14, 20),           // 39
                new PresetKnot(281.4f, 22, -220, 14, 20),                 // 40
                new PresetKnot(241.4f, 24, -220, 14, 0),                  // 41
                new PresetKnot(222.3f, 26, -223.8f, 14, -20),             // 42 serpentine climb back up
                new PresetKnot(206, 28, -234.6f, 14, -20),                // 43
                new PresetKnot(183.6f, 29.7f, -247.6f, 14, 20),           // 44
                new PresetKnot(157.7f, 31.3f, -247.6f, 14, 20),           // 45
                new PresetKnot(135.3f, 33, -234.6f, 14, 20),              // 46
                new PresetKnot(119.1f, 34.5f, -223.8f, 14, -20),          // 47
                new PresetKnot(100, 36, -220, 14, -20),                   // 48
                new PresetKnot(75, 38, -220, 14, 0),                      // 49
                new PresetKnot(50, 40, -220, 14, 0),                      // 50
                new PresetKnot(25, 40.7f, -213.3f, 14, 20),               // 51
                new PresetKnot(6.7f, 41.3f, -195, 14, 20),                // 52
                new PresetKnot(0, 42, -170, 14, 20),                     // 53
                new PresetKnot(0, 43.2f, -145, 14, 0),                   // 54
                new PresetKnot(0, 46, -85, 14, 0),                       // 55
                new PresetKnot(0, 48.8f, -25, 14, 0),                    // 56
            });
            p.pads.AddRange(new[]
            {
                new PresetPads(2f, ItemType.Turbo, ItemType.Shield, ItemType.Missile),
                new PresetPads(20.5f, ItemType.Missile, ItemType.Shockwave, ItemType.Shield),
                new PresetPads(27.5f, ItemType.Turbo, ItemType.Turbo, ItemType.Turbo),
                new PresetPads(34f, ItemType.Shield, ItemType.Missile, ItemType.Autopilot),
                new PresetPads(49.5f, ItemType.Turbo, ItemType.Shockwave, ItemType.Missile),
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
