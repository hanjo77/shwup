using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Hoverbike driving physics:
    /// 1. Two probes (front/back) sample the track via raycasts.
    /// 2. A spring-damper system holds the hover height.
    /// 3. Gravity always points towards the track (tubes, banked turns, loops).
    /// 4. Thrust, drag, lateral grip and steering around the up axis.
    /// Rotation is set directly (FreezeRotation) so collisions don't twist the bike.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HoverbikeController : MonoBehaviour
    {
        public HoverbikeProfile profile;
        [Tooltip("Player input (BikeInput) or computer driver (AIDriver)")]
        public BikeControls input;
        [Tooltip("Visual model that leans into turns (no colliders)")]
        public Transform visual;
        [Tooltip("Distance of the front/rear probe from the centre (m)")]
        public float probeOffset = 0.9f;

        public float Speed => IsPuppet ? puppetVelocity.magnitude : rb != null ? rb.linearVelocity.magnitude : 0f;
        public float SpeedKmh => Speed * 3.6f;
        public bool IsGrounded { get; private set; }
        public float TimeAirborne { get; private set; }
        public Vector3 SurfaceNormal => surfaceNormal;
        public HoverbikeProfile Profile => profile;
        /// <summary>Energy of this bike (set by <see cref="BikeEnergy"/> itself), null = no energy rules.</summary>
        public BikeEnergy Energy { get; set; }
        /// <summary>Extra slot of this bike (set by <see cref="ItemHolder"/> itself), null = no extras.</summary>
        public ItemHolder Items { get; set; }
        /// <summary>Extra top speed and thrust from a Turbo (0.35 = +35 %), set by the <see cref="ItemHolder"/>.</summary>
        public float BoostFactor { get; set; }
        /// <summary>Seconds without thrust after a weapon hit (the bike slows down by its own drag, no jolt).</summary>
        public float ThrustCutTimeLeft { get; private set; }

        /// <summary>No thrust for <paramref name="seconds"/> (weapon hits). The bike wobbles visibly meanwhile.</summary>
        public void CutThrust(float seconds) => ThrustCutTimeLeft = Mathf.Max(ThrustCutTimeLeft, seconds);

        Rigidbody rb;
        Vector3 surfaceNormal = Vector3.up;
        Vector3 gravityDir = Vector3.down;
        float visualLean;
        readonly RaycastHit[] hitBuffer = new RaycastHit[8];
        static readonly float[] ProbeSides = { 1f, -1f };
        const float SpeedLimitFade = 5f; // m/s below the honour-lap speed limit where the throttle starts to fade

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            surfaceNormal = transform.up;
            gravityDir = -transform.up;
        }

        TrackGenerator glideTrack;
        float glideMinSpeed;

        /// <summary>
        /// After the finish (slow honour lap, rolling out): the bike no longer falls into jump gaps. Where the road is missing,
        /// it floats along the track's line at hover height, at least <paramref name="minSpeed"/> m/s forward, as if the road
        /// were still there. Null switches it off.
        /// </summary>
        public void GlideOverGaps(TrackGenerator track, float minSpeed)
        {
            glideTrack = track != null && track.HasGaps ? track : null;
            glideMinSpeed = Mathf.Max(0f, minSpeed);
        }

        /// <summary>True while the bike floats over a jump gap (<see cref="GlideOverGaps"/>).</summary>
        public bool Gliding { get; private set; }

        /// <summary>Airborne after the finish: inside a jump gap, hold the bike on an invisible road. False = fly/fall as usual.</summary>
        bool Glide(float dt)
        {
            Gliding = false;
            float t = glideTrack.GetNearestT(rb.position, out _);
            if (!glideTrack.IsGap(t)) return false;
            Gliding = true;
            TimeAirborne = 0f; // no respawn while floating
            TrackFrame f = glideTrack.GetWorldFrame(t);
            surfaceNormal = Vector3.Slerp(surfaceNormal, f.up, 1f - Mathf.Exp(-profile.airAlignSpeed * dt));
            gravityDir = -surfaceNormal;
            Vector3 v = rb.linearVelocity;

            // Height: the same spring as on the road, towards hover height above where the road would be
            float error = Vector3.Dot(f.position + f.up * profile.hoverHeight - rb.position, f.up);
            float upAccel = Mathf.Clamp(error * profile.hoverStiffness - Vector3.Dot(v, f.up) * profile.hoverDamping,
                                        -profile.maxHoverAccel, profile.maxHoverAccel);
            rb.AddForce(f.up * upAccel, ForceMode.Acceleration);

            // Sideways: gently back towards the middle of the (missing) road
            float side = Vector3.Dot(f.position - rb.position, f.right);
            rb.AddForce(f.right * (side * 2f - Vector3.Dot(v, f.right) * 2f), ForceMode.Acceleration);

            // Forward: never stop in mid-air
            float forwardSpeed = Vector3.Dot(v, f.forward);
            if (forwardSpeed < glideMinSpeed) rb.AddForce(f.forward * ((glideMinSpeed - forwardSpeed) * 3f), ForceMode.Acceleration);
            return true;
        }

        /// <summary>
        /// True for another player's bike in an online race (<see cref="RemoteBikeDriver"/>): no physics of its own,
        /// it is only put where the network says (<see cref="SetPuppetPose"/>).
        /// </summary>
        public bool IsPuppet { get; private set; }
        Vector3 puppetVelocity;

        /// <summary>Switches the physics off for good: the bike becomes a puppet moved by <see cref="SetPuppetPose"/>.</summary>
        public void BecomePuppet()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            IsPuppet = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; // the only continuous mode kinematic bodies support
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None; // we place it every frame ourselves
            IsGrounded = true;
            TimeAirborne = 0f;
        }

        /// <summary>Puppet only: puts the bike at the given pose; the velocity drives the engine sound.</summary>
        public void SetPuppetPose(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            transform.SetPositionAndRotation(position, rotation);
            rb.position = position;
            rb.rotation = rotation;
            puppetVelocity = velocity;
            surfaceNormal = rotation * Vector3.up;
        }

        void FixedUpdate()
        {
            if (profile == null || IsPuppet) return;
            float dt = Time.fixedDeltaTime;

            // Start countdown: the bike hovers on its grid slot and waits for "Go"
            bool held = input != null && input.HeldAtStart;
            float steer = input != null && !held ? input.Steer : 0f;
            // No thrust after the finish (Coasting) or during a system failure (energy at 0): the bike rolls out
            if (ThrustCutTimeLeft > 0f) ThrustCutTimeLeft = Mathf.Max(0f, ThrustCutTimeLeft - dt);
            bool powerless = (input != null && input.Coasting) || (Energy != null && Energy.IsFailed) || ThrustCutTimeLeft > 0f;
            float throttle = input != null && !powerless && !held ? input.Throttle : 0f;
            // Honour lap after the finish: the throttle fades out over the last few m/s below the limit (no hard cut)
            if (input != null && input.SpeedLimit > 0f)
                throttle *= Mathf.Clamp01((input.SpeedLimit - rb.linearVelocity.magnitude) / SpeedLimitFade);
            float brake = input != null ? input.Brake : 0f;
            float tuck = input != null ? input.Tuck : 0f;

            Quaternion rot = rb.rotation;
            Vector3 up = rot * Vector3.up;
            Vector3 fwd = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;

            // --- 1. Sample the track ---
            const float originLift = 0.5f; // probe starts a bit higher in case the bike sinks in
            int hitCount = 0;
            float distSum = 0f;
            Vector3 normalSum = Vector3.zero;
            foreach (float side in ProbeSides)
            {
                Vector3 origin = rb.position + fwd * (probeOffset * side) + up * originLift;
                if (Probe(origin, -up, out RaycastHit hit))
                {
                    hitCount++;
                    distSum += hit.distance - originLift;
                    normalSum += hit.normal;
                }
            }
            IsGrounded = hitCount > 0;

            // --- 2. Hover + track gravity ---
            if (IsGrounded)
            {
                TimeAirborne = 0f;
                Vector3 n = (normalSum / hitCount).normalized;
                surfaceNormal = Vector3.Slerp(surfaceNormal, n, 1f - Mathf.Exp(-20f * dt));
                gravityDir = -surfaceNormal;

                float dist = distSum / hitCount;
                float error = profile.hoverHeight - dist;
                float normalVel = Vector3.Dot(rb.linearVelocity, surfaceNormal);
                float hoverAccel = error * profile.hoverStiffness - normalVel * profile.hoverDamping;
                hoverAccel = Mathf.Clamp(hoverAccel, -profile.maxHoverAccel, profile.maxHoverAccel);

                rb.AddForce(surfaceNormal * hoverAccel, ForceMode.Acceleration);
                rb.AddForce(-surfaceNormal * profile.trackGravity, ForceMode.Acceleration);
            }
            else if (glideTrack != null && Glide(dt))
            {
                // carried over a jump gap after the finish (see GlideOverGaps)
            }
            else
            {
                TimeAirborne += dt;
                gravityDir = Vector3.Slerp(gravityDir, Vector3.down, 1f - Mathf.Exp(-profile.airGravityReturn * dt)).normalized;
                surfaceNormal = Vector3.Slerp(surfaceNormal, -gravityDir, 1f - Mathf.Exp(-profile.airAlignSpeed * dt));
                rb.AddForce(gravityDir * profile.airGravity, ForceMode.Acceleration);
            }

            // --- 3. Thrust, drag, brake ---
            Vector3 v = rb.linearVelocity;
            Vector3 planar = Vector3.ProjectOnPlane(v, up);
            float speed = planar.magnitude;
            float boost = 1f + Mathf.Max(0f, BoostFactor); // Turbo: more top speed AND more push, so it kicks in at once
            float maxSpeed = profile.maxSpeed * (1f + profile.tuckSpeedBonus * tuck) * boost;
            float thrust = profile.thrust * boost;
            // Quadratic drag chosen so that thrust and drag are equal at maxSpeed
            float dragCoef = thrust / (maxSpeed * maxSpeed);
            float thrustFactor = IsGrounded ? 1f : profile.airThrustFactor;

            rb.AddForce(fwd * (throttle * thrust * thrustFactor), ForceMode.Acceleration);
            rb.AddForce(-planar * (speed * dragCoef), ForceMode.Acceleration);
            rb.AddForce(-planar * (profile.coastDrag * (1f - throttle)), ForceMode.Acceleration);
            rb.AddForce(-planar * (profile.brakeStrength * brake), ForceMode.Acceleration);
            // After the race: a steady extra deceleration until the bike stands still (never more than it takes to stop)
            if (input != null && input.Coasting && input.StopDeceleration > 0f && speed > 0.01f)
            {
                float decel = Mathf.Min(input.StopDeceleration, speed / dt);
                rb.AddForce(-planar / speed * decel, ForceMode.Acceleration);
            }

            // Held at the start: cancel any sliding along the track (bumps, slopes), so the grid stays tidy
            if (held) rb.AddForce(-planar / dt, ForceMode.Acceleration);

            // --- 4. Lateral grip: reduce sideways motion ---
            float lateral = Vector3.Dot(v, right);
            float grip = IsGrounded ? profile.grip : profile.grip * profile.airGripFactor;
            rb.AddForce(-right * (lateral * grip), ForceMode.Acceleration);

            // --- 5. Align to the track + steer ---
            float speed01 = Mathf.Clamp01(speed / profile.maxSpeed);
            float steerRate = profile.steerRate
                              * Mathf.Lerp(1f, profile.highSpeedSteerFactor, speed01)
                              * (1f + brake * profile.brakeSteerBonus);
            float yawDegrees = steer * steerRate * dt;

            Vector3 targetUp = IsGrounded ? surfaceNormal : -gravityDir;
            float align = IsGrounded ? profile.alignSpeed : profile.airAlignSpeed;
            Quaternion toUp = Quaternion.FromToRotation(up, targetUp) * rot;
            rot = Quaternion.Slerp(rot, toUp, 1f - Mathf.Exp(-align * dt));
            rot *= Quaternion.AngleAxis(yawDegrees, Vector3.up);
            rb.MoveRotation(rot);
        }

        void Update()
        {
            // Purely visual lean of the model - the camera is not affected (comfort!)
            if (visual == null || profile == null) return;
            float target = input != null ? input.Steer : 0f;
            visualLean = Mathf.Lerp(visualLean, target, 1f - Mathf.Exp(-profile.visualLeanSpeed * Time.deltaTime));
            // After a weapon hit only the model wobbles; the camera hangs on the bike body, not on the model
            float wobble = ThrustCutTimeLeft > 0f ? Mathf.Sin(Time.time * 25f) * 10f * Mathf.Clamp01(ThrustCutTimeLeft) : 0f;
            visual.localRotation = Quaternion.Euler(0f, 0f, -visualLean * profile.visualLeanAngle + wobble);
        }

        Collider lastTrackCollider;
        TrackGenerator lastTrack;

        /// <summary>
        /// True for a hit on the glowing side walls of a track. Without this a probe that touches a wall on a steep bank
        /// takes the wall as the floor, the bike turns onto it and rides up over the edge.
        /// </summary>
        bool IsTrackWall(in RaycastHit hit)
        {
            if (!(hit.collider is MeshCollider)) return false;
            if (hit.collider != lastTrackCollider)
            {
                lastTrackCollider = hit.collider;
                lastTrack = hit.collider.GetComponent<TrackGenerator>();
            }
            return lastTrack != null && !lastTrack.IsRoadTriangle(hit.triangleIndex);
        }

        bool Probe(Vector3 origin, Vector3 dir, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(origin, dir, hitBuffer, profile.probeLength + 0.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                // Our own collider, and any other bike: a bike never hovers on top of another one. (In an online race the
                // other players pass through us, but rays still hit them - without this both bikes climbed onto each other.)
                if (hitBuffer[i].rigidbody != null) continue;
                if (IsTrackWall(hitBuffer[i])) continue;     // the side walls are no floor: never hover on them
                if (hitBuffer[i].distance < bestDist)
                {
                    bestDist = hitBuffer[i].distance;
                    best = hitBuffer[i];
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Instantly place the bike at a position (start, respawn).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            rb.position = position;
            rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            surfaceNormal = rotation * Vector3.up;
            gravityDir = -surfaceNormal;
            TimeAirborne = 0f;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 up = transform.up;
            foreach (float side in ProbeSides)
            {
                Vector3 o = transform.position + transform.forward * (probeOffset * side);
                Gizmos.DrawLine(o, o - up * (profile != null ? profile.probeLength : 6f));
            }
        }
    }
}
