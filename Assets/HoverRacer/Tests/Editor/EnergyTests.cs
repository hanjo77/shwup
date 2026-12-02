using NUnit.Framework;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the energy rules (damage, system failure at 0, restart, restore).</summary>
    public class EnergyTests
    {
        [Test]
        public void ImpactDamage_FreeBelowMinimum_LinearAbove()
        {
            Assert.That(EnergyState.ImpactDamage(3f, 4f, 1.5f), Is.EqualTo(0f));
            Assert.That(EnergyState.ImpactDamage(4f, 4f, 1.5f), Is.EqualTo(0f));
            Assert.That(EnergyState.ImpactDamage(14f, 4f, 1.5f), Is.EqualTo(15f).Within(1e-4f));
        }

        [Test]
        public void Damage_LowersEnergy_AndReportsAmountRemoved()
        {
            var e = new EnergyState(100f);
            Assert.That(e.Damage(30f, 3f), Is.EqualTo(30f));
            Assert.That(e.Value, Is.EqualTo(70f));
            Assert.That(e.Fraction, Is.EqualTo(0.7f).Within(1e-4f));
            Assert.That(e.IsFailed, Is.False);
        }

        [Test]
        public void ReachingZero_StartsFailure_ThenRestartsWithShare()
        {
            var e = new EnergyState(100f);
            Assert.That(e.Damage(150f, 3f), Is.EqualTo(100f), "can't lose more than is left");
            Assert.That(e.Value, Is.EqualTo(0f));
            Assert.That(e.IsFailed, Is.True);

            Assert.That(e.Damage(20f, 3f), Is.EqualTo(0f), "no damage while the system is down");
            Assert.That(e.Restore(20f), Is.EqualTo(0f), "no charging while the system is down");

            Assert.That(e.Tick(2f, 0.3f), Is.False);
            Assert.That(e.IsFailed, Is.True);
            Assert.That(e.Tick(1.5f, 0.3f), Is.True, "restart after 3 s");
            Assert.That(e.IsFailed, Is.False);
            Assert.That(e.Value, Is.EqualTo(30f).Within(1e-4f));
        }

        [Test]
        public void Restore_StopsAtMaximum()
        {
            var e = new EnergyState(80f);
            e.Damage(10f, 3f);
            Assert.That(e.Restore(25f), Is.EqualTo(10f));
            Assert.That(e.Value, Is.EqualTo(80f));
        }

        [Test]
        public void Tick_DoesNothingWhileRunning()
        {
            var e = new EnergyState(100f);
            Assert.That(e.Tick(10f, 0.3f), Is.False);
            Assert.That(e.Value, Is.EqualTo(100f));
        }
    }
}
