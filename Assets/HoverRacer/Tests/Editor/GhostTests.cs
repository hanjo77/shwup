using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the best-lap ghost data (recording, playback, file format).</summary>
    public class GhostTests
    {
        static GhostData TwoSamples()
        {
            var g = new GhostData { trackHash = "abc", bikeId = "prototype", lapTime = 1f };
            g.Add(0f, Vector3.zero, Quaternion.identity);
            g.Add(1f, new Vector3(10f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            return g;
        }

        [Test]
        public void Evaluate_BlendsBetweenSamples()
        {
            TwoSamples().Evaluate(0.5f, out Vector3 p, out Quaternion r);
            Assert.That(p.x, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(Quaternion.Angle(r, Quaternion.Euler(0f, 45f, 0f)), Is.LessThan(0.1f));
        }

        [Test]
        public void Evaluate_ClampsBeforeStartAndAfterEnd()
        {
            GhostData g = TwoSamples();
            g.Evaluate(-3f, out Vector3 before, out _);
            g.Evaluate(99f, out Vector3 after, out _);
            Assert.That(before, Is.EqualTo(Vector3.zero));
            Assert.That(after.x, Is.EqualTo(10f).Within(1e-4f));
        }

        [Test]
        public void Evaluate_EmptyGhost_ReturnsFalse()
        {
            Assert.That(new GhostData().Evaluate(0f, out _, out _), Is.False);
        }

        [Test]
        public void Bytes_RoundTrip_KeepsEverything()
        {
            var g = new GhostData { trackHash = "hash", bikeId = "airbolt", lapTime = 42.5f };
            for (int i = 0; i < 50; i++)
                g.Add(i * 0.1f, new Vector3(i, i * 0.5f, -i), Quaternion.Euler(i * 3f, i * 7f, i));

            GhostData back = GhostData.FromBytes(g.ToBytes());
            Assert.That(back.trackHash, Is.EqualTo("hash"));
            Assert.That(back.bikeId, Is.EqualTo("airbolt"));
            Assert.That(back.lapTime, Is.EqualTo(42.5f));
            Assert.That(back.samples.Count, Is.EqualTo(50));
            for (int i = 0; i < 50; i++)
            {
                Assert.That(back.samples[i].time, Is.EqualTo(g.samples[i].time));
                Assert.That(back.samples[i].position, Is.EqualTo(g.samples[i].position));
                // Rotations are stored as 16-bit numbers: a tiny rounding error is fine
                Assert.That(Quaternion.Angle(back.samples[i].rotation, g.samples[i].rotation), Is.LessThan(0.05f));
            }
        }

        [Test]
        public void Bytes_TwoMinuteLap_IsSmall()
        {
            var g = new GhostData();
            for (int i = 0; i < 1200; i++) g.Add(i * 0.1f, Vector3.one * i, Quaternion.identity);
            Assert.That(g.ToBytes().Length, Is.LessThan(30 * 1024));
        }

        [Test]
        public void FromBytes_RejectsOtherFiles()
        {
            Assert.Throws<FormatException>(() => GhostData.FromBytes(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
            Assert.Throws<FormatException>(() => GhostData.FromBytes(new byte[] { (byte)'H', (byte)'R' }));
        }

        [Test]
        public void FromBytes_CutOffFile_Throws()
        {
            byte[] full = TwoSamples().ToBytes();
            Assert.Throws<FormatException>(() => GhostData.FromBytes(full.Take(full.Length - 5).ToArray()));
        }

        [Test]
        public void SafeFileName_ReplacesOddCharacters()
        {
            Assert.That(GhostStore.SafeFileName("my track/../x"), Is.EqualTo("my_track____x"));
            Assert.That(GhostStore.SafeFileName(""), Is.EqualTo("track"));
        }
    }
}
