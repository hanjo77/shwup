using System.Collections.Generic;
using NUnit.Framework;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the start countdown timing and its voice file names.</summary>
    public class CountdownTests
    {
        [Test]
        public void Steps_FollowTheTimeline()
        {
            var c = new RaceCountdown(1.5f, 1f, 1f);
            Assert.That(c.StepAt(0f), Is.EqualTo(CountdownStep.None), "calm lead-in");
            Assert.That(c.StepAt(1.5f), Is.EqualTo(CountdownStep.Ready));
            Assert.That(c.StepAt(2.6f), Is.EqualTo(CountdownStep.Set));
            Assert.That(c.StepAt(3.5f), Is.EqualTo(CountdownStep.Go));
            Assert.That(c.StepAt(4.6f), Is.EqualTo(CountdownStep.None), "Go has faded");
            Assert.That(c.ReleaseTime, Is.EqualTo(3.5f).Within(1e-5f));
        }

        [Test]
        public void Tick_ReportsEveryCallOnce_AndReleasesAtGo()
        {
            var c = new RaceCountdown(1.5f, 1f, 1f);
            var calls = new List<CountdownStep>();
            float releasedAt = -1f;
            for (int i = 0; i < 600; i++) // 6 s at 100 fps
            {
                CountdownStep began = c.Tick(0.01f);
                if (began != CountdownStep.None) calls.Add(began);
                if (releasedAt < 0f && !c.Holding) releasedAt = c.Elapsed;
            }
            Assert.That(calls, Is.EqualTo(new[] { CountdownStep.Ready, CountdownStep.Set, CountdownStep.Go }));
            Assert.That(releasedAt, Is.EqualTo(3.5f).Within(0.011f));
            Assert.That(c.Running, Is.False);
        }

        [Test]
        public void Tick_NeverSkipsGo_AfterALongFrame()
        {
            var c = new RaceCountdown(0.5f, 1f, 1f);
            Assert.That(c.Tick(10f), Is.EqualTo(CountdownStep.Go), "the bikes must always be released with a Go");
            Assert.That(c.Holding, Is.False);
        }

        [Test]
        public void ShownAge_StartsAtZeroForEachCall()
        {
            var c = new RaceCountdown(1f, 1f, 1f);
            c.Tick(2.25f);
            Assert.That(c.Shown, Is.EqualTo(CountdownStep.Set));
            Assert.That(c.ShownAge, Is.EqualTo(0.25f).Within(1e-4f));
        }

        [Test]
        public void VoicePaths_UseLanguageCodeAndStepName()
        {
            Assert.That(CountdownVoice.ResourcePath(Language.German, CountdownStep.Go), Is.EqualTo("Countdown/de/go"));
            Assert.That(CountdownVoice.ResourcePath(Language.Korean, CountdownStep.Ready), Is.EqualTo("Countdown/ko/ready"));
            Assert.That(CountdownVoice.ResourcePath(Language.English, CountdownStep.None), Is.Null);

            var codes = new HashSet<string>();
            foreach (Language language in Localization.All)
                Assert.That(codes.Add(Localization.Code(language)), Is.True, $"code of {language} is unique");
        }
    }
}
