using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Pure maths of the flat steering modes (EditMode tests in Tests/Editor/FlatSteeringTests).
    /// </summary>
    public static class FlatSteeringMath
    {
        /// <summary>
        /// "Steering wheel" angle of the phone in degrees (positive = turned clockwise = steer right),
        /// from the gravity reading (gravity sensor or accelerometer). Unity reports both in the device's natural (portrait) axes
        /// - x to the right, y to the top of the device - and it points along gravity, so a phone held upright
        /// in portrait reads (0, -1, 0). We first turn it into screen axes, then take the angle of "down".
        /// Returns NaN when the phone lies almost flat (no usable steering angle).
        /// </summary>
        public static float TiltAngle(Vector3 acceleration, ScreenOrientation orientation)
        {
            float x, y; // gravity in screen axes: x = screen right, y = screen up
            switch (orientation)
            {
                case ScreenOrientation.LandscapeLeft:   // top of the device points left
                    x = -acceleration.y; y = acceleration.x; break;
                case ScreenOrientation.LandscapeRight:  // top of the device points right
                    x = acceleration.y; y = -acceleration.x; break;
                case ScreenOrientation.PortraitUpsideDown:
                    x = -acceleration.x; y = -acceleration.y; break;
                default:
                    x = acceleration.x; y = acceleration.y; break;
            }
            if (x * x + y * y < 0.15f * 0.15f) return float.NaN;
            // Upright: gravity points down the screen (0, -1) -> 0 degrees. Turned right: gravity swings to the right.
            return Mathf.Atan2(x, -y) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Sideways head tilt in degrees (positive = towards the player's right shoulder), from the face's
        /// up direction expressed in the AR camera's axes (x = screen right, y = screen up).
        /// </summary>
        public static float HeadRoll(Vector3 faceUpInCamera)
        {
            if (faceUpInCamera.x * faceUpInCamera.x + faceUpInCamera.y * faceUpInCamera.y < 1e-4f) return 0f;
            return Mathf.Atan2(faceUpInCamera.x, faceUpInCamera.y) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Angle to steering -1..1: relative to the calibrated <paramref name="zero"/>, full lock at
        /// <paramref name="fullAngle"/>, nothing inside the dead zone (fraction of full lock), then a response curve.
        /// </summary>
        public static float Steer(float angle, float zero, float fullAngle, float deadzone, float exponent, bool invert)
        {
            if (float.IsNaN(angle)) return 0f;
            float n = Mathf.Clamp(Mathf.DeltaAngle(zero, angle) / Mathf.Max(1f, fullAngle), -1f, 1f);
            float a = Mathf.Abs(n);
            if (a <= deadzone) return 0f;
            float shaped = Mathf.Pow(Mathf.Clamp01((a - deadzone) / Mathf.Max(1e-3f, 1f - deadzone)), Mathf.Max(0.1f, exponent));
            float s = Mathf.Sign(n) * shaped;
            return invert ? -s : s;
        }

        /// <summary>
        /// Virtual stick: sideways finger offset from the stick centre (canvas units) to steering -1..1.
        /// Full lock at <paramref name="radius"/>, nothing inside the dead zone (fraction of the radius), then the response curve.
        /// </summary>
        public static float StickSteer(float offsetX, float radius, float deadzone, float exponent)
        {
            float n = Mathf.Clamp(offsetX / Mathf.Max(1f, radius), -1f, 1f);
            float a = Mathf.Abs(n);
            if (a <= deadzone) return 0f;
            float shaped = Mathf.Pow(Mathf.Clamp01((a - deadzone) / Mathf.Max(1e-3f, 1f - deadzone)), Mathf.Max(0.1f, exponent));
            return Mathf.Sign(n) * shaped;
        }
    }
}
