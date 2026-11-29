using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Lap counting for one racer (player or AI), fed with the racer's position on the spline (t 0..1).
    /// A lap only counts once the halfway point was passed (no cheating backwards over the finish line).
    /// Plain C# class without Unity dependencies, so it can be tested in EditMode tests.
    /// </summary>
    public class LapTracker
    {
        public int Lap { get; private set; } = 1;
        public float T { get; private set; }
        /// <summary>Distance covered in laps: 0 at the finish line before lap 1, 1.5 = halfway through lap 2.</summary>
        public float Total => (Lap - 1) + T;

        bool halfwayPassed;

        public LapTracker(float startT = 0f) => Reset(startT);

        public void Reset(float startT)
        {
            Lap = 1;
            T = startT;
            halfwayPassed = false;
        }

        /// <summary>Feed the newest t. Returns true when a lap was completed with this sample.</summary>
        public bool Sample(float t, bool closedTrack = true)
        {
            bool completed = false;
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
        public static void GridSlot(int slot, int racerCount, float rowSpacing, float laneOffset, out float metersAhead, out float lateral)
        {
            int rows = (racerCount + 1) / 2;
            int row = slot / 2;
            metersAhead = (rows - 1 - row) * rowSpacing;
            lateral = (slot % 2 == 0 ? -1f : 1f) * laneOffset;
        }
    }
}
