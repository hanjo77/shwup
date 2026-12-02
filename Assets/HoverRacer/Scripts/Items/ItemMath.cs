using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>Testable maths for the extras.</summary>
    public static class ItemMath
    {
        /// <summary>0 for the leader, 1 for the last bike (0 when racing alone). Kept for later position-based extras.</summary>
        public static float PositionBlend(int position, int racers) =>
            racers > 1 ? Mathf.Clamp01((position - 1) / (float)(racers - 1)) : 0f;

        /// <summary>
        /// Index of the closest racer AHEAD of the shooter, at most <paramref name="maxMeters"/> in front, or -1.
        /// Progress values are in laps (see <see cref="LapTracker.Total"/>), so a bike one lap down
        /// counts as far behind, not as just ahead.
        /// </summary>
        public static int ClosestAhead(float ownTotal, IReadOnlyList<float> otherTotals, float lapLength, float maxMeters)
        {
            int best = -1;
            float bestGap = float.MaxValue;
            for (int i = 0; i < otherTotals.Count; i++)
            {
                float gap = (otherTotals[i] - ownTotal) * lapLength;
                if (gap <= 0f || gap > maxMeters || gap >= bestGap) continue;
                bestGap = gap;
                best = i;
            }
            return best;
        }

        /// <summary>
        /// Weighted random choice: an entry with weight 3 comes up three times as often as one with weight 1.
        /// <paramref name="random01"/> is 0..1 (Random.value in the game, fixed numbers in tests).
        /// Returns -1 when all weights are 0.
        /// </summary>
        public static int Pick(IReadOnlyList<float> weights, float random01)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++) total += Mathf.Max(0f, weights[i]);
            if (total <= 0f) return -1;

            float r = Mathf.Clamp01(random01) * total;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                float w = Mathf.Max(0f, weights[i]);
                if (w <= 0f) continue;
                last = i;
                if (r < w) return i;
                r -= w;
            }
            return last; // random01 == 1 lands here
        }
    }
}
