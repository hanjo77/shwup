using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the track/bike catalog behind the track selection.</summary>
    public class ContentCatalogTests
    {
        ContentCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<ContentCatalog>();
            catalog.tracks.Add(Track("a", "SceneA"));
            catalog.tracks.Add(null); // an empty slot in the list must not break anything
            catalog.tracks.Add(Track("", "SceneC", "TrackC"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (TrackDefinition t in catalog.tracks) if (t != null) Object.DestroyImmediate(t);
            Object.DestroyImmediate(catalog);
        }

        static TrackDefinition Track(string id, string scene, string assetName = "Track")
        {
            var t = ScriptableObject.CreateInstance<TrackDefinition>();
            t.id = id;
            t.sceneName = scene;
            t.name = assetName;
            return t;
        }

        [Test]
        public void Wrap_GoesAroundBothWays()
        {
            Assert.That(ContentCatalog.Wrap(3, 3), Is.EqualTo(0));
            Assert.That(ContentCatalog.Wrap(-1, 3), Is.EqualTo(2));
            Assert.That(ContentCatalog.Wrap(-4, 3), Is.EqualTo(2));
            Assert.That(ContentCatalog.Wrap(5, 0), Is.EqualTo(0));
        }

        [Test]
        public void IndexOfTrack_FindsIdOrAssetName_AndFallsBackToFirst()
        {
            Assert.That(catalog.IndexOfTrack("a"), Is.EqualTo(0));
            Assert.That(catalog.IndexOfTrack("TrackC"), Is.EqualTo(2), "empty id falls back to the asset name");
            Assert.That(catalog.IndexOfTrack("deleted"), Is.EqualTo(0));
            Assert.That(catalog.IndexOfTrack(""), Is.EqualTo(0));
        }

        [Test]
        public void OpponentBike_RepeatsThroughList_AndKeepsSceneBikeWhenEmpty()
        {
            Assert.That(catalog.OpponentBike(0), Is.Null, "empty list = keep the scene's bike");

            var a = ScriptableObject.CreateInstance<BikeDefinition>();
            var b = ScriptableObject.CreateInstance<BikeDefinition>();
            try
            {
                catalog.opponentBikes.Add(a);
                catalog.opponentBikes.Add(null); // empty slot = this opponent keeps its scene bike
                catalog.opponentBikes.Add(b);
                Assert.That(catalog.OpponentBike(0), Is.SameAs(a));
                Assert.That(catalog.OpponentBike(1), Is.Null);
                Assert.That(catalog.OpponentBike(2), Is.SameAs(b));
                Assert.That(catalog.OpponentBike(3), Is.SameAs(a), "more opponents than entries: the list repeats");
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void FindTrackByScene_ReturnsMatchingDefinition()
        {
            Assert.That(catalog.FindTrackByScene("SceneC"), Is.SameAs(catalog.tracks[2]));
            Assert.That(catalog.FindTrackByScene("Unknown"), Is.Null);
        }

        [Test]
        public void TrackLaps_ZeroMeansOptionsSetting()
        {
            TrackDefinition t = catalog.tracks[0];
            t.laps = 0;
            Assert.That(t.Laps, Is.EqualTo(RaceSettings.Laps));
            t.laps = 7;
            Assert.That(t.Laps, Is.EqualTo(7));
        }

        [Test]
        public void DisplayName_UsesKeyWhenKnown_ElseFallback()
        {
            TrackDefinition t = catalog.tracks[0];
            t.displayName = "My Track";
            t.nameKey = "track.starter.name";
            Assert.That(t.DisplayName, Is.EqualTo(StringTable.Lookup("track.starter.name", Localization.Current)));
            t.nameKey = "no.such.key";
            Assert.That(t.DisplayName, Is.EqualTo("My Track"));
        }
    }
}
