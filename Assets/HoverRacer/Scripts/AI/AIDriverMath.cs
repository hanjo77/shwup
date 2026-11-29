using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The maths behind <see cref="AIDriver"/>, kept free of scene objects so it can be tested.
    /// The hoverbike turns with a fixed rate in degrees per second (see <see cref="HoverbikeController"/>),
    /// that rate shrinks at high speed. Everything here is derived from that.
    /// </summary>
    public static class AIDriverMath
    {
        /// <summary>Turn rate (deg/s) at full steering for a given speed - same formula as the bike physics.</summary>
        public static float AvailableSteerRate(float speed, float steerRate, float highSpeedSteerFactor, float maxSpeed)
        {
            float speed01 = maxSpeed > 0f ? Mathf.Clamp01(speed / maxSpeed) : 0f;
            return steerRate * Mathf.Lerp(1f, highSpeedSteerFactor, speed01);
        }

        /// <summary>
        /// "Pure pursuit": steering (-1..1) that bends the path through a target point.
        /// A target at angle alpha and distance L needs the turn rate 2·v·sin(alpha)/L (rad/s).
        /// </summary>
        public static float PursuitSteer(float alphaDegrees, float distance, float speed, float availableRate)
        {
            if (availableRate <= 0f || distance < 0.01f) return 0f;
            float neededRate = 2f * speed * Mathf.Sin(alphaDegrees * Mathf.Deg2Rad) / distance * Mathf.Rad2Deg;
            return Mathf.Clamp(neededRate / availableRate, -1f, 1f);
        }

        /// <summary>
        /// Fastest speed (m/s) for a turn with the given curvature (degrees per metre).
        /// Turning needs speed·curvature deg/s, the bike offers steerRate·lerp(1, h, v/max).
        /// Solving v·k = s·(1 - (1-h)·v/max) for v gives v = s / (k + s·(1-h)/max).
        /// </summary>
        public static float CornerSpeed(float curvatureDegPerMeter, float steerRate, float highSpeedSteerFactor, float maxSpeed)
        {
            if (curvatureDegPerMeter <= 1e-4f) return float.MaxValue;
            float denominator = curvatureDegPerMeter + steerRate * (1f - highSpeedSteerFactor) / Mathf.Max(1f, maxSpeed);
            return steerRate / denominator;
        }

        /// <summary>Highest speed now that still lets us slow to <paramref name="targetSpeed"/> within <paramref name="distance"/> metres.</summary>
        public static float SpeedToBrakeTo(float targetSpeed, float distance, float decel)
        {
            if (targetSpeed == float.MaxValue) return float.MaxValue;
            return Mathf.Sqrt(targetSpeed * targetSpeed + 2f * Mathf.Max(0f, decel) * Mathf.Max(0f, distance));
        }

        /// <summary>
        /// Throttle for a target speed. Thrust and drag are equal at maxSpeed·sqrt(throttle),
        /// so holding a speed needs (target/max)²; the extra term speeds up or eases off.
        /// </summary>
        public static float ThrottleFor(float targetSpeed, float speed, float maxSpeed)
        {
            if (maxSpeed <= 0f) return 0f;
            float hold = targetSpeed / maxSpeed;
            return Mathf.Clamp01(hold * hold + (targetSpeed - speed) * 0.15f);
        }
    }
}
