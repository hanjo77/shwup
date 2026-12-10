using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the league unlock rules and the league's effect on the AI.</summary>
    public class LeagueTests
    {
        static readonly List<string> Tracks = new List<string> { "a", "b", null, "c" }; // null = empty catalog slot

        [Test]
        public void Qualifies_UpToTheNeededPlace()
        {
            Assert.That(LeagueRules.Qualifies(1, 3), Is.True);
            Assert.That(LeagueRules.Qualifies(3, 3), Is.True);
            Assert.That(LeagueRules.Qualifies(4, 3), Is.False);
            Assert.That(LeagueRules.Qualifies(2, 1), Is.False);
            Assert.That(LeagueRules.Qualifies(0, 3), Is.False, "0 = no finish");
        }

        [Test]
        public void FirstTrack_IsAlwaysOpen_OthersNeedThePreviousOne()
        {
            var none = new HashSet<string>();
            Assert.That(LeagueRules.IsTrackUnlocked(Tracks, 0, none), Is.True);
            Assert.That(LeagueRules.IsTrackUnlocked(Tracks, 1, none), Is.False);

            var afterA = new HashSet<string> { "a" };
            Assert.That(LeagueRules.IsTrackUnlocked(Tracks, 1, afterA), Is.True);
            Assert.That(LeagueRules.IsTrackUnlocked(Tracks, 3, afterA), Is.False);

            var afterB = new HashSet<string> { "a", "b" };
            Assert.That(LeagueRules.IsTrackUnlocked(Tracks, 3, afterB), Is.True, "the empty slot is skipped");
        }

        [Test]
        public void QualifiedTrack_StaysOpen_WhenTheOrderChanges()
        {
            var reordered = new List<string> { "new", "c" };
            Assert.That(LeagueRules.IsTrackUnlocked(reordered, 1, new HashSet<string> { "c" }), Is.True);
        }

        [Test]
        public void League_IsCleared_WhenEveryTrackIsQualified()
        {
            Assert.That(LeagueRules.IsLeagueCleared(Tracks, new HashSet<string> { "a", "b" }), Is.False);
            Assert.That(LeagueRules.IsLeagueCleared(Tracks, new HashSet<string> { "a", "b", "c" }), Is.True);
            Assert.That(LeagueRules.IsLeagueCleared(new List<string>(), new HashSet<string>()), Is.False, "no tracks = nothing to clear");
        }

        [Test]
        public void NextTrack_SkipsEmptySlots()
        {
            Assert.That(LeagueRules.NextTrack(Tracks, 1), Is.EqualTo(3));
            Assert.That(LeagueRules.NextTrack(Tracks, 3), Is.EqualTo(-1));
        }

        [Test]
        public void NextRace_IsTheNextTrack_ThenTheNextLeaguesFirstTrack()
        {
            Assert.That(LeagueRules.NextRace(Tracks, 0, 1, 3, out int league, out int track), Is.True);
            Assert.That((league, track), Is.EqualTo((0, 3)), "the empty slot is skipped");

            Assert.That(LeagueRules.NextRace(Tracks, 0, 3, 3, out league, out track), Is.True);
            Assert.That((league, track), Is.EqualTo((1, 0)), "last track -> first track of the next league");

            var emptyFirst = new List<string> { null, "a", "b" };
            Assert.That(LeagueRules.NextRace(emptyFirst, 1, 2, 3, out league, out track), Is.True);
            Assert.That((league, track), Is.EqualTo((2, 1)));

            Assert.That(LeagueRules.NextRace(Tracks, 2, 3, 3, out _, out _), Is.False, "last track of the last league");
            Assert.That(LeagueRules.NextRace(Tracks, 0, -1, 3, out _, out _), Is.False, "track not in the catalog");
        }

        [Test]
        public void TrackRecord_RoundTrips_AndKeepsTheBest()
        {
            var a = new TrackRecord { place = 3, raceTime = 171.04f, bestLap = 41.5f };
            TrackRecord parsed = TrackRecord.Parse(a.Serialize());
            Assert.That(parsed.place, Is.EqualTo(3));
            Assert.That(parsed.raceTime, Is.EqualTo(171.04f));
            Assert.That(TrackRecord.Parse("garbage").Exists, Is.False);

            var b = new TrackRecord { place = 1, raceTime = 175f, bestLap = 40.9f };
            TrackRecord best = LeagueRules.Best(a, b);
            Assert.That(best.place, Is.EqualTo(1));
            Assert.That(best.raceTime, Is.EqualTo(171.04f), "each value keeps its own best");
            Assert.That(best.bestLap, Is.EqualTo(40.9f));
            Assert.That(LeagueRules.Best(TrackRecord.None, a).place, Is.EqualTo(3));
        }

        [Test]
        public void TrackModel_FitsTheSize_AndSkipsGaps()
        {
            const int n = 8;
            var layout = new TrackLayout { closed = true, centre = new Vector3[n], right = new Vector3[n], up = new Vector3[n], road = new bool[n] };
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                layout.centre[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 100f;
                layout.right[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7f;
                layout.up[i] = Vector3.up;
                layout.road[i] = i != 3; // a gap around sample 3
            }
            Mesh mesh = TrackHologramMesh.Build(layout, 1.6f, 2.5f, 1.5f);
            try
            {
                Assert.That(Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z), Is.EqualTo(1.6f).Within(0.01f));
                // 8 segments, 2 touch the gap: 6 road quads = 12 triangles
                Assert.That(mesh.GetTriangles(0).Length / 3, Is.EqualTo(12));
                Assert.That(mesh.GetTriangles(1).Length / 3, Is.EqualTo(24), "two walls per road quad");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void TrophyMesh_IsValid()
        {
            Mesh mesh = TrophyMesh.Build(24);
            try
            {
                int[] tris = mesh.triangles;
                Assert.That(tris.Length % 3, Is.EqualTo(0));
                foreach (int i in tris) Assert.That(i, Is.InRange(0, mesh.vertexCount - 1));
                Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(0.001f), "stands on y = 0");
                Assert.That(mesh.bounds.max.y, Is.EqualTo(0.885f).Within(0.01f));
                Assert.That(tris.Length / 3, Is.LessThan(3000), "cheap enough for Quest");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void SpeedClass_ScalesACopy_NeverTheProfileAsset()
        {
            List<LeagueDefinition> leagues = LeagueDefinition.CreateDefaults();
            var profile = ScriptableObject.CreateInstance<HoverbikeProfile>();
            var go = new GameObject("Bike");
            try
            {
                float maxSpeed = profile.maxSpeed;
                HoverbikeController bike = go.AddComponent<HoverbikeController>();
                bike.profile = profile;

                leagues[1].ApplySpeedClass(bike); // Bolt: speed as before
                Assert.That(bike.profile, Is.SameAs(profile));

                leagues[2].ApplySpeedClass(bike); // Nova: faster
                Assert.That(bike.profile, Is.Not.SameAs(profile));
                Assert.That(bike.profile.maxSpeed, Is.EqualTo(maxSpeed * leagues[2].speedClass).Within(0.001f));
                Assert.That(profile.maxSpeed, Is.EqualTo(maxSpeed), "the asset stays untouched");
                Assert.That(leagues[0].speedClass, Is.LessThan(1f), "Spark is slower");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(profile);
                foreach (LeagueDefinition l in leagues) Object.DestroyImmediate(l);
            }
        }

        [Test]
        public void BuiltInLeagues_EasyToHard_MiddleIsNeutral()
        {
            List<LeagueDefinition> leagues = LeagueDefinition.CreateDefaults();
            try
            {
                Assert.That(leagues.Count, Is.EqualTo(3));
                Assert.That(leagues[0].speedScale, Is.LessThan(leagues[1].speedScale));
                Assert.That(leagues[2].speedScale, Is.GreaterThan(leagues[1].speedScale));

                var go = new GameObject("AI");
                try
                {
                    AIDriver ai = go.AddComponent<AIDriver>();
                    float speed = ai.speedFactor, corner = ai.cornerMargin, react = ai.itemReactionTime, gap = ai.avoidWidth;
                    leagues[1].ApplyTo(ai); // Bolt = the AI as it was before leagues
                    Assert.That(ai.speedFactor, Is.EqualTo(speed));
                    Assert.That(ai.cornerMargin, Is.EqualTo(corner));
                    Assert.That(ai.itemReactionTime, Is.EqualTo(react));
                    Assert.That(ai.avoidWidth, Is.EqualTo(gap));
                    Assert.That(ai.blocking, Is.EqualTo(0f));
                    Assert.That(ai.weaponUse, Is.EqualTo(1f));
                }
                finally { Object.DestroyImmediate(go); }
            }
            finally { foreach (LeagueDefinition l in leagues) Object.DestroyImmediate(l); }
        }
    }
}
