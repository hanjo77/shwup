using UnityEngine;

namespace HoverRacer
{
    /// <summary>Where an energy loss comes from (the shield blocks some of them).</summary>
    public enum DamageSource { Collision, Respawn, Weapon }

    /// <summary>
    /// A bike's energy (player and AI alike). Collisions with walls and other bikes cost energy;
    /// at 0 the bike has a short system failure: no thrust for a few seconds (it rolls out gently),
    /// then it restarts with part of its energy. The values per bike are in <see cref="HoverbikeProfile"/>
    /// (header "Energy"), the failure rules on the <see cref="RaceManager"/>, which also adds this component.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class BikeEnergy : MonoBehaviour
    {
        [Tooltip("Seconds without thrust when the energy reaches 0")]
        public float failureDuration = 3f;
        [Tooltip("Energy after the restart, as a share of the maximum (0.3 = 30 %)")]
        [Range(0f, 1f)] public float restartFraction = 0.3f;
        [Tooltip("Minimum time between two damage hits (s), so one crash doesn't count several times")]
        public float hitCooldown = 0.3f;

        /// <summary>Energy was lost: amount, world position of the hit.</summary>
        public event System.Action<float, Vector3> Damaged;
        public event System.Action FailureStarted;
        public event System.Action FailureEnded;

        public float Energy => State.Value;
        public float MaxEnergy => State.Max;
        public float Fraction => State.Fraction;
        public bool IsFailed => State.IsFailed;
        public float FailureTimeLeft => State.FailureTimeLeft;

        HoverbikeController bike;
        EnergyState state;
        float lastHitTime = -10f;

        EnergyState State => state ??= new EnergyState(Profile != null ? Profile.maxEnergy : 100f);
        HoverbikeProfile Profile => bike != null ? bike.Profile : null;

        void Awake()
        {
            bike = GetComponent<HoverbikeController>();
            bike.Energy = this; // the controller cuts the thrust during a failure
        }

        void Start()
        {
            // Read the maximum now: the RaceManager may have swapped in the chosen bike's profile after Awake
            state = new EnergyState(Profile != null ? Profile.maxEnergy : 100f);
        }

        void FixedUpdate()
        {
            if (State.Tick(Time.fixedDeltaTime, restartFraction)) FailureEnded?.Invoke();
        }

        /// <summary>A hit was blocked by the shield: amount it would have cost, world position.</summary>
        public event System.Action<float, Vector3> Blocked;

        /// <summary>Removes energy (walls, bikes, respawns, later weapons). Returns the energy actually lost.</summary>
        /// <summary>What caused the latest damage (read in <see cref="Damaged"/>, e.g. for the matching sound).</summary>
        public DamageSource LastSource { get; private set; }
        /// <summary>True when the latest collision was with another bike, false for walls and obstacles.</summary>
        public bool LastHitWasBike { get; private set; }

        public float Damage(float amount, Vector3 point, DamageSource source = DamageSource.Collision)
        {
            LastSource = source;
            // An active shield swallows crashes, and a weapon hit uses it up. Falling off the track still costs.
            ItemHolder items = bike != null ? bike.Items : null;
            if (source != DamageSource.Respawn && items != null && items.ShieldActive && amount > 0f && !State.IsFailed)
            {
                if (source == DamageSource.Weapon) items.BreakShield();
                Blocked?.Invoke(amount, point);
                return 0f;
            }

            bool wasFailed = State.IsFailed;
            float removed = State.Damage(amount, failureDuration);
            if (removed <= 0f) return 0f;
            Damaged?.Invoke(removed, point);
            if (!wasFailed && State.IsFailed) FailureStarted?.Invoke();
            return removed;
        }

        /// <summary>Adds energy (later: converting an item). Returns the energy actually added.</summary>
        public float Restore(float amount) => State.Restore(amount);

        void OnCollisionEnter(Collision collision)
        {
            HoverbikeProfile p = Profile;
            if (p == null || Time.time < lastHitTime + hitCooldown) return;

            // Strongest part of the relative velocity that goes into a contact surface
            Vector3 up = transform.up;
            float impact = 0f;
            Vector3 point = transform.position;
            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint c = collision.GetContact(i);
                // Floor/ceiling contacts (e.g. a hard landing) don't count unless the profile says so
                if (p.ignoreFloorImpacts && Mathf.Abs(Vector3.Dot(c.normal, up)) > 0.7f) continue;
                float s = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, c.normal));
                if (s > impact) { impact = s; point = c.point; }
            }

            float damage = EnergyState.ImpactDamage(impact, p.minImpactSpeed, p.damagePerImpactSpeed);
            bool otherBike = collision.rigidbody != null && collision.rigidbody.TryGetComponent(out HoverbikeController _);
            if (otherBike) damage *= p.bikeCollisionDamageFactor;
            if (damage <= 0f) return;

            lastHitTime = Time.time;
            LastHitWasBike = otherBike;
            Damage(damage, point);
        }
    }
}
