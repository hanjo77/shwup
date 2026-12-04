using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    public class FlatSteeringTests
    {
        static Vector3 PortraitGravityTurned(float degreesClockwise)
        {
            // Gravity in screen axes after turning the phone clockwise: swings towards screen right
            float r = degreesClockwise * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), -Mathf.Cos(r), 0f);
        }

        [Test]
        public void TiltAngle_PortraitUprightIsZero()
        {
            Assert.AreEqual(0f, FlatSteeringMath.TiltAngle(new Vector3(0f, -1f, 0f), ScreenOrientation.Portrait), 0.01f);
        }

        [Test]
        public void TiltAngle_PortraitTurnedRightIsPositive()
        {
            Assert.AreEqual(20f, FlatSteeringMath.TiltAngle(PortraitGravityTurned(20f), ScreenOrientation.Portrait), 0.01f);
        }

        [Test]
        public void TiltAngle_LandscapeLeftUprightIsZero()
        {
            // Top of the device points left, so gravity runs along the device's -x
            Assert.AreEqual(0f, FlatSteeringMath.TiltAngle(new Vector3(-1f, 0f, 0f), ScreenOrientation.LandscapeLeft), 0.01f);
        }

        [Test]
        public void TiltAngle_LandscapeLeftTurnedRightIsPositive()
        {
            // Screen gravity (sin, -cos) -> device axes for landscape left: device x = screen y, device y = -screen x
            float r = 15f * Mathf.Deg2Rad;
            var device = new Vector3(-Mathf.Cos(r), -Mathf.Sin(r), 0f);
            Assert.AreEqual(15f, FlatSteeringMath.TiltAngle(device, ScreenOrientation.LandscapeLeft), 0.01f);
        }

        [Test]
        public void TiltAngle_LandscapeRightTurnedRightIsPositive()
        {
            // Landscape right: device x = -screen y, device y = screen x
            float r = 15f * Mathf.Deg2Rad;
            var device = new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f);
            Assert.AreEqual(15f, FlatSteeringMath.TiltAngle(device, ScreenOrientation.LandscapeRight), 0.01f);
        }

        [Test]
        public void TiltAngle_FlatOnTableIsNaN()
        {
            Assert.IsTrue(float.IsNaN(FlatSteeringMath.TiltAngle(new Vector3(0f, 0f, -1f), ScreenOrientation.LandscapeLeft)));
        }

        [Test]
        public void HeadRoll_TiltedTowardsRightShoulderIsPositive()
        {
            Assert.AreEqual(0f, FlatSteeringMath.HeadRoll(Vector3.up), 0.01f);
            Assert.Greater(FlatSteeringMath.HeadRoll(new Vector3(0.3f, 0.95f, 0f)), 0f);
        }

        [Test]
        public void Steer_DeadzoneAndFullLock()
        {
            Assert.AreEqual(0f, FlatSteeringMath.Steer(2f, 0f, 30f, 0.1f, 1f, false));
            Assert.AreEqual(1f, FlatSteeringMath.Steer(45f, 0f, 30f, 0.1f, 1f, false), 1e-4f);
            Assert.AreEqual(-1f, FlatSteeringMath.Steer(-45f, 0f, 30f, 0.1f, 1f, false), 1e-4f);
            Assert.AreEqual(-1f, FlatSteeringMath.Steer(45f, 0f, 30f, 0.1f, 1f, true), 1e-4f);
        }

        [Test]
        public void Steer_IsRelativeToCalibration()
        {
            Assert.AreEqual(0f, FlatSteeringMath.Steer(10f, 10f, 30f, 0.05f, 1f, false));
            Assert.Greater(FlatSteeringMath.Steer(25f, 10f, 30f, 0.05f, 1f, false), 0f);
            // Across the +-180 wrap
            Assert.Greater(FlatSteeringMath.Steer(-175f, 175f, 30f, 0.05f, 1f, false), 0f);
        }

        [Test]
        public void Steer_NaNGivesZero()
        {
            Assert.AreEqual(0f, FlatSteeringMath.Steer(float.NaN, 0f, 30f, 0.1f, 1f, false));
        }

        [Test]
        public void StickSteer_DeadZoneFullLockAndSign()
        {
            Assert.AreEqual(0f, FlatSteeringMath.StickSteer(10f, 100f, 0.1f, 1f));
            Assert.AreEqual(1f, FlatSteeringMath.StickSteer(100f, 100f, 0.1f, 1f), 1e-4f);
            Assert.AreEqual(1f, FlatSteeringMath.StickSteer(250f, 100f, 0.1f, 1f), 1e-4f); // beyond the rim stays full lock
            Assert.AreEqual(-0.5f, FlatSteeringMath.StickSteer(-55f, 100f, 0.1f, 1f), 1e-4f);
        }
    }
}
