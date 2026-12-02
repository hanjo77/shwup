using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// All handling values of a hoverbike in one place. Physics and visuals are separate:
    /// a new bike design = new model + (optionally) a new profile.
    /// Tip: change values in Play mode - ScriptableObjects keep the change!
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Hoverbike Profile", fileName = "NewHoverbikeProfile")]
    public class HoverbikeProfile : ScriptableObject
    {
        [Header("Hover")]
        [Tooltip("Target hover height above the track (m)")]
        public float hoverHeight = 1.1f;
        [Tooltip("Spring stiffness: how strongly the height is corrected")]
        public float hoverStiffness = 120f;
        [Tooltip("Damping: prevents bouncing (critically damped approx. 2*sqrt(stiffness))")]
        public float hoverDamping = 16f;
        [Tooltip("Limit for the hover acceleration (m/s²)")]
        public float maxHoverAccel = 150f;
        [Tooltip("How far the probes search downwards (m)")]
        public float probeLength = 6f;
        [Tooltip("'Magnetic' pull towards the track - keeps you in tubes and loops")]
        public float trackGravity = 25f;
        [Tooltip("How quickly the bike aligns with the track tilt")]
        public float alignSpeed = 10f;

        [Header("Airborne")]
        public float airGravity = 25f;
        [Tooltip("How quickly gravity turns back to world 'down' while airborne")]
        public float airGravityReturn = 0.6f;
        public float airAlignSpeed = 1.5f;
        [Range(0f, 1f)] public float airThrustFactor = 0.3f;
        [Range(0f, 1f)] public float airGripFactor = 0.2f;

        [Header("Propulsion")]
        [Tooltip("Top speed in m/s (x 3.6 = km/h)")]
        public float maxSpeed = 75f;
        [Tooltip("Thrust acceleration (m/s²)")]
        public float thrust = 28f;
        [Tooltip("Rolling drag without throttle")]
        public float coastDrag = 0.15f;
        [Tooltip("Brake strength")]
        public float brakeStrength = 1.2f;
        [Tooltip("Extra top speed when tucking (leaning forward), 0.08 = +8%")]
        public float tuckSpeedBonus = 0.08f;

        [Header("Steering")]
        [Tooltip("Turn rate in degrees/s at full lean")]
        public float steerRate = 85f;
        [Tooltip("Steering factor at top speed (smaller = calmer at high speed)")]
        [Range(0.1f, 1f)] public float highSpeedSteerFactor = 0.55f;
        [Tooltip("Brake + steer = tighter turn (airbrake feel)")]
        public float brakeSteerBonus = 0.4f;
        [Tooltip("Side grip: high = on rails, low = drifty")]
        public float grip = 6f;

        [Header("Energy")]
        [Tooltip("Energy when full. Collisions cost energy; at 0 the bike has a short system failure")]
        public float maxEnergy = 100f;
        [Tooltip("Impacts slower than this (m/s, into the wall) cost nothing - light scrapes are free")]
        public float minImpactSpeed = 4f;
        [Tooltip("Energy lost per m/s of impact speed above the minimum (head-on at 40 m/s with 1.5 = 54)")]
        public float damagePerImpactSpeed = 1.5f;
        [Tooltip("Factor for bumps with other bikes (0 = bumping is free)")]
        [Range(0f, 2f)] public float bikeCollisionDamageFactor = 0.5f;
        [Tooltip("Ignore hits on the floor or ceiling (e.g. hard landings after a jump)")]
        public bool ignoreFloorImpacts = true;

        [Header("Visuals")]
        [Tooltip("Maximum visible lean of the bike model (degrees)")]
        public float visualLeanAngle = 28f;
        public float visualLeanSpeed = 6f;
    }
}
