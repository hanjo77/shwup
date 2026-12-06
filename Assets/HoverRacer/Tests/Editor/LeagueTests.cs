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
