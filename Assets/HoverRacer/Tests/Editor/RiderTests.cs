using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the rider: two-bone IK maths and the Rider Definition helpers.</summary>
    public class RiderTests
    {
        GameObject shoulder;
        Transform upper, lower, hand;

        [SetUp]
        public void BuildArm()
        {
            // A straight arm along +X: shoulder at 0, elbow at 0.3, wrist at 0.55 (bones 0.3 and 0.25 long)
            shoulder = new GameObject("UpperArm");
            upper = shoulder.transform;
            lower = new GameObject("LowerArm").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(0.3f, 0f, 0f);
            hand = new GameObject("Wrist").transform;
            hand.SetParent(lower, false);
            hand.localPosition = new Vector3(0.25f, 0f, 0f);
            // Bend the elbow a little downwards so it has a bend direction
            lower.localRotation = Quaternion.Euler(0f, 0f, -20f);
        }

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(shoulder);

        [Test]
        public void ReachableTargetIsReached()
        {
            var target = new Vector3(0.2f, 0.1f, 0.3f);
            TwoBoneIK.Solve(upper, lower, hand, target, new Vector3(0f, -1f, 0f));
            Assert.Less(Vector3.Distance(hand.position, target), 0.001f);
        }

        [Test]
        public void BoneLengthsStayTheSame()
        {
            TwoBoneIK.Solve(upper, lower, hand, new Vector3(0.1f, 0.3f, 0.2f), new Vector3(0f, -1f, 0f));
            Assert.AreEqual(0.3f, Vector3.Distance(upper.position, lower.position), 1e-4f);
            Assert.AreEqual(0.25f, Vector3.Distance(lower.position, hand.position), 1e-4f);
        }

        [Test]
        public void ElbowBendsTowardsThePole()
        {
            TwoBoneIK.Solve(upper, lower, hand, new Vector3(0.4f, 0f, 0f), new Vector3(0.2f, -1f, 0f));
            Assert.Less(lower.position.y, -0.05f, "elbow should point down, towards the pole");
            TwoBoneIK.Solve(upper, lower, hand, new Vector3(0.4f, 0f, 0f), new Vector3(0.2f, 1f, 0f));
            Assert.Greater(lower.position.y, 0.05f, "elbow should point up, towards the new pole");
        }

        [Test]
        public void TooFarTargetStretchesTheArmTowardsIt()
        {
            var target = new Vector3(0f, 0f, 2f);
            TwoBoneIK.Solve(upper, lower, hand, target, new Vector3(0f, -1f, 0f));
            Assert.AreEqual(0.55f, hand.position.magnitude, 0.002f);
            Assert.Greater(Vector3.Dot(hand.position.normalized, Vector3.forward), 0.999f);
        }

        [Test]
        public void SidePlaceholderIsReplaced()
        {
            Assert.AreEqual("UpperArm.L", RiderDefinition.Side("UpperArm.{side}", "L"));
            Assert.AreEqual("Neck", RiderDefinition.Side("Neck", "R"));
        }

        [Test]
        public void SuitColourFollowsThePaintSetting()
        {
            var rider = ScriptableObject.CreateInstance<RiderDefinition>();
            rider.paint = RiderPaint.SameAsBike;
            Assert.AreEqual(Color.cyan, rider.SuitColor(Color.cyan));
            rider.paint = RiderPaint.Fixed;
            rider.fixedColor = SpectrumColor.Yellow;
            Assert.AreEqual(SpectrumPalette.ToColor(SpectrumColor.Yellow, true), rider.SuitColor(Color.cyan));
            rider.paint = RiderPaint.None;
            Assert.IsNull(rider.SuitColor(Color.cyan));
            Object.DestroyImmediate(rider);
        }
    }
}
