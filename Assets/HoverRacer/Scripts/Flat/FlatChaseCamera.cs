using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode only: camera behind and above the bike. It follows the bike's body (never the leaning
    /// "Visual" model) and takes the track's up direction, so it rides through loops and tubes with the bike.
    /// Position and rotation are smoothed, so bumps and quick steering don't shake the picture.
    /// </summary>
    public class FlatChaseCamera : MonoBehaviour
    {
        public HoverbikeController bike;

        Camera cam;
        Vector3 smoothedUp = Vector3.up;
        Vector3 smoothedForward = Vector3.forward;
        bool placed;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (bike == null) return;
            FlatProfile p = FlatProfile.Active;
            Transform target = bike.transform;
            float dt = Time.deltaTime;

            if (!placed)
            {
                smoothedUp = target.up;
                smoothedForward = target.forward;
            }
            else
            {
                float r = 1f - Mathf.Exp(-p.rotationStiffness * dt);
                smoothedUp = Vector3.Slerp(smoothedUp, target.up, r).normalized;
                smoothedForward = Vector3.Slerp(smoothedForward, target.forward, r).normalized;
            }
            // Keep forward perpendicular to up
            Vector3 forward = Vector3.ProjectOnPlane(smoothedForward, smoothedUp);
            if (forward.sqrMagnitude < 1e-4f) forward = target.forward;
            forward.Normalize();

            Vector3 desired = target.position - forward * p.chaseDistance + smoothedUp * p.chaseHeight;
            if (!placed || (desired - transform.position).sqrMagnitude > 50f * 50f) // first frame or respawn: jump
            {
                transform.position = desired;
                placed = true;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-p.positionStiffness * dt));
            }

            Vector3 lookAt = target.position + smoothedUp * p.lookHeight + forward * p.lookAhead;
            Vector3 view = lookAt - transform.position;
            if (view.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(view, smoothedUp);

            if (cam != null)
            {
                float speed01 = p.speedFovAtKmh > 0f ? Mathf.Clamp01(bike.SpeedKmh / p.speedFovAtKmh) : 0f;
                cam.fieldOfView = p.baseFov + p.speedFov * speed01;
            }
        }

        /// <summary>Snap behind the bike on the next frame (after a teleport).</summary>
        public void Snap() => placed = false;
    }
}
