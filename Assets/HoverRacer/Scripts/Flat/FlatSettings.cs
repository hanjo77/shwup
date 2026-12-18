using UnityEngine;

namespace HoverRacer
{
    /// <summary>How the player steers in flat (phone) mode.</summary>
    public enum FlatSteering
    {
        /// <summary>Virtual analog stick on the screen.</summary>
        Touch,
        /// <summary>Turn the phone like a steering wheel (gravity sensor).</summary>
        Tilt,
        /// <summary>Tilt your head in front of the selfie camera (face tracking).</summary>
        Head
    }

    /// <summary>Where the camera sits in flat mode.</summary>
    public enum FlatCameraView
    {
        /// <summary>Behind and above the bike.</summary>
        Chase,
        /// <summary>In the rider's eyes, like in VR.</summary>
        Cockpit
    }

    /// <summary>
    /// Player choices for flat mode, changed in the options (main menu or pause menu, see <see cref="OptionsMenu"/>) and stored in PlayerPrefs
    /// (like <see cref="CadenceSettings"/>): steering mode, sensitivity, dead zone, calibration, camera view.
    /// </summary>
    public static class FlatSettings
    {
        const string Prefix = "HoverRacer.Flat.";

        public const int MinFullAngle = 10, MaxFullAngle = 60, AngleStep = 5;
        /// <summary>Head steering goes lower and finer: a head tilts much less than a phone turns.</summary>
        public const int MinHeadFullAngle = 4, HeadAngleStep = 2;
        public const int MaxDeadzonePercent = 40, DeadzoneStep = 2;

        public static FlatSteering Steering
        {
            get
            {
                var mode = (FlatSteering)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Steering", (int)FlatSteering.Touch), 0, 2);
                return mode == FlatSteering.Head && !FlatMode.HeadSteeringAvailable ? FlatSteering.Touch : mode;
            }
            set => SetInt("Steering", (int)value);
        }

        public static FlatCameraView CameraView
        {
            get => (FlatCameraView)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Camera", (int)FlatCameraView.Chase), 0, 1);
            set => SetInt("Camera", (int)value);
        }

        /// <summary>The bike accelerates by itself; the brake button slows it down. On by default (one thumb less).</summary>
        public static bool AutoThrottle
        {
            get => PlayerPrefs.GetInt(Prefix + "AutoThrottle", 1) != 0;
            set => SetInt("AutoThrottle", value ? 1 : 0);
        }

        /// <summary>
        /// Touch layout: false = stick on the left, gas and brake on the right (default); true = mirrored for the other hand.
        /// </summary>
        public static bool StickRight
        {
            get => PlayerPrefs.GetInt(Prefix + "StickRight", 0) != 0;
            set => SetInt("StickRight", value ? 1 : 0);
        }

        /// <summary>Phone rotation (degrees) for full steering lock.</summary>
        public static int TiltFullAngle
        {
            get => PlayerPrefs.GetInt(Prefix + "TiltFullAngle", 30);
            set => SetInt("TiltFullAngle", Mathf.Clamp(value, MinFullAngle, MaxFullAngle));
        }

        /// <summary>Head tilt (degrees) for full steering lock.</summary>
        public static int HeadFullAngle
        {
            get => PlayerPrefs.GetInt(Prefix + "HeadFullAngle", 20);
            set => SetInt("HeadFullAngle", Mathf.Clamp(value, MinHeadFullAngle, MaxFullAngle));
        }

        /// <summary>Dead zone in percent of full lock, shared by tilt and head steering.</summary>
        public static int DeadzonePercent
        {
            get => PlayerPrefs.GetInt(Prefix + "Deadzone", 8);
            set => SetInt("Deadzone", Mathf.Clamp(value, 0, MaxDeadzonePercent));
        }

        /// <summary>Swaps left and right for head steering (in case a device reports the face mirrored).</summary>
        public static bool HeadInvert
        {
            get => PlayerPrefs.GetInt(Prefix + "HeadInvert", 0) != 0;
            set => SetInt("HeadInvert", value ? 1 : 0);
        }

        /// <summary>Swaps left and right for tilt steering.</summary>
        public static bool TiltInvert
        {
            get => PlayerPrefs.GetInt(Prefix + "TiltInvert", 0) != 0;
            set => SetInt("TiltInvert", value ? 1 : 0);
        }

        /// <summary>Phone angle (degrees) that counts as "straight ahead", stored by "calibrate".</summary>
        public static float TiltZero
        {
            get => PlayerPrefs.GetFloat(Prefix + "TiltZero", 0f);
            set { PlayerPrefs.SetFloat(Prefix + "TiltZero", value); PlayerPrefs.Save(); }
        }

        /// <summary>Head roll (degrees) that counts as "straight ahead", stored by "calibrate".</summary>
        public static float HeadZero
        {
            get => PlayerPrefs.GetFloat(Prefix + "HeadZero", 0f);
            set { PlayerPrefs.SetFloat(Prefix + "HeadZero", value); PlayerPrefs.Save(); }
        }

        /// <summary>Full lock angle of the current steering mode (tilt or head).</summary>
        public static int FullAngle
        {
            get => Steering == FlatSteering.Head ? HeadFullAngle : TiltFullAngle;
            set { if (Steering == FlatSteering.Head) HeadFullAngle = value; else TiltFullAngle = value; }
        }

        /// <summary>Step of the full lock stepper for the current steering mode.</summary>
        public static int FullAngleStep => Steering == FlatSteering.Head ? HeadAngleStep : AngleStep;

        static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
