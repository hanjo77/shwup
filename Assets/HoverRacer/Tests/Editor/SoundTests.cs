using NUnit.Framework;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the volume steps in the options.</summary>
    public class SoundTests
    {
        [Test]
        public void Step_MovesInTenPercent_AndStaysInRange()
        {
            Assert.That(SoundSettings.Step(0.6f, 1), Is.EqualTo(0.7f).Within(1e-5f));
            Assert.That(SoundSettings.Step(0.6f, -1), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(SoundSettings.Step(1f, 1), Is.EqualTo(1f));
            Assert.That(SoundSettings.Step(0f, -1), Is.EqualTo(0f));
            Assert.That(SoundSettings.Step(0.29999f, 1), Is.EqualTo(0.4f).Within(1e-5f), "rounds odd values back onto the grid");
        }
    }
}
