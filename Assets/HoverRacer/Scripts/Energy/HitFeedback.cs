using UnityEngine;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// What the player feels when their bike loses energy: both controllers vibrate, the vignette flashes red
    /// and - only if "camera shake" is on in the options - the view shakes briefly.
    /// The shake moves the CameraRig (seat point) a few centimetres, never rotates it, and decays quickly.
    /// Added to the player's bike by the <see cref="RaceManager"/>.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        public BikeEnergy energy;
        public HeadPoseTracker head;
        [Tooltip("Flashes red on hits; found automatically when empty")]
        public SpeedVignette vignette;

        [Tooltip("Damage that gives the full effect (smaller hits give less)")]
        public float fullEffectDamage = 30f;

        [Header("Controller vibration")]
        [Range(0f, 1f)] public float hapticStrength = 0.8f;
        public float hapticDuration = 0.25f;

        [Header("Camera shake (only when switched on in the options)")]
        [Tooltip("Largest offset of the view (m)")]
        public float shakeAmplitude = 0.03f;
        public float shakeDuration = 0.35f;
        [Tooltip("Shake speed (Hz)")]
        public float shakeFrequency = 22f;

        Transform rig;
        Vector3 rigBasePosition;
        bool shaking;
        float shakeTime, shakeStrength;
        bool cameraShake;

        void Start()
        {
            cameraShake = ComfortSettings.CameraShake; // read once per race (PlayerPrefs is not free)
            if (vignette == null) vignette = FindFirstObjectByType<SpeedVignette>();
            if (head != null) rig = head.transform.parent;
            if (energy != null)
            {
                energy.Damaged += OnDamaged;
                energy.Blocked += OnBlocked;
            }
        }

        // The shield took the hit: only a short, light buzz
        void OnBlocked(float amount, Vector3 point)
        {
            Pulse(XRNode.LeftHand, 0f);
            Pulse(XRNode.RightHand, 0f);
        }

        void OnDestroy()
        {
            if (energy == null) return;
            energy.Damaged -= OnDamaged;
            energy.Blocked -= OnBlocked;
        }

        void OnDamaged(float amount, Vector3 point)
        {
            float k = Mathf.Clamp01(amount / Mathf.Max(1f, fullEffectDamage));
            Pulse(XRNode.LeftHand, k);
            Pulse(XRNode.RightHand, k);
            if (vignette != null) vignette.Flash(k);
            if (cameraShake && rig != null)
            {
                shakeTime = shakeDuration;
                shakeStrength = Mathf.Max(shakeStrength * (shakeTime / shakeDuration), k);
            }
        }

        void Pulse(XRNode node, float k)
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid) device.SendHapticImpulse(0, hapticStrength * Mathf.Lerp(0.4f, 1f, k), hapticDuration);
        }

        void LateUpdate()
        {
            if (rig == null) return;
            if (shakeTime <= 0f)
            {
                if (shaking) { rig.localPosition = rigBasePosition; shaking = false; shakeStrength = 0f; }
                return;
            }
            if (!shaking) { rigBasePosition = rig.localPosition; shaking = true; }

            shakeTime -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeTime / shakeDuration);
            float a = shakeAmplitude * shakeStrength * fade * fade;
            // Perlin noise = smooth random movement instead of jumping from frame to frame
            float t = Time.time * shakeFrequency;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * a);
            rig.localPosition = rigBasePosition + offset;
        }

        void OnDisable()
        {
            if (shaking && rig != null) rig.localPosition = rigBasePosition;
            shaking = false;
            shakeTime = 0f;
        }
    }
}
