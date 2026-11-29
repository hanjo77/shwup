using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HoverRacer
{
    /// <summary>
    /// Komfort-Option: Dunkelt den Sichtrand bei hohem Tempo und in Kurven ab.
    /// Weniger Bewegung im peripheren Sehen = deutlich weniger Übelkeit in VR.
    /// Im Inspector deaktivierbar (für Spieler mit "VR-Beinen").
    /// </summary>
    public class SpeedVignette : MonoBehaviour
    {
        public Volume volume;
        public HoverbikeController bike;
        public BikeInput input;

        [Range(0f, 1f)] public float baseIntensity = 0.15f;
        [Range(0f, 1f)] public float maxIntensity = 0.45f;
        [Tooltip("Ab welchem Anteil der Höchstgeschwindigkeit die Vignette wächst")]
        [Range(0f, 1f)] public float startSpeedFraction = 0.5f;
        [Tooltip("Zusätzlicher Effekt in Kurven")]
        [Range(0f, 1f)] public float turnContribution = 0.6f;
        public float responsiveness = 4f;

        Vignette vignette;

        void Start()
        {
            if (volume != null && volume.profile.TryGet(out vignette))
                vignette.intensity.overrideState = true;
        }

        void Update()
        {
            if (vignette == null || bike == null || bike.Profile == null) return;

            float speed01 = Mathf.InverseLerp(startSpeedFraction, 1f, bike.Speed / bike.Profile.maxSpeed);
            float turn = input != null ? Mathf.Abs(input.Steer) * Mathf.Clamp01(bike.Speed / bike.Profile.maxSpeed) : 0f;
            float amount = Mathf.Clamp01(Mathf.Max(speed01 * 0.7f, turn * turnContribution) + speed01 * turn * 0.3f);

            float target = Mathf.Lerp(baseIntensity, maxIntensity, amount);
            vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, target, 1f - Mathf.Exp(-responsiveness * Time.deltaTime));
        }

        void OnDisable()
        {
            if (vignette != null) vignette.intensity.value = baseIntensity;
        }
    }
}
