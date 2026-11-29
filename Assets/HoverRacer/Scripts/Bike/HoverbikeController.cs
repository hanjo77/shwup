using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Fahrphysik des Hoverbikes:
    /// 1. Zwei Sonden (vorne/hinten) tasten die Strecke per Raycast ab.
    /// 2. Ein Feder-Dämpfer-System hält die Schwebehöhe.
    /// 3. Die Schwerkraft zeigt immer zur Strecke (Röhren, Steilkurven, Loopings).
    /// 4. Schub, Luftwiderstand, Seitenhaftung (Grip) und Lenkung um die Hochachse.
    /// Die Rotation wird direkt gesetzt (FreezeRotation), damit Kollisionen das Bike nicht verdrehen.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HoverbikeController : MonoBehaviour
    {
        public HoverbikeProfile profile;
        public BikeInput input;
        [Tooltip("Optisches Modell, das sich in Kurven neigt (ohne Collider)")]
        public Transform visual;
        [Tooltip("Abstand der vorderen/hinteren Sonde von der Mitte (m)")]
        public float probeOffset = 0.9f;

        public float Speed => rb != null ? rb.linearVelocity.magnitude : 0f;
        public float SpeedKmh => Speed * 3.6f;
        public bool IsGrounded { get; private set; }
        public float TimeAirborne { get; private set; }
        public Vector3 SurfaceNormal => surfaceNormal;
        public HoverbikeProfile Profile => profile;

        Rigidbody rb;
        Vector3 surfaceNormal = Vector3.up;
        Vector3 gravityDir = Vector3.down;
        float visualLean;
        readonly RaycastHit[] hitBuffer = new RaycastHit[8];
        static readonly float[] ProbeSides = { 1f, -1f };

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

        void FixedUpdate()
        {
            if (profile == null) return;
            float dt = Time.fixedDeltaTime;

            float steer = input != null ? input.Steer : 0f;
            float throttle = input != null ? input.Throttle : 0f;
            float brake = input != null ? input.Brake : 0f;
            float tuck = input != null ? input.Tuck : 0f;

            Quaternion rot = rb.rotation;
            Vector3 up = rot * Vector3.up;
            Vector3 fwd = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;

            // --- 1. Strecke abtasten ---
            const float originLift = 0.5f; // Sonde startet etwas höher, falls das Bike einsinkt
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

            // --- 2. Schweben + Streckenschwerkraft ---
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
            else
            {
                TimeAirborne += dt;
                gravityDir = Vector3.Slerp(gravityDir, Vector3.down, 1f - Mathf.Exp(-profile.airGravityReturn * dt)).normalized;
                surfaceNormal = Vector3.Slerp(surfaceNormal, -gravityDir, 1f - Mathf.Exp(-profile.airAlignSpeed * dt));
                rb.AddForce(gravityDir * profile.airGravity, ForceMode.Acceleration);
            }

            // --- 3. Antrieb, Luftwiderstand, Bremse ---
            Vector3 v = rb.linearVelocity;
            Vector3 planar = Vector3.ProjectOnPlane(v, up);
            float speed = planar.magnitude;
            float maxSpeed = profile.maxSpeed * (1f + profile.tuckSpeedBonus * tuck);
            // Quadratischer Widerstand so gewählt, dass Schub und Widerstand bei maxSpeed gleich gross sind
            float dragCoef = profile.thrust / (maxSpeed * maxSpeed);
            float thrustFactor = IsGrounded ? 1f : profile.airThrustFactor;

            rb.AddForce(fwd * (throttle * profile.thrust * thrustFactor), ForceMode.Acceleration);
            rb.AddForce(-planar * (speed * dragCoef), ForceMode.Acceleration);
            rb.AddForce(-planar * (profile.coastDrag * (1f - throttle)), ForceMode.Acceleration);
            rb.AddForce(-planar * (profile.brakeStrength * brake), ForceMode.Acceleration);

            // --- 4. Seitenhaftung (Grip): Seitwärtsbewegung abbauen ---
            float lateral = Vector3.Dot(v, right);
            float grip = IsGrounded ? profile.grip : profile.grip * profile.airGripFactor;
            rb.AddForce(-right * (lateral * grip), ForceMode.Acceleration);

            // --- 5. Ausrichten an der Strecke + Lenken ---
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
            // Rein optische Schräglage des Modells - die Kamera bleibt davon unberührt (Komfort!)
            if (visual == null || profile == null) return;
            float target = input != null ? input.Steer : 0f;
            visualLean = Mathf.Lerp(visualLean, target, 1f - Mathf.Exp(-profile.visualLeanSpeed * Time.deltaTime));
            visual.localRotation = Quaternion.Euler(0f, 0f, -visualLean * profile.visualLeanAngle);
        }

        bool Probe(Vector3 origin, Vector3 dir, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(origin, dir, hitBuffer, profile.probeLength + 0.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                if (hitBuffer[i].rigidbody == rb) continue; // eigenen Collider ignorieren
                if (hitBuffer[i].distance < bestDist)
                {
                    bestDist = hitBuffer[i].distance;
                    best = hitBuffer[i];
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Bike sofort an eine Position setzen (Start, Respawn).</summary>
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
