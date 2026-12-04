using NUnit.Framework;

namespace HoverRacer.Tests
{
    public class FlatScreenTests
    {
        [Test]
        public void PortraitBlend_LandscapePhoneIsZero()
        {
            Assert.AreEqual(0f, FlatScreen.PortraitBlend(19.5f / 9f), 1e-4f);
        }

        [Test]
        public void PortraitBlend_PortraitPhoneIsOne()
        {
            Assert.AreEqual(1f, FlatScreen.PortraitBlend(9f / 19.5f), 1e-4f);
        }

        [Test]
        public void PortraitBlend_PortraitTabletIsInBetween()
        {
            float b = FlatScreen.PortraitBlend(3f / 4f);
            Assert.Greater(b, 0f);
            Assert.Less(b, 1f);
        }

        [Test]
        public void Fov_RoundTrip()
        {
            float h = FlatScreen.HorizontalFov(62f, 9f / 19.5f);
            Assert.AreEqual(62f, FlatScreen.VerticalFov(h, 9f / 19.5f), 1e-3f);
        }

        [Test]
        public void Fov_SquareScreenIsSameBothWays()
        {
            Assert.AreEqual(70f, FlatScreen.HorizontalFov(70f, 1f), 1e-3f);
        }

        [Test]
        public void VerticalFov_KeepingLandscapeWidthInPortraitIsWider()
        {
            float wanted = FlatScreen.HorizontalFov(60f, 16f / 9f);
            Assert.Greater(FlatScreen.VerticalFov(wanted, 9f / 16f), 60f);
        }
    }
}
