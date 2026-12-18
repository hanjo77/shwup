using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace HoverRacer
{
    /// <summary>
    /// Shared "turntable" behaviour of the menu models (<see cref="TrackHologram"/>, bike <see cref="Turntable"/>):
    /// a slow automatic spin, and the player can turn it by hand (sideways drag) and tip it over its sideways axis
    /// (up/down drag): finger or mouse drag (<see cref="DesktopMenuPointer"/>) or the VR laser with trigger/grip held
    /// (<see cref="MenuPointer"/>). A flick keeps it turning; it then slows down and, after a short pause,
    /// goes back to the slow automatic spin.
    /// </summary>
    public abstract class MenuSpinner : MonoBehaviour
    {
        [Header("Motion")]
        [Tooltip("Turning speed (degrees per second)")]
        [FormerlySerializedAs("degreesPerSecond")] // old Turntable field
        public float spinSpeed = 12f;
        [Tooltip("Tilt towards the viewer (degrees), so you look onto the model from above")]
        [Range(0f, 80f)] public float tilt = 30f;

        [Header("Turning by hand")]
        [Tooltip("Players can grab and turn the model (finger, mouse, VR laser)")]
        public bool draggable = true;
        [Tooltip("Grab area around the model, as a share of its size (1 = a ball as big as the model)")]
        [Range(0.5f, 2f)] public float grabArea = 1.15f;
        [Tooltip("Turn per drag: 1 = the point you grabbed follows the finger/laser like on a real turntable")]
        [Range(0.2f, 4f)] public float dragGain = 1f;
        [Tooltip("Fastest flick after letting go (degrees per second). Kept low for VR comfort")]
        public float maxFlickSpeed = 360f;
        [Tooltip("How quickly a flick slows down (s, larger = longer)")]
        [Range(0.05f, 3f)] public float flickDamping = 0.6f;
        [Tooltip("Seconds after letting go before the slow automatic spin starts again")]
        [Min(0f)] public float resumeDelay = 2.5f;
        [Tooltip("Up/down drag tips the model over its sideways axis (x): the tilt may go from this...")]
        [Range(-90f, 90f)] public float minTilt = -30f;
        [Tooltip("...to this (90 = seen straight from above)")]
        [Range(-90f, 90f)] public float maxTilt = 90f;
        [Tooltip("Seconds the tilt needs to drift back to 'Tilt' after letting go (after Resume Delay). 0 = stays where the player left it")]
        [Min(0f)] public float tiltReturnTime = 0f;

        /// <summary>Turn around the model's own up axis (degrees), automatic spin plus what the player turned.</summary>
        protected float spin;

        static readonly List<MenuSpinner> active = new List<MenuSpinner>();
        object dragOwner;
        float grabDistance;
        Vector3 lastGrabPoint;
        float spinVelocity, releaseTime = -100f;
        float tiltOffset; // added to 'tilt' by up/down drags

        /// <summary>Tilt towards the viewer right now: the Inspector value plus what the player dragged.</summary>
        public float CurrentTilt => Mathf.Clamp(tilt + tiltOffset, Mathf.Min(minTilt, tilt), Mathf.Max(maxTilt, tilt));

        /// <summary>True while a pointer holds the model.</summary>
        public bool Dragging => dragOwner != null;

        /// <summary>Centre of the model in the world (the grab ball sits here).</summary>
        protected abstract Vector3 GrabCentre { get; }

        /// <summary>Half the model's longest side in world metres (follows the stage scaling on phones).</summary>
        protected abstract float ModelRadius { get; }

        /// <summary>The viewer's "right" at the model: sideways drags along it turn the model, it is also the tip axis.</summary>
        protected abstract Vector3 ViewRight { get; }

        /// <summary>True while there is something to grab.</summary>
        protected virtual bool Grabbable => draggable && isActiveAndEnabled;

        float GrabRadius => Mathf.Max(0.01f, ModelRadius * grabArea);

        protected virtual void Awake() => spinVelocity = spinSpeed;

        protected virtual void OnEnable() { if (!active.Contains(this)) active.Add(this); }

        protected virtual void OnDisable()
        {
            active.Remove(this);
            dragOwner = null;
        }

        /// <summary>
        /// Tries to grab a shown menu model with this ray (nearest one wins). <paramref name="distance"/> is
        /// where the ray holds it, for the VR laser length. Call <see cref="Drag"/> every frame while held.
        /// </summary>
        public static MenuSpinner TryGrab(Ray ray, object owner, out float distance)
        {
            MenuSpinner best = null;
            distance = float.MaxValue;
            foreach (MenuSpinner s in active)
            {
                if (!s.Grabbable || s.Dragging) continue;
                if (RaySphere(ray, s.GrabCentre, s.GrabRadius, out float d) && d < distance)
                {
                    best = s;
                    distance = d;
                }
            }
            if (best == null) return null;
            // Hold the ray at the depth of the model's centre: sideways moves there turn it like a turntable
            best.dragOwner = owner;
            best.grabDistance = Mathf.Max(0.05f, Vector3.Dot(best.GrabCentre - ray.origin, ray.direction.normalized));
            best.lastGrabPoint = ray.origin + ray.direction.normalized * best.grabDistance;
            best.spinVelocity = 0f;
            distance = best.grabDistance;
            return best;
        }

        /// <summary>Turns the held model with the new pointer ray. Returns the laser length.</summary>
        public float Drag(object owner, Ray ray)
        {
            if (owner != dragOwner) return grabDistance;
            if (!Grabbable) { Release(owner); return grabDistance; } // menu page changed or model hidden
            Vector3 point = ray.origin + ray.direction.normalized * grabDistance;
            // Sideways move along the viewer's right axis turns it, an up/down move tips it over that axis
            // like a trackball (up = near side rises, less seen from above)
            float sideways = Vector3.Dot(point - lastGrabPoint, ViewRight);
            float upwards = Vector3.Dot(point - lastGrabPoint, Vector3.up);
            lastGrabPoint = point;
            float radius = ModelRadius;
            float degrees = DragDegrees(sideways, radius, dragGain);
            spin += degrees;
            tiltOffset = Mathf.Clamp(tilt + tiltOffset + DragDegrees(upwards, radius, dragGain),
                                     Mathf.Min(minTilt, tilt), Mathf.Max(maxTilt, tilt)) - tilt;
            // Smoothed speed, for the flick when letting go
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            spinVelocity = Mathf.Lerp(spinVelocity, degrees / dt, 0.5f);
            return grabDistance;
        }

        /// <summary>Lets go of the model; it keeps the flick speed and slows down.</summary>
        public void Release(object owner)
        {
            if (owner != dragOwner) return;
            dragOwner = null;
            spinVelocity = Mathf.Clamp(spinVelocity, -maxFlickSpeed, maxFlickSpeed);
            releaseTime = Time.unscaledTime;
        }

        /// <summary>Call every frame: after a flick slow down, wait a moment, then back to the slow automatic spin.</summary>
        protected void UpdateSpin()
        {
            if (Dragging) return;
            bool resumed = Time.unscaledTime - releaseTime >= resumeDelay;
            float goal = resumed ? spinSpeed : 0f;
            spinVelocity = Mathf.Lerp(spinVelocity, goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime / flickDamping));
            spin += spinVelocity * Time.unscaledDeltaTime;
            if (tiltReturnTime > 0f && resumed)
                tiltOffset = Mathf.Lerp(tiltOffset, 0f, 1f - Mathf.Exp(-Time.unscaledDeltaTime / tiltReturnTime));
        }

        /// <summary>
        /// Degrees to turn for a sideways move of the grabbed point: the near rim of a turntable with this
        /// radius follows the move. Moving right turns the near side to the right (negative yaw in Unity).
        /// </summary>
        public static float DragDegrees(float sideways, float radius, float gain)
        {
            if (radius <= 0f) return 0f;
            return -sideways / radius * Mathf.Rad2Deg * gain;
        }

        /// <summary>Ray against a ball: true and the distance to the first touch if they meet in front of the ray.</summary>
        public static bool RaySphere(Ray ray, Vector3 centre, float radius, out float distance)
        {
            Vector3 dir = ray.direction.normalized;
            Vector3 toCentre = centre - ray.origin;
            float along = Vector3.Dot(toCentre, dir);
            float missSqr = toCentre.sqrMagnitude - along * along;
            distance = 0f;
            if (missSqr > radius * radius) return false;
            float half = Mathf.Sqrt(radius * radius - missSqr);
            distance = along - half;
            if (distance < 0f) distance = along + half; // ray starts inside the ball
            return distance >= 0f;
        }
    }
}
