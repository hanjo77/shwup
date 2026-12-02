using System;
using NUnit.Framework;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the extras: position blend, weighted choice, names in the string table.</summary>
    public class ItemTests
    {
        [Test]
        public void PositionBlend_LeaderIsZero_LastIsOne()
        {
            Assert.That(ItemMath.PositionBlend(1, 4), Is.EqualTo(0f));
            Assert.That(ItemMath.PositionBlend(4, 4), Is.EqualTo(1f));
            Assert.That(ItemMath.PositionBlend(2, 3), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(ItemMath.PositionBlend(1, 1), Is.EqualTo(0f), "racing alone");
        }

        [Test]
        public void Pick_FollowsWeights()
        {
            // Item 0 weight 1, item 1 weight 3: random below 0.25 = item 0, above = item 1
            var weights = new[] { 1f, 3f };
            Assert.That(ItemMath.Pick(weights, 0.2f), Is.EqualTo(0));
            Assert.That(ItemMath.Pick(weights, 0.3f), Is.EqualTo(1));
            Assert.That(ItemMath.Pick(weights, 1f), Is.EqualTo(1), "upper end stays in range");
        }

        [Test]
        public void Pick_SkipsZeroWeights_AndReturnsMinusOneWhenEmpty()
        {
            Assert.That(ItemMath.Pick(new[] { 0f, 2f }, 0f), Is.EqualTo(1));
            Assert.That(ItemMath.Pick(new[] { 0f, 0f }, 0.5f), Is.EqualTo(-1));
            Assert.That(ItemMath.Pick(new float[0], 0.5f), Is.EqualTo(-1));
        }

        [Test]
        public void PadRow_SetExtraWins_MissingOnesAreOpen()
        {
            var row = new PadRow { count = 3 };
            row.items.Add(ItemType.Shield);
            Assert.That(row.TryGetItem(0, out ItemType first), Is.True);
            Assert.That(first, Is.EqualTo(ItemType.Shield));
            Assert.That(row.TryGetItem(1, out _), Is.False, "no entry = filled at random at race start");
        }

        [Test]
        public void ClosestAhead_PicksNearestBikeInFront_WithinRange()
        {
            // Lap 1000 m; shooter at 1.50 laps. Others: 0.2 laps behind, 0.05 ahead (50 m), 0.1 ahead (100 m)
            var others = new[] { 1.3f, 1.55f, 1.6f };
            Assert.That(ItemMath.ClosestAhead(1.5f, others, 1000f, 300f), Is.EqualTo(1));
            Assert.That(ItemMath.ClosestAhead(1.5f, others, 1000f, 40f), Is.EqualTo(-1), "out of range");
            Assert.That(ItemMath.ClosestAhead(1.7f, others, 1000f, 300f), Is.EqualTo(-1), "leader has nobody ahead");
            Assert.That(ItemMath.ClosestAhead(1.5f, new[] { 2.45f }, 1000f, 300f), Is.EqualTo(-1),
                "a bike almost a lap ahead is 950 m away, not just in front");
        }

        [Test]
        public void EveryItemType_HasAName()
        {
            foreach (ItemType type in Enum.GetValues(typeof(ItemType)))
            {
                string key = "item." + type.ToString().ToLowerInvariant();
                Assert.That(StringTable.Lookup(key, Language.English), Is.Not.Null.And.Not.Empty, key);
            }
        }
    }
}
