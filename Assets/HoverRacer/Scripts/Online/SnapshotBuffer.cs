using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Makes another player's bike move smoothly although its updates arrive only every few frames and never evenly.
    /// The trick ("interpolation delay"): we show the bike a little in the past (e.g. 0.15 s). Then there are almost always
    /// two received states around the moment we show, and we blend between them. Without it the bike would jump.
    /// The blend is a Hermite curve: it uses both positions and both velocities, so the bike follows curves instead of
    /// cutting straight lines between the points. If updates stop for a moment, it guesses ahead from the last velocity
    /// (extrapolation, at most <see cref="MaxExtrapolation"/> seconds).
    /// The owner's clock and ours are not in sync, so the buffer learns the difference ("offset") from the arrivals.
    /// No Unity objects, no network library: EditMode tests check it.
    /// </summary>
    public class SnapshotBuffer
    {
        /// <summary>How far ahead of the last received state the bike may be guessed (seconds), then it waits.</summary>
        public const float MaxExtrapolation = 0.25f;
        /// <summary>How quickly the clock offset follows a slower connection (share per arrival).</summary>
        const float OffsetRise = 0.02f;
        const int Capacity = 32;

        readonly List<BikeNetState> states = new List<BikeNetState>(Capacity);
        float offset; // our clock minus the owner's clock, including the network delay (smallest seen, slowly rising)
        bool hasOffset;

        public int Count => states.Count;

        /// <summary>The newest state received, or default when there is none.</summary>
        public BikeNetState Latest => states.Count > 0 ? states[states.Count - 1] : default;

        /// <summary>Adds a state that arrived at <paramref name="localNow"/> (our clock). Old or repeated states are ignored.</summary>
        public void Add(BikeNetState state, float localNow)
        {
            if (states.Count > 0 && state.time <= states[states.Count - 1].time) return;

            // The fastest arrival tells us the real offset; a slower one may be a late packet, or the connection got slower:
            // follow smaller values at once (less delay), bigger ones only slowly (no jumps from a single late packet)
            float seen = localNow - state.time;
            if (!hasOffset || seen < offset) offset = seen;
            else offset += (seen - offset) * OffsetRise;
            hasOffset = true;

            states.Add(state);
            if (states.Count > Capacity) states.RemoveAt(0);
        }

        /// <summary>
        /// The bike's state to show at <paramref name="localNow"/> (our clock), <paramref name="delay"/> seconds in the past.
        /// False when nothing has arrived yet.
        /// </summary>
        public bool Sample(float localNow, float delay, out BikeNetState result)
        {
            result = default;
            if (states.Count == 0) return false;
            float t = localNow - offset - delay; // the moment to show, on the owner's clock

            BikeNetState first = states[0];
            if (t <= first.time)
            {
                result = first;
                return true;
            }

            BikeNetState last = states[states.Count - 1];
            if (t >= last.time)
            {
                // No newer state yet: guess ahead along the last velocity, for a short while only
                float ahead = Mathf.Min(t - last.time, MaxExtrapolation);
                result = last;
                result.position = last.position + last.velocity * ahead;
                result.time = last.time + ahead;
                return true;
            }

            // Find the two states around t (the list is short and sorted by time)
            int i = states.Count - 2;
            while (i > 0 && states[i].time > t) i--;
            BikeNetState a = states[i];
            BikeNetState b = states[i + 1];
            float span = Mathf.Max(1e-4f, b.time - a.time);
            float s = Mathf.Clamp01((t - a.time) / span);

            result.time = t;
            result.position = Hermite(a.position, a.velocity * span, b.position, b.velocity * span, s);
            result.rotation = Quaternion.Slerp(a.rotation, b.rotation, s);
            result.velocity = Vector3.Lerp(a.velocity, b.velocity, s);
            result.steer = Mathf.Lerp(a.steer, b.steer, s);
            result.progress = Mathf.Lerp(a.progress, b.progress, s);
            result.finished = s >= 1f ? b.finished : a.finished;
            return true;
        }

        /// <summary>Cubic Hermite curve from p0 (tangent m0) to p1 (tangent m1), s = 0..1.</summary>
        public static Vector3 Hermite(Vector3 p0, Vector3 m0, Vector3 p1, Vector3 m1, float s)
        {
            float s2 = s * s;
            float s3 = s2 * s;
            return (2f * s3 - 3f * s2 + 1f) * p0 + (s3 - 2f * s2 + s) * m0 + (-2f * s3 + 3f * s2) * p1 + (s3 - s2) * m1;
        }

        public void Clear()
        {
            states.Clear();
            hasOffset = false;
            offset = 0f;
        }
    }
}
