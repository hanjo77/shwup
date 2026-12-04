using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for lap counting, race positions and the AI driving maths.</summary>
    public class RaceAITests
    {
        [Test]
        public void LapTracker_StartBehindLine_FirstCrossingStartsLap1()
        {
            var laps = new LapTracker(0.98f);
            Assert.That(laps.WaitingForStart, Is.True);
            Assert.That(laps.Total, Is.EqualTo(-0.02f).Within(1e-4f), "slightly before the line");

            Assert.That(laps.Sample(0.01f), Is.False, "crossing the line from the grid completes no lap");
            Assert.That(laps.JustStarted, Is.True);
            Assert.That(laps.Lap, Is.EqualTo(1));
            Assert.That(laps.Total, Is.EqualTo(0.01f).Within(1e-4f));

            laps.Sample(0.5f);
            Assert.That(laps.JustStarted, Is.False);
            laps.Sample(0.95f);
            Assert.That(laps.Sample(0.02f), Is.True, "a whole lap later");
            Assert.That(laps.Lap, Is.EqualTo(2));
        }

        [Test]
        public void GridT_MovesTheGridBehindTheLine()
        {
            // 4 bikes, rows 12 m apart: front row 12 m ahead of the back row
            float front = RaceStandings.GridT(0f, 12f, 12f, 8f, 1000f, true);
            float back = RaceStandings.GridT(0f, 0f, 12f, 8f, 1000f, true);
            Assert.That(front, Is.EqualTo(0.992f).Within(1e-4f), "front row 8 m before the line");
            Assert.That(back, Is.EqualTo(0.980f).Within(1e-4f));
            Assert.That(RaceStandings.GridT(0f, 12f, 12f, 0f, 1000f, true), Is.EqualTo(0.012f).Within(1e-4f), "0 = old grid");
        }

        [Test]
        public void LapTracker_CountsLapOnlyAfterHalfway()
        {
            var laps = new LapTracker(0f);
            laps.Sample(0.9f); // e.g. reversed over the line - no halfway yet
            Assert.That(laps.Sample(0.05f), Is.False);
            Assert.That(laps.Lap, Is.EqualTo(1));

            laps.Sample(0.5f);
            laps.Sample(0.9f);
            Assert.That(laps.Sample(0.02f), Is.True);
            Assert.That(laps.Lap, Is.EqualTo(2));
            Assert.That(laps.Total, Is.EqualTo(1.02f).Within(1e-4f));
        }

        [Test]
        public void Standings_CountRacersAhead()
        {
            Assert.That(RaceStandings.PositionOf(1.5f, new[] { 0.2f, 1.7f, 1.4f }), Is.EqualTo(2));
            Assert.That(RaceStandings.PositionOf(2f, new float[0]), Is.EqualTo(1));
        }

        [Test]
        public void Grid_PutsLastSlotAtTheBack()
        {
            RaceStandings.GridSlot(3, 4, 12f, 3.5f, out float ahead, out float lateral);
            Assert.That(ahead, Is.EqualTo(0f));
            Assert.That(lateral, Is.EqualTo(3.5f));
            RaceStandings.GridSlot(0, 4, 12f, 3.5f, out ahead, out lateral);
            Assert.That(ahead, Is.EqualTo(12f));
            Assert.That(lateral, Is.EqualTo(-3.5f));
        }

        [Test]
        public void CornerSpeed_MatchesTheBikeTurnRate()
        {
            const float steerRate = 85f, h = 0.55f, max = 75f;
            float k = 0.8f; // degrees per metre
            float v = AIDriverMath.CornerSpeed(k, steerRate, h, max);
            // At that speed the needed turn rate equals what the bike can do
            float available = AIDriverMath.AvailableSteerRate(v, steerRate, h, max);
            Assert.That(v * k, Is.EqualTo(available).Within(1e-3f));
            Assert.That(AIDriverMath.CornerSpeed(0f, steerRate, h, max), Is.EqualTo(float.MaxValue));
        }

        [Test]
        public void Braking_AllowsMoreSpeedFurtherAway()
        {
            Assert.That(AIDriverMath.SpeedToBrakeTo(30f, 0f, 25f), Is.EqualTo(30f).Within(1e-4f));
            Assert.That(AIDriverMath.SpeedToBrakeTo(30f, 50f, 25f), Is.EqualTo(Mathf.Sqrt(900f + 2500f)).Within(1e-3f));
        }

        [Test]
        public void Throttle_HoldsSpeedAtSquareOfRatio()
        {
            Assert.That(AIDriverMath.ThrottleFor(60f, 60f, 75f), Is.EqualTo(0.64f).Within(1e-4f));
            Assert.That(AIDriverMath.ThrottleFor(60f, 0f, 75f), Is.EqualTo(1f));
        }

        [Test]
        public void PursuitSteer_TurnsTowardsTheTarget()
        {
            Assert.That(AIDriverMath.PursuitSteer(10f, 30f, 50f, 60f), Is.GreaterThan(0f));
            Assert.That(AIDriverMath.PursuitSteer(-10f, 30f, 50f, 60f), Is.LessThan(0f));
            Assert.That(AIDriverMath.PursuitSteer(0f, 30f, 50f, 60f), Is.EqualTo(0f));
        }

        [Test]
        public void Result_BetterHalfGetsBravo()
        {
            Assert.That(RaceResult.IsBravo(1, 4), Is.True);
            Assert.That(RaceResult.IsBravo(2, 4), Is.True);
            Assert.That(RaceResult.IsBravo(3, 4), Is.False);
            Assert.That(RaceResult.IsBravo(1, 1), Is.True);
            Assert.That(RaceResult.IsBravo(3, 4, bravoMaxPosition: 3), Is.True);
        }

        [Test]
        public void Result_CommentMatchesPosition()
        {
            Assert.That(RaceResult.CommentKey(1, 4, true), Is.EqualTo("result.comment.win"));
            Assert.That(RaceResult.CommentKey(2, 4, true), Is.EqualTo("result.comment.good"));
            Assert.That(RaceResult.CommentKey(3, 4, false), Is.EqualTo("result.comment.bad"));
            Assert.That(RaceResult.CommentKey(4, 4, false), Is.EqualTo("result.comment.last"));
        }
    }
}
