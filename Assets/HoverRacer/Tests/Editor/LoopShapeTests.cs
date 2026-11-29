using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the loop math (Window > General > Test Runner > EditMode).</summary>
    public class LoopShapeTests
    {
        const float Eps = 1e-3f;

        static LoopSettings Default() => new LoopSettings { radius = 30f, lateralOffset = 18f, offsetToRight = true, turns = 1, knotsPerTurn = 12 };

        [Test]
        public void Start_IsAtEntry_DrivingForward_UpIsUp()
        {
            LoopShape.Evaluate(Default(), 0f, out Vector3 p, out Vector3 f, out Vector3 u);
            Assert.That(p.magnitude, Is.LessThan(Eps));
            Assert.That(Vector3.Distance(f, Vector3.forward), Is.LessThan(Eps));
            Assert.That(Vector3.Distance(u, Vector3.up), Is.LessThan(Eps));
        }

        [Test]
        public void Top_IsUpsideDown_AtTwiceRadius()
        {
            LoopSettings s = Default();
            LoopShape.Evaluate(s, Mathf.PI, out Vector3 p, out Vector3 f, out Vector3 u);
            Assert.That(p.y, Is.EqualTo(2f * s.radius).Within(Eps));
            Assert.That(f.z, Is.LessThan(-0.9f), "driving backwards at the top");
            Assert.That(u.y, Is.LessThan(-0.9f), "surface normal points down at the top");
        }

        [Test]
        public void Exit_IsOffsetSideways_DrivingStraight()
        {
            LoopSettings s = Default();
            LoopShape.Evaluate(s, LoopShape.TotalAngle(s), out Vector3 p, out Vector3 f, out Vector3 u);
            Assert.That(Vector3.Distance(p, new Vector3(s.lateralOffset, 0f, 0f)), Is.LessThan(Eps));
            Assert.That(Vector3.Distance(f, Vector3.forward), Is.LessThan(Eps));
            Assert.That(Vector3.Distance(u, Vector3.up), Is.LessThan(Eps));
        }

        [Test]
        public void OffsetLeft_MirrorsSideways()
        {
            LoopSettings s = Default();
            s.offsetToRight = false;
            LoopShape.Evaluate(s, LoopShape.TotalAngle(s), out Vector3 p, out _, out _);
            Assert.That(p.x, Is.EqualTo(-s.lateralOffset).Within(Eps));
        }

        [Test]
        public void Normal_IsAlwaysPerpendicularToDirection()
        {
            LoopSettings s = Default();
            for (int i = 0; i <= 64; i++)
            {
                LoopShape.Evaluate(s, LoopShape.TotalAngle(s) * i / 64f, out _, out Vector3 f, out Vector3 u);
                Assert.That(Mathf.Abs(Vector3.Dot(f, u)), Is.LessThan(Eps));
                Assert.That(u.magnitude, Is.EqualTo(1f).Within(Eps));
            }
        }

        [Test]
        public void BuildKnots_CountAndExitPosition_InWorldBasis()
        {
            LoopSettings s = Default();
            s.turns = 2;
            Vector3 entry = new Vector3(10f, 5f, -3f);
            // Entry driving along +x, so "right" is -z
            var knots = LoopShape.BuildKnots(s, entry, Vector3.right, Vector3.up);
            Assert.That(knots.Count, Is.EqualTo(24));

            Vector3 exit = (Vector3)knots[knots.Count - 1].Position;
            Vector3 expected = entry + new Vector3(0f, 0f, -s.lateralOffset * 2f);
            Assert.That(Vector3.Distance(exit, expected), Is.LessThan(Eps));

            Quaternion rot = knots[knots.Count - 1].Rotation;
            Assert.That(Vector3.Distance(rot * Vector3.forward, Vector3.right), Is.LessThan(Eps));
            Assert.That(Vector3.Distance(rot * Vector3.up, Vector3.up), Is.LessThan(Eps));
        }

        [Test]
        public void BuiltSpline_FollowsAnalyticLoop()
        {
            // Builds a small spline (straight in, loop, straight out) and checks the Bezier curve
            // stays close to the ideal circle, so the track mesh really is round.
            LoopSettings s = Default();
            var spline = new Spline();
            spline.Add(new BezierKnot(new float3(0f, 0f, -50f)), TangentMode.AutoSmooth);
            spline.Add(new BezierKnot(float3.zero), TangentMode.AutoSmooth);
            spline.Add(new BezierKnot(new float3(s.lateralOffset, 0f, 60f)), TangentMode.AutoSmooth);

            var entryKnot = LoopShape.BuildEntryKnot(s, spline[1], Vector3.forward, Vector3.up);
            spline.SetTangentMode(1, TangentMode.Continuous);
            spline.SetKnot(1, entryKnot);
            var knots = LoopShape.BuildKnots(s, Vector3.zero, Vector3.forward, Vector3.up);
            for (int i = 0; i < knots.Count; i++) spline.Insert(2 + i, knots[i], TangentMode.Mirrored);

            Assert.That(spline.Count, Is.EqualTo(3 + knots.Count));

            // Middle of each loop segment: distance to the loop centre line should be ~radius
            for (int k = 1; k < 1 + knots.Count; k++)
            {
                float t = spline.ConvertIndexUnit(k + 0.5f, PathIndexUnit.Knot, PathIndexUnit.Normalized);
                Vector3 p = (Vector3)spline.EvaluatePosition(t);
                float distToAxis = new Vector2(p.y - s.radius, p.z).magnitude;
                Assert.That(distToAxis, Is.EqualTo(s.radius).Within(s.radius * 0.01f), $"segment {k}");
            }
        }

        [Test]
        public void GForce_MatchesFormula()
        {
            Assert.That(LoopShape.GForce(30f, 30f), Is.EqualTo(30f / 9.81f).Within(Eps));
        }
    }
}
