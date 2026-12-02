using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoverRacer
{
    /// <summary>
    /// Comfort option: darkens the edge of the view at high speed and in turns.
    /// Less motion in peripheral vision = much less nausea in VR.
    /// Can be disabled in the Inspector (for players with "VR legs").
    /// </summary>
    public class SpeedVignette : MonoBehaviour
    {
        public Volume volume;
        public HoverbikeController bike;
        public BikeInput input;

        [Range(0f, 1f)] public float baseIntensity = 0.15f;
        [Range(0f, 1f)] public float maxIntensity = 0.45f;
        [Tooltip("Fraction of top speed from which the vignette starts to grow")]
        [Range(0f, 1f)] public float startSpeedFraction = 0.5f;
        [Tooltip("Extra effect in turns")]
        [Range(0f, 1f)] public float turnContribution = 0.6f;
        public float responsiveness = 4f;

        [Header("Hit flash")]
        [Tooltip("Colour of the edge when the bike loses energy")]
        public Color flashColor = new Color(1f, 0.05f, 0.1f);
        [Tooltip("Extra vignette intensity of a full hit")]
        [Range(0f, 0.5f)] public float flashIntensity = 0.25f;
        [Tooltip("How quickly the flash fades (higher = shorter)")]
        public float flashFade = 5f;

        Vignette vignette;
        Color baseColor = Color.black;
        float speedIntensity;
        float flash;

        void Start()
        {
            if (volume != null && volume.profile.TryGet(out vignette))
            {
                vignette.intensity.overrideState = true;
                vignette.color.overrideState = true;
                baseColor = vignette.color.value;
                speedIntensity = baseIntensity;
            }
        }

        /// <summary>Briefly tints the edge of the view red (0..1 = strength), e.g. when the bike is hit.</summary>
        public void Flash(float strength) => flash = Mathf.Max(flash, Mathf.Clamp01(strength));

        void Update()
        {
            if (vignette == null || bike == null || bike.Profile == null) return;

            float speed01 = Mathf.InverseLerp(startSpeedFraction, 1f, bike.Speed / bike.Profile.maxSpeed);
            float turn = input != null ? Mathf.Abs(input.Steer) * Mathf.Clamp01(bike.Speed / bike.Profile.maxSpeed) : 0f;
            float amount = Mathf.Clamp01(Mathf.Max(speed01 * 0.7f, turn * turnContribution) + speed01 * turn * 0.3f);

            float target = Mathf.Lerp(baseIntensity, maxIntensity, amount);
            speedIntensity = Mathf.Lerp(speedIntensity, target, 1f - Mathf.Exp(-responsiveness * Time.deltaTime));

            // The hit flash sits on top of the speed effect and fades on its own
            flash *= Mathf.Exp(-flashFade * Time.deltaTime);
            vignette.intensity.value = Mathf.Clamp01(speedIntensity + flash * flashIntensity);
            vignette.color.value = Color.Lerp(baseColor, flashColor, flash);
        }

        void OnDisable()
        {
            if (vignette == null) return;
            vignette.intensity.value = baseIntensity;
            vignette.color.value = baseColor;
            flash = 0f;
        }
    }
}
