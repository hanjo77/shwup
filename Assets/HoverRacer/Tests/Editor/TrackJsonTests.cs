using System;
using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the track JSON format and the track fingerprint (hash).</summary>
    public class TrackJsonTests
    {
        static TrackData Square()
        {
            var d = new TrackData { id = "test", name = "Test", closed = true, startT = 0.1f, laps = 3 };
            Vector3[] corners = { new Vector3(0, 0, 0), new Vector3(100, 0, 0), new Vector3(100, 5, 100), new Vector3(0, 0, 100) };
            foreach (Vector3 c in corners)
                d.knots.Add(new TrackKnotData { position = c, tangentIn = new Vector3(0, 0, -20), tangentOut = new Vector3(0, 0, 20), tangentMode = 4, width = 14f });
            d.pads.Add(new PadRowData { t = 0.25f, count = 3, items = { "Turbo", "Shield", "Missile" } });
            return d;
        }

        [Test]
        public void Json_RoundTrip_KeepsData_AndHash()
        {
            TrackData d = Square();
            TrackData back = TrackJson.FromJson(TrackJson.ToJson(d));
            Assert.That(back.name, Is.EqualTo("Test"));
            Assert.That(back.knots.Count, Is.EqualTo(4));
            Assert.That(back.knots[2].position, Is.EqualTo(new Vector3(100, 5, 100)));
            Assert.That(back.pads[0].items, Is.EqualTo(new[] { "Turbo", "Shield", "Missile" }));
            Assert.That(TrackJson.ComputeHash(back), Is.EqualTo(TrackJson.ComputeHash(d)));
        }

        [Test]
        public void Hash_IgnoresNameAndLaps()
        {
            TrackData a = Square(), b = Square();
            b.name = "Renamed";
            b.id = "other";
            b.laps = 7;
            Assert.That(TrackJson.ComputeHash(b), Is.EqualTo(TrackJson.ComputeHash(a)));
        }

        [Test]
        public void Hash_ChangesWhenTheRoadChanges()
        {
            TrackData a = Square(), moved = Square(), wider = Square();
            moved.knots[1].position += new Vector3(0f, 0f, 0.5f);
            wider.knots[0].width = 16f;
            string h = TrackJson.ComputeHash(a);
            Assert.That(TrackJson.ComputeHash(moved), Is.Not.EqualTo(h));
            Assert.That(TrackJson.ComputeHash(wider), Is.Not.EqualTo(h));
            Assert.That(h.Length, Is.EqualTo(64));
        }

        [Test]
        public void Hash_IgnoresTinyFloatNoise_AndQuaternionSign()
        {
            TrackData a = Square(), b = Square();
            b.knots[0].position += new Vector3(0.0001f, 0f, 0f);
            Quaternion q = Quaternion.Euler(0f, 30f, 0f);
            a.knots[1].rotation = q;
            b.knots[1].rotation = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            Assert.That(TrackJson.ComputeHash(b), Is.EqualTo(TrackJson.ComputeHash(a)));
        }

        [Test]
        public void FromJson_RejectsOtherFiles()
        {
            Assert.Throws<FormatException>(() => TrackJson.FromJson("{\"format\":\"something\"}"));
            Assert.Throws<FormatException>(() => TrackJson.FromJson("{\"format\":\"hoverracer.track\",\"version\":999}"));
        }

        [Test]
        public void ApplyThenCapture_GivesTheSameTrack()
        {
            var go = new GameObject("Track JSON Test");
            try
            {
                var track = go.AddComponent<TrackGenerator>();
                var pads = go.AddComponent<PickupPadTrack>();
                TrackData d = Square();
                TrackJson.Apply(d, track, pads, null);

                Assert.That(track.Spline.Count, Is.EqualTo(4));
                Assert.That(track.Spline.Closed, Is.True);
                Assert.That(track.sections.Count, Is.EqualTo(4));
                Assert.That(pads.rows[0].items[2], Is.EqualTo(ItemType.Missile));

                TrackData back = TrackJson.Capture(track, pads, d.startT, d.id, d.name, d.laps);
                Assert.That(TrackJson.ComputeHash(back), Is.EqualTo(TrackJson.ComputeHash(d)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
