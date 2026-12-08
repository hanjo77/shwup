using NUnit.Framework;

namespace HoverRacer.Tests
{
    public class LeanSteeringTests
    {
        [Test]
        public void LeanRaw_FullOffsetIsFullLean()
        {
            Assert.AreEqual(1f, BikeInput.LeanRaw01(0.31f, 0f, 0.31f, 63f), 1e-4f);
        }

        [Test]
        public void LeanRaw_LeanAndHeadTiltAddUp()
        {
            Assert.AreEqual(1f, BikeInput.LeanRaw01(0.155f, -31.5f, 0.31f, 63f), 1e-3f);
        }

        [Test]
        public void LeanRaw_HeadTiltRightSteersRight()
        {
            // Head roll is positive when tilted left, so tilting right (negative roll) must steer right
            Assert.Greater(BikeInput.LeanRaw01(0f, -11f, 0.31f, 63f), 0f);
        }

        [Test]
        public void LeanRaw_ZeroSwitchesAPartOff()
        {
            Assert.AreEqual(0f, BikeInput.LeanRaw01(0f, -30f, 0.31f, 0f), 1e-4f);
            Assert.AreEqual(0f, BikeInput.LeanRaw01(0.2f, 0f, 0f, 63f), 1e-4f);
        }

        [Test]
        public void LeanRaw_IsClamped()
        {
            Assert.AreEqual(-1f, BikeInput.LeanRaw01(-1f, 0f, 0.31f, 63f), 1e-4f);
        }

        [Test]
        public void SceneValues_MatchTheOldMix()
        {
            // Old: Lerp(offset / 0.2, roll / 22, 0.35) -> 0.2 / 0.65 = 31 cm and 22 / 0.35 = 63 degrees
            Assert.AreEqual(31, BikeInput.SceneLeanCm(0.2f, 0.35f));
            Assert.AreEqual(63, BikeInput.SceneHeadRoll(22f, 0.35f));
        }

        [Test]
        public void Step_BelowMinimumSwitchesOff()
        {
            Assert.AreEqual(0, LeanSettings.Step(10, -1, 10, 90, 5));
            Assert.AreEqual(10, LeanSettings.Step(0, 1, 10, 90, 5));
            Assert.AreEqual(0, LeanSettings.Step(0, -1, 10, 90, 5));
            Assert.AreEqual(90, LeanSettings.Step(90, 1, 10, 90, 5));
        }

        [Test]
        public void Shape_InsideDeadzoneIsZero()
        {
            Assert.AreEqual(0f, BikeInput.Shape(0.05f, 0.08f, 1.3f));
        }

        [Test]
        public void Shape_FullLeanIsFullSteer()
        {
            Assert.AreEqual(-1f, BikeInput.Shape(-1f, 0.08f, 1.3f), 1e-4f);
        }
    }
}
