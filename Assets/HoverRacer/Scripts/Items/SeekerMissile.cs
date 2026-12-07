using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Homing missile. It follows the track (spline position + lane) instead of flying straight, so it also
    /// gets through tubes, loops and banked turns; on the last metres (only when the target is nearly straight ahead) it flies straight at its target.
    /// A hit costs energy and cuts the thrust for a moment (the bike slows by its own drag - no jolt for the
    /// rider). An active shield swallows the hit and is used up. Without a target it flies ahead and fizzles out.
    /// </summary>
    public class SeekerMissile : MonoBehaviour
    {
        [Tooltip("Speed above the shooter's speed at launch (m/s)")]
        public float speedBonus = 40f;
        [Tooltip("Lowest flight speed (m/s)")]
        public float minSpeed = 90f;
        [Tooltip("Distance at which it stops following the track and flies straight at the target (m). " +
                 "Only when the target is nearly straight ahead along the track, so it never cuts through a wall in a turn")]
        public float homingDistance = 15f;
        [Tooltip("Max. angle between the track direction and the target for the straight final approach (degrees)")]
        public float homingAngle = 25f;
        [Tooltip("How fast it moves sideways to the target's lane while following the track (m/s)")]
        public float laneChaseSpeed = 18f;
        public float hitRadius = 2.5f;
        public float lifetime = 8f;
        [Tooltip("Height above the road while following the track (m)")]
        public float height = 1.2f;

        static readonly List<SeekerMissile> Active = new List<SeekerMissile>();

        HoverbikeController shooter, target;
        TrackGenerator track;
        ItemDefinition item;
        float t, lane, speed, life;
        bool homing; // once on the final approach it stays on it

        /// <summary>Number of missiles currently flying at this bike (for the HUD warning).</summary>
        public static int IncomingFor(HoverbikeController bike)
        {
            int n = 0;
            foreach (SeekerMissile m in Active)
                if (m != null && m.target == bike) n++;
            return n;
        }

        public static SeekerMissile Launch(HoverbikeController shooter, HoverbikeController target, TrackGenerator track,
                                           ItemDefinition item, Material body, Material trail)
        {
            var go = new GameObject("Seeker Missile");
            var m = go.AddComponent<SeekerMissile>();
            m.shooter = shooter;
            m.target = target;
            m.track = track;
            m.item = item;
            m.speed = Mathf.Max(m.minSpeed, shooter.Speed + m.speedBonus);
            m.t = track.GetNearestT(shooter.transform.position, out _);
            TrackFrame f = track.GetWorldFrame(m.t);
            m.lane = Vector3.Dot(shooter.transform.position - f.position, f.right);
            go.transform.SetPositionAndRotation(shooter.transform.position + shooter.transform.up * m.height + shooter.transform.forward * 3f,
                                                shooter.transform.rotation);

            // Body: a small glowing dart, plus a short trail
            GameObject dart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(dart.GetComponent<Collider>());
            dart.transform.SetParent(go.transform, false);
            dart.transform.localScale = new Vector3(0.25f, 0.25f, 1.1f);
            var r = dart.GetComponent<MeshRenderer>();
            r.sharedMaterial = body;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (trail != null)
            {
                var tr = go.AddComponent<TrailRenderer>();
                tr.sharedMaterial = trail;
                tr.time = 0.35f;
                tr.startWidth = 0.35f;
                tr.endWidth = 0f;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Active.Add(m);
            return m;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            if (life > lifetime || track == null) { Destroy(gameObject); return; }

            Vector3 pos = transform.position;
            if (target != null)
            {
                Vector3 aim = target.transform.position + target.transform.up * 0.5f;
                float dist = Vector3.Distance(pos, aim);
                if (dist < hitRadius) { Hit(); return; }
                TrackFrame tf = track.GetWorldFrame(t);
                // (very close it homes in any case, so it cannot overshoot a bike right next to it)
                if (homing || dist < homingDistance && (Vector3.Angle(tf.forward, aim - pos) < homingAngle || dist < hitRadius * 2.5f))
                {
                    // Final approach: straight at the bike
                    homing = true;
                    Vector3 next = Vector3.MoveTowards(pos, aim, speed * dt);
                    transform.SetPositionAndRotation(next, Quaternion.LookRotation(aim - pos, target.transform.up));
                    return;
                }
                // Drift towards the target's lane while following the track
                float targetLane = Vector3.Dot(target.transform.position - tf.position, tf.right);
                lane = Mathf.MoveTowards(lane, targetLane, laneChaseSpeed * dt);
            }

            float length = Mathf.Max(1f, track.Length);
            t = track.IsClosed ? Mathf.Repeat(t + speed * dt / length, 1f) : Mathf.Clamp01(t + speed * dt / length);
            TrackFrame f = track.GetWorldFrame(t);
            Vector3 p = f.position + f.right * lane + f.up * height;
            transform.SetPositionAndRotation(Vector3.Lerp(pos, p, 1f - Mathf.Exp(-20f * dt)), Quaternion.LookRotation(f.forward, f.up));
        }

        void Hit()
        {
            ApplyHit(target, item, transform.position);
            Destroy(gameObject);
        }

        /// <summary>Weapon hit on a bike: energy loss and a short thrust cut, unless a shield takes it.</summary>
        public static void ApplyHit(HoverbikeController bike, ItemDefinition item, Vector3 point)
        {
            if (bike == null || item == null) return;
            bool shielded = bike.Items != null && bike.Items.ShieldActive;
            if (bike.Energy != null) bike.Energy.Damage(item.strength, point, DamageSource.Weapon);
            else if (shielded) bike.Items.BreakShield();
            if (!shielded) bike.CutThrust(item.duration);
        }
    }
}
