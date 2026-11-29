using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer
{
    /// <summary>Settings for one loop (shown in the loop tool window).</summary>
    [Serializable]
    public class LoopSettings
    {
        [Tooltip("Radius des Loopings in Metern. Der höchste Punkt liegt auf 2 x Radius")]
        [Min(5f)] public float radius = 30f;
        [Tooltip("Seitlicher Versatz pro Umlauf (m). Muss grösser als die Streckenbreite sein, sonst trifft die Ausfahrt die Einfahrt")]
        [Min(0f)] public float lateralOffset = 18f;
        [Tooltip("Versatz nach rechts (an) oder links (aus), in Fahrtrichtung gesehen")]
        public bool offsetToRight = true;
        [Tooltip("Anzahl Umläufe (2 = Doppel-Looping)")]
        [Range(1, 3)] public int turns = 1;
        [Tooltip("Spline-Knoten pro Umlauf. Mehr = runder, 12 reicht meistens")]
        [Range(6, 24)] public int knotsPerTurn = 12;

        public LoopSettings Clone() => (LoopSettings)MemberwiseClone();
    }

    /// <summary>
    /// Loop math. A loop is a circle in the plane spanned by the entry's "forward" and "up",
    /// which drifts sideways at the same time (otherwise the exit would land exactly on the entry).
    /// The sideways offset follows (θ - sin θ) / 2π: its slope is 0 at start and end,
    /// so the bike enters and leaves the loop driving straight.
    ///
    /// Coordinates here are relative to the entry: x = right, y = up, z = forward.
    /// The surface normal ("up") always points to the loop centre - that is exactly where
    /// the hoverbike's track gravity pulls, so the bike sticks to the surface upside down.
    /// </summary>
    public static class LoopShape
    {
        const float TwoPi = Mathf.PI * 2f;

        /// <summary>Position, driving direction (normalized) and surface normal at angle θ (radians).</summary>
        public static void Evaluate(LoopSettings s, float theta, out Vector3 position, out Vector3 forward, out Vector3 up)
        {
            float side = s.offsetToRight ? 1f : -1f;
            float r = s.radius;
            float lat = s.lateralOffset * side;
            float sin = Mathf.Sin(theta), cos = Mathf.Cos(theta);

            position = new Vector3(lat * (theta - sin) / TwoPi, r * (1f - cos), r * sin);
            Vector3 d = Derivative(s, theta);
            forward = d.normalized;

            // Direction to the circle centre, made perpendicular to the driving direction
            Vector3 inward = new Vector3(0f, cos, -sin);
            up = Vector3.ProjectOnPlane(inward, forward).normalized;
        }

        /// <summary>Derivative of the position with respect to θ (used for Bezier tangents).</summary>
        public static Vector3 Derivative(LoopSettings s, float theta)
        {
            float side = s.offsetToRight ? 1f : -1f;
            float lat = s.lateralOffset * side;
            return new Vector3(lat * (1f - Mathf.Cos(theta)) / TwoPi, s.radius * Mathf.Sin(theta), s.radius * Mathf.Cos(theta));
        }

        /// <summary>Total rotation angle of all turns.</summary>
        public static float TotalAngle(LoopSettings s) => TwoPi * Mathf.Max(1, s.turns);

        /// <summary>Approximate driving distance through the loop (m).</summary>
        public static float ApproxLength(LoopSettings s)
        {
            float perTurn = Mathf.Sqrt(Mathf.Pow(TwoPi * s.radius, 2f) + s.lateralOffset * s.lateralOffset);
            return perTurn * Mathf.Max(1, s.turns);
        }

        /// <summary>Centripetal load in g at a given speed (m/s): a = v² / r.</summary>
        public static float GForce(float speed, float radius) => speed * speed / Mathf.Max(0.01f, radius) / 9.81f;

        /// <summary>
        /// Length of a Bezier tangent for a curve piece spanning dTheta.
        /// Rule of thumb (Hermite to Bezier): tangent = derivative * step / 3.
        /// </summary>
        public static float TangentLength(LoopSettings s, float theta, float dTheta) => Derivative(s, theta).magnitude * dTheta / 3f;

        /// <summary>
        /// Builds the loop knots (without the entry knot, with the exit knot last) in spline space.
        /// entryPos/entryForward/entryUp describe the entry knot.
        /// Tangents are in knot space along z, because each knot's rotation looks along the curve.
        /// </summary>
        public static List<BezierKnot> BuildKnots(LoopSettings s, Vector3 entryPos, Vector3 entryForward, Vector3 entryUp)
        {
            BuildEntryBasis(entryForward, entryUp, out Vector3 F, out Vector3 U, out Vector3 R);

            int count = Mathf.Max(6, s.knotsPerTurn) * Mathf.Max(1, s.turns);
            float step = TotalAngle(s) / count;
            var knots = new List<BezierKnot>(count);

            for (int i = 1; i <= count; i++)
            {
                float theta = i * step;
                Evaluate(s, theta, out Vector3 p, out Vector3 fwd, out Vector3 up);
                Vector3 pw = entryPos + R * p.x + U * p.y + F * p.z;
                Vector3 fw = R * fwd.x + U * fwd.y + F * fwd.z;
                Vector3 uw = R * up.x + U * up.y + F * up.z;

                float len = TangentLength(s, theta, step);
                knots.Add(new BezierKnot(
                    (float3)pw,
                    new float3(0f, 0f, -len),
                    new float3(0f, 0f, len),
                    (quaternion)Quaternion.LookRotation(fw, uw)));
            }
            return knots;
        }

        /// <summary>Re-orients the entry knot so it blends smoothly into the loop.</summary>
        public static BezierKnot BuildEntryKnot(LoopSettings s, BezierKnot original, Vector3 entryForward, Vector3 entryUp)
        {
            BuildEntryBasis(entryForward, entryUp, out Vector3 F, out Vector3 U, out _);
            int count = Mathf.Max(6, s.knotsPerTurn) * Mathf.Max(1, s.turns);
            float step = TotalAngle(s) / count;
            float inLen = math.length(original.TangentIn);
            if (inLen < 0.01f) inLen = TangentLength(s, 0f, step);
            return new BezierKnot(
                original.Position,
                new float3(0f, 0f, -inLen),
                new float3(0f, 0f, TangentLength(s, 0f, step)),
                (quaternion)Quaternion.LookRotation(F, U));
        }

        /// <summary>Orthonormal entry basis (right = Cross(up, forward), same as TrackGenerator).</summary>
        public static void BuildEntryBasis(Vector3 forward, Vector3 up, out Vector3 F, out Vector3 U, out Vector3 R)
        {
            F = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            U = up.sqrMagnitude > 1e-6f ? up : Vector3.up;
            R = Vector3.Cross(U, F);
            if (R.sqrMagnitude < 1e-6f) R = Vector3.Cross(Vector3.up, F);
            R.Normalize();
            U = Vector3.Cross(F, R).normalized;
        }
    }
}
