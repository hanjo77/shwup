using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The pure rules of a bike's energy, without Unity components (so EditMode tests can check them):
    /// damage lowers it; at 0 the bike suffers a "system failure" for a few seconds and then restarts
    /// with a share of its energy. Used by <see cref="BikeEnergy"/>.
    /// </summary>
    public class EnergyState
    {
        public float Max { get; private set; }
        public float Value { get; private set; }
        /// <summary>Seconds left of the current system failure, 0 = running normally.</summary>
        public float FailureTimeLeft { get; private set; }
        public bool IsFailed => FailureTimeLeft > 0f;
        /// <summary>Energy as 0..1 (for the HUD bar).</summary>
        public float Fraction => Value / Max;

        public EnergyState(float max)
        {
            Max = Mathf.Max(1f, max);
            Value = Max;
        }

        /// <summary>
        /// Removes energy. Returns how much was actually removed (0 while the system is down - a bike
        /// that is already out can't lose more). Reaching 0 starts a failure of <paramref name="failureDuration"/> s.
        /// </summary>
        public float Damage(float amount, float failureDuration)
        {
            if (amount <= 0f || IsFailed) return 0f;
            float removed = Mathf.Min(amount, Value);
            Value -= removed;
            if (Value <= 0f)
            {
                Value = 0f;
                FailureTimeLeft = Mathf.Max(0.01f, failureDuration);
            }
            return removed;
        }

        /// <summary>
        /// Advances the failure timer. When it runs out the bike restarts with
        /// <paramref name="restartFraction"/> of its maximum energy; returns true in that step.
        /// </summary>
        public bool Tick(float dt, float restartFraction)
        {
            if (!IsFailed) return false;
            FailureTimeLeft -= dt;
            if (FailureTimeLeft > 0f) return false;
            FailureTimeLeft = 0f;
            Value = Max * Mathf.Clamp01(restartFraction);
            return true;
        }

        /// <summary>Adds energy up to the maximum (not while the system is down). Returns how much was added.</summary>
        public float Restore(float amount)
        {
            if (amount <= 0f || IsFailed) return 0f;
            float added = Mathf.Min(amount, Max - Value);
            Value += added;
            return added;
        }

        /// <summary>
        /// Damage of an impact: nothing below <paramref name="minImpactSpeed"/> (light scrapes are free),
        /// above it <paramref name="damagePerSpeed"/> energy per m/s. "Impact speed" is only the part of the
        /// velocity that goes INTO the wall, so sliding along a wall costs little, a head-on hit a lot.
        /// </summary>
        public static float ImpactDamage(float impactSpeed, float minImpactSpeed, float damagePerSpeed)
        {
            return Mathf.Max(0f, impactSpeed - minImpactSpeed) * Mathf.Max(0f, damagePerSpeed);
        }
    }
}
