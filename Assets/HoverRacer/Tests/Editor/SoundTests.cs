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

        [Test]
        public void BeepPulse_BeepsAtStart_ThenOncePerInterval()
        {
            var pulse = new BeepPulse();
            Assert.That(pulse.Tick(0.1f, false, 1f), Is.False, "silent while the condition is off");
            Assert.That(pulse.Tick(0.1f, true, 1f), Is.True, "beeps at once when it starts");
            int beeps = 0;
            for (int i = 0; i < 30; i++) if (pulse.Tick(0.1f, true, 1f)) beeps++; // 3 seconds
            Assert.That(beeps, Is.EqualTo(3));
        }

        [Test]
        public void BeepPulse_StartsOverAfterAPause()
        {
            var pulse = new BeepPulse();
            pulse.Tick(0.1f, true, 1f);
            pulse.Tick(0.1f, false, 1f);
            Assert.That(pulse.Tick(0.1f, true, 1f), Is.True, "a new warning beeps right away");
        }

        [Test]
        public void BeepPulse_NeverBeepsTwicePerFrame()
        {
            var pulse = new BeepPulse();
            pulse.Tick(0f, true, 0.2f);
            Assert.That(pulse.Tick(1f, true, 0.2f), Is.True);
            Assert.That(pulse.Tick(0.01f, true, 0.2f), Is.False, "a long frame does not queue up beeps");
        }
    }
}
