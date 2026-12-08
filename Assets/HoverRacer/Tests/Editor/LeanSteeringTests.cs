using NUnit.Framework;

namespace HoverRacer.Tests
{
    public class LeanSteeringTests
    {
        [Test]
        public void LeanRaw_FullOffsetIsFullLean()
        {
            Assert.AreEqual(1f, BikeInput.LeanRaw01(0.2f, 0f, 0.2f, 22f, 0f), 1e-4f);
        }

        [Test]
        public void LeanRaw_HigherSensitivityNeedsLessLean()
        {
            // 200 % sensitivity = half the distance for full lean
            Assert.AreEqual(1f, BikeInput.LeanRaw01(0.1f, 0f, 0.2f / 2f, 22f / 2f, 0f), 1e-4f);
        }

        [Test]
        public void LeanRaw_HeadTiltRightSteersRight()
        {
            // Head roll is positive when tilted left, so tilting right (negative roll) must steer right
            Assert.Greater(BikeInput.LeanRaw01(0f, -11f, 0.2f, 22f, 1f), 0f);
        }

        [Test]
        public void LeanRaw_IsClamped()
        {
            Assert.AreEqual(-1f, BikeInput.LeanRaw01(-1f, 0f, 0.2f, 22f, 0f), 1e-4f);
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
