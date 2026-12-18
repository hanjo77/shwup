using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the geometry of the honour lap orbit camera.</summary>
    public class HonourLapCameraTests
    {
        [Test]
        public void StartAngle_BehindIsZero_CockpitIsZero_SideIsQuarter()
        {
            Vector3 fwd = Vector3.forward, up = Vector3.up;
            Assert.That(HonourLapOrbitMath.StartAngle(new Vector3(0f, 2f, -5f), fwd, up), Is.EqualTo(0f).Within(0.01f), "chase camera behind");
            Assert.That(HonourLapOrbitMath.StartAngle(new Vector3(0.1f, 1.2f, 0.1f), fwd, up), Is.EqualTo(0f), "cockpit: on the up axis");
            float side = HonourLapOrbitMath.StartAngle(new Vector3(5f, 1f, 0f), fwd, up);
            Assert.That(Mathf.Min(side, 360f - side), Is.EqualTo(90f).Within(0.01f), "beside the bike");
        }

        [Test]
        public void Offset_MatchesStartAngle_AndKeepsDistanceAndHeight()
        {
            Vector3 fwd = new Vector3(1f, 0f, 1f).normalized, up = Vector3.up;
            for (float a = 0f; a < 360f; a += 45f)
            {
                Vector3 o = HonourLapOrbitMath.Offset(a, fwd, up, 5f, 2f);
                Assert.That(Vector3.Dot(o, up), Is.EqualTo(2f).Within(1e-4f));
                Assert.That(Vector3.ProjectOnPlane(o, up).magnitude, Is.EqualTo(5f).Within(1e-4f));
                float back = HonourLapOrbitMath.StartAngle(o, fwd, up);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(back, a)), Is.LessThan(0.01f), $"angle {a} round trip");
            }
        }

        [Test]
        public void Offset_FollowsTheTrackUp_InALoop()
        {
            // Upside down at the top of a loop: the camera must stay on the road's side, i.e. "above" the bike along its up
            Vector3 o = HonourLapOrbitMath.Offset(0f, Vector3.forward, Vector3.down, 5f, 2f);
            Assert.That(o.y, Is.EqualTo(-2f).Within(1e-4f));
            Assert.That(o.z, Is.EqualTo(-5f).Within(1e-4f), "still behind");
        }

        [Test]
        public void EaseLimit_SnapsIn_AndEasesOut()
        {
            Assert.That(HonourLapOrbitMath.EaseLimit(5f, 2f, 2.5f, 0.016f), Is.EqualTo(2f), "a wall pulls the camera in at once");
            Assert.That(HonourLapOrbitMath.EaseLimit(2f, 5f, 2.5f, 0.1f), Is.EqualTo(2.25f).Within(1e-5f), "moves back out slowly");
            Assert.That(HonourLapOrbitMath.EaseLimit(4.9f, 5f, 2.5f, 1f), Is.EqualTo(5f), "never past the free distance");
        }

        [Test]
        public void Smootherstep_IsClampedAndSoft()
        {
            Assert.That(HonourLapOrbitMath.Smootherstep(-1f), Is.EqualTo(0f));
            Assert.That(HonourLapOrbitMath.Smootherstep(0.5f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(HonourLapOrbitMath.Smootherstep(2f), Is.EqualTo(1f));
        }
    }
}
