using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    public class TrackHologramTests
    {
        [Test]
        public void DragDegrees_RightMoveTurnsNearSideRight()
        {
            // Unity yaw is clockwise seen from above: the near side (-Z) moves right for negative yaw
            float degrees = TrackHologram.DragDegrees(0.1f, 0.8f, 1f);
            Assert.Less(degrees, 0f);
            Vector3 nearSide = Quaternion.Euler(0f, degrees, 0f) * Vector3.back;
            Assert.Greater(nearSide.x, 0f);
        }

        [Test]
        public void DragDegrees_GrabbedRimFollowsTheMove()
        {
            // Moving by a quarter of the circumference turns by 90 degrees
            float radius = 0.8f;
            float quarter = Mathf.PI * radius * 0.5f;
            Assert.AreEqual(-90f, TrackHologram.DragDegrees(quarter, radius, 1f), 1e-3f);
            Assert.AreEqual(-180f, TrackHologram.DragDegrees(quarter, radius, 2f), 1e-3f);
        }

        [Test]
        public void DragDegrees_ZeroRadiusDoesNothing()
        {
            Assert.AreEqual(0f, TrackHologram.DragDegrees(1f, 0f, 1f));
        }

        [Test]
        public void RaySphere_HitsFrontSurface()
        {
            var ray = new Ray(Vector3.zero, Vector3.forward);
            Assert.IsTrue(TrackHologram.RaySphere(ray, new Vector3(0f, 0f, 5f), 1f, out float d));
            Assert.AreEqual(4f, d, 1e-4f);
        }

        [Test]
        public void RaySphere_MissesBesideAndBehind()
        {
            var ray = new Ray(Vector3.zero, Vector3.forward);
            Assert.IsFalse(TrackHologram.RaySphere(ray, new Vector3(2f, 0f, 5f), 1f, out _));
            Assert.IsFalse(TrackHologram.RaySphere(ray, new Vector3(0f, 0f, -5f), 1f, out _));
        }

        [Test]
        public void RaySphere_FromInsideHitsFarSide()
        {
            var ray = new Ray(Vector3.zero, Vector3.forward);
            Assert.IsTrue(TrackHologram.RaySphere(ray, Vector3.zero, 1f, out float d));
            Assert.AreEqual(1f, d, 1e-4f);
        }
    }
}
