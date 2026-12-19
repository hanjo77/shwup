using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the math of the slope look (camera looks up into loops and climbs).</summary>
    public class SlopeLookTests
    {
        static readonly SlopeLookView View = new SlopeLookView(0.5f, 20f, 0.25f, 5f, 0.5f, 0.1f, 8f);

        [Test]
        public void Bend_UpIsPositive_DownIsNegative_SideIsZero()
        {
            Vector3 fwd = Vector3.forward, right = Vector3.right;
            Vector3 up30 = Quaternion.AngleAxis(-30f, right) * fwd;   // Unity: negative angle around +x lifts the nose
            Vector3 down20 = Quaternion.AngleAxis(20f, right) * fwd;
            Vector3 left45 = Quaternion.AngleAxis(-45f, Vector3.up) * fwd;
            Assert.That(SlopeLookMath.Bend(fwd, right, up30), Is.EqualTo(30f).Within(0.01f));
            Assert.That(SlopeLookMath.Bend(fwd, right, down20), Is.EqualTo(-20f).Within(0.01f));
            Assert.That(SlopeLookMath.Bend(fwd, right, left45), Is.EqualTo(0f).Within(0.01f), "a turn to the side is no slope");
        }

        [Test]
        public void Bend_InSteps_AddsUpPastHalfALoop()
        {
            // Tight loop: the road turns 240 degrees upwards in 8 steps of 30 - must stay positive, not wrap to -120
            Vector3 right = Vector3.right, previous = Vector3.forward;
            float total = 0f;
            for (int i = 1; i <= 8; i++)
            {
                Vector3 road = Quaternion.AngleAxis(-30f * i, right) * Vector3.forward;
                total += SlopeLookMath.Bend(previous, right, road);
                previous = road;
            }
            Assert.That(total, Is.EqualTo(240f).Within(0.1f));
        }

        [Test]
        public void AheadT_WrapsOnClosedTracks_ClampsOnOpenOnes_AndGoesBackWhenReversed()
        {
            Assert.That(SlopeLookMath.AheadT(0.95f, 100f, 1000f, true, false), Is.EqualTo(0.05f).Within(1e-5f));
            Assert.That(SlopeLookMath.AheadT(0.95f, 100f, 1000f, false, false), Is.EqualTo(1f));
            Assert.That(SlopeLookMath.AheadT(0.05f, 100f, 1000f, true, true), Is.EqualTo(0.95f).Within(1e-5f));
        }

        [Test]
        public void LookPitch_UsesShareAndLimitPerDirection()
        {
            Assert.That(SlopeLookMath.LookPitch(20f, View), Is.EqualTo(10f).Within(1e-5f));
            Assert.That(SlopeLookMath.LookPitch(100f, View), Is.EqualTo(20f), "limited to maxUp");
            Assert.That(SlopeLookMath.LookPitch(-12f, View), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(SlopeLookMath.LookPitch(-100f, View), Is.EqualTo(-5f), "limited to maxDown");
        }

        [Test]
        public void ExtraFov_PerDirection_AndLimited()
        {
            Assert.That(SlopeLookMath.ExtraFov(10f, View), Is.EqualTo(5f).Within(1e-5f));
            Assert.That(SlopeLookMath.ExtraFov(-10f, View), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(SlopeLookMath.ExtraFov(40f, View), Is.EqualTo(8f), "limited to maxExtraFov");
        }
    }
}
