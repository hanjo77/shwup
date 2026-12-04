using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Lap counting for one racer (player or AI), fed with the racer's position on the spline (t 0..1).
    /// A lap only counts once the halfway point was passed (no cheating backwards over the finish line).
    /// A racer that starts behind the line (t in the second half) first has to cross it: that crossing starts
    /// lap 1 instead of completing a lap (<see cref="WaitingForStart"/>, <see cref="JustStarted"/>).
    /// Plain C# class without Unity dependencies, so it can be tested in EditMode tests.
    /// </summary>
    public class LapTracker
    {
        public int Lap { get; private set; } = 1;
        public float T { get; private set; }
        /// <summary>Distance covered in laps: 0 at the finish line before lap 1, 1.5 = halfway through lap 2.</summary>
        /// <remarks>Before the start line is crossed it is slightly negative (e.g. -0.02 = 2 % of a lap before the line).</remarks>
        public float Total => WaitingForStart ? T - 1f : (Lap - 1) + T;
        /// <summary>Started behind the line and hasn't crossed it yet.</summary>
        public bool WaitingForStart { get; private set; }
        /// <summary>True for the one sample in which the racer crossed the line for the first time (lap 1 begins).</summary>
        public bool JustStarted { get; private set; }

        bool halfwayPassed;

        public LapTracker(float startT = 0f) => Reset(startT);

        public void Reset(float startT)
        {
            Lap = 1;
            T = startT;
            halfwayPassed = false;
            WaitingForStart = startT > 0.5f;
            JustStarted = false;
        }

        /// <summary>Feed the newest t. Returns true when a lap was completed with this sample.</summary>
        public bool Sample(float t, bool closedTrack = true)
        {
            bool completed = false;
            JustStarted = false;
            if (closedTrack && WaitingForStart)
            {
                if (T > 0.85f && t < 0.15f)
                {
                    WaitingForStart = false;
                    JustStarted = true;
                }
                T = t;
                return false;
            }
            if (closedTrack)
            {
                if (t > 0.4f && t < 0.6f) halfwayPassed = true;
                if (halfwayPassed && T > 0.85f && t < 0.15f)
                {
                    Lap++;
                    halfwayPassed = false;
                    completed = true;
                }
            }
            T = t;
            return completed;
        }
    }

    /// <summary>Race positions from the lap progress (<see cref="LapTracker.Total"/>) of all racers.</summary>
    public static class RaceStandings
    {
        /// <summary>1-based position of a racer: 1 + number of other racers that are further ahead.</summary>
        public static int PositionOf(float total, IReadOnlyList<float> otherTotals)
        {
            int position = 1;
            for (int i = 0; i < otherTotals.Count; i++)
                if (otherTotals[i] > total) position++;
            return position;
        }

        /// <summary>
        /// Start grid: two bikes per row. Slot 0/1 = front row, the highest slot is at the back.
        /// Returns how far (m) ahead of the start line the slot is and its sideways offset (m, + = right).
        /// </summary>
        /// <summary>
        /// Spline position (0..1) of a grid slot <paramref name="metersAhead"/> in front of the last row.
        /// With <paramref name="distanceBeforeLine"/> &gt; 0 the whole grid is moved back so the front row
        /// (<paramref name="frontMetersAhead"/>) stands that far before <paramref name="startT"/> (the lap line).
        /// </summary>
        public static float GridT(float startT, float metersAhead, float frontMetersAhead, float distanceBeforeLine, float trackLength, bool closed)
        {
            float meters = distanceBeforeLine > 0f ? metersAhead - frontMetersAhead - distanceBeforeLine : metersAhead;
            float t = startT + meters / (trackLength > 1f ? trackLength : 1f);
            if (closed) return t - (float)System.Math.Floor(t);
            return t < 0f ? 0f : t > 1f ? 1f : t;
        }

        public static void GridSlot(int slot, int racerCount, float rowSpacing, float laneOffset, out float metersAhead, out float lateral)
        {
            int rows = (racerCount + 1) / 2;
            int row = slot / 2;
            metersAhead = (rows - 1 - row) * rowSpacing;
            lateral = (slot % 2 == 0 ? -1f : 1f) * laneOffset;
        }
    }
}
