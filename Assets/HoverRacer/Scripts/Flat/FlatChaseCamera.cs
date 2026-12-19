using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode only: camera behind and above the bike. It follows the bike's body (never the leaning
    /// "Visual" model) and takes the track's up direction, so it rides through loops and tubes with the bike.
    /// Position and rotation are smoothed, so bumps and quick steering don't shake the picture.
    /// In portrait it sits higher and further back with a wider view (FlatProfile "portrait" values);
    /// when the phone turns, the camera glides to the new framing with its normal smoothing.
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

            // Portrait (phone turned upright) gets its own framing; both are blended for in-between shapes (tablets)
            float pb = FlatScreen.PortraitBlend(cam != null ? cam.aspect : FlatScreen.Aspect);
            float chaseDistance = Mathf.Lerp(p.chaseDistance, p.portraitChaseDistance, pb);
            float chaseHeight = Mathf.Lerp(p.chaseHeight, p.portraitChaseHeight, pb);
            float lookHeight = Mathf.Lerp(p.lookHeight, p.portraitLookHeight, pb);
            float lookAhead = Mathf.Lerp(p.lookAhead, p.portraitLookAhead, pb);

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

            Vector3 desired = target.position - forward * chaseDistance + smoothedUp * chaseHeight;
            if (!placed || (desired - transform.position).sqrMagnitude > 50f * 50f) // first frame or respawn: jump
            {
                transform.position = desired;
                placed = true;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-p.positionStiffness * dt));
            }

            Vector3 lookAt = target.position + smoothedUp * lookHeight + forward * lookAhead;
            Vector3 view = lookAt - transform.position;
            if (view.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(view, smoothedUp);
            // Slope look (Race Profile): tilt up where the road ahead bends up, e.g. into a loop (+ = up, so turn against the right axis)
            float slopePitch = SlopeLook.ChasePitch;
            if (Mathf.Abs(slopePitch) > 0.01f) transform.rotation = Quaternion.AngleAxis(-slopePitch, transform.right) * transform.rotation;

            if (cam != null)
            {
                float speed01 = p.speedFovAtKmh > 0f ? Mathf.Clamp01(bike.SpeedKmh / p.speedFovAtKmh) : 0f;
                cam.fieldOfView = Mathf.Lerp(p.baseFov, p.portraitFov, pb) + Mathf.Lerp(p.speedFov, p.portraitSpeedFov, pb) * speed01
                                  + SlopeLook.ChaseExtraFov;
            }
        }

        /// <summary>Snap behind the bike on the next frame (after a teleport).</summary>
        public void Snap() => placed = false;
    }
}
