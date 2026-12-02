using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>Testable maths for the extras: which extra a pad hands out depending on the race position.</summary>
    public static class ItemMath
    {
        /// <summary>0 for the leader, 1 for the last bike (0 when racing alone).</summary>
        public static float PositionBlend(int position, int racers) =>
            racers > 1 ? Mathf.Clamp01((position - 1) / (float)(racers - 1)) : 0f;

        /// <summary>
        /// Weighted random choice. Each extra's weight is blended between its "first" and "last" weight by the
        /// position, so bikes at the back get strong extras more often. <paramref name="random01"/> is 0..1
        /// (Random.value in the game, fixed numbers in tests). Returns -1 when all weights are 0.
        /// </summary>
        public static int Pick(IReadOnlyList<float> weightsFirst, IReadOnlyList<float> weightsLast, float positionBlend, float random01)
        {
            float total = 0f;
            for (int i = 0; i < weightsFirst.Count; i++) total += Weight(weightsFirst, weightsLast, i, positionBlend);
            if (total <= 0f) return -1;

            float r = Mathf.Clamp01(random01) * total;
            int last = -1;
            for (int i = 0; i < weightsFirst.Count; i++)
            {
                float w = Weight(weightsFirst, weightsLast, i, positionBlend);
                if (w <= 0f) continue;
                last = i;
                if (r < w) return i;
                r -= w;
            }
            return last; // random01 == 1 lands here
        }

        static float Weight(IReadOnlyList<float> first, IReadOnlyList<float> last, int i, float blend) =>
            Mathf.Max(0f, Mathf.Lerp(first[i], i < last.Count ? last[i] : first[i], blend));
    }
}
