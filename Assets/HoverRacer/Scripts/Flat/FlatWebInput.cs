using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace HoverRacer
{
    /// <summary>Where the browser's tilt sensor stands (WebGL only, see <see cref="FlatWebInput"/>).</summary>
    public enum WebTiltState
    {
        /// <summary>Not asked for yet.</summary>
        Off = 0,
        /// <summary>Listening, no reading yet.</summary>
        Waiting = 1,
        /// <summary>Readings arrive.</summary>
        Running = 2,
        /// <summary>iPhone/iPad: the next tap on the screen asks the player to allow motion sensors.</summary>
        NeedsTap = 3,
        /// <summary>The player said no.</summary>
        Denied = 4,
        /// <summary>No sensor API, or the page is not secure (motion sensors need https).</summary>
        Unavailable = 5
    }

    /// <summary>
    /// The WebGL build on phones and tablets: tells whether the browser runs on a touch device (then the game uses
    /// <see cref="FlatMode"/>, with the same on-screen controls as the phone apps) and reads the phone's tilt from the
    /// browser, because Unity's Input.acceleration has no data in a browser. Browser side: Plugins/WebGL/HoverWebInput.jslib.
    /// Everywhere else (editor, native builds) this reports "no touch device" and "no tilt".
    /// </summary>
    public static class FlatWebInput
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int HoverWeb_IsTouchDevice();
        [DllImport("__Internal")] static extern void HoverWeb_StartTilt();
        [DllImport("__Internal")] static extern int HoverWeb_TiltState();
        [DllImport("__Internal")] static extern float HoverWeb_GravityX();
        [DllImport("__Internal")] static extern float HoverWeb_GravityY();
        [DllImport("__Internal")] static extern float HoverWeb_GravityZ();
        [DllImport("__Internal")] static extern int HoverWeb_ScreenAngle();
        [DllImport("__Internal")] static extern void HoverWeb_LockOrientation(bool on);

        static int touchDevice = -1;

        /// <summary>The page runs in a phone or tablet browser (the main pointer is a finger).</summary>
        public static bool IsTouchDevice
        {
            get
            {
                if (touchDevice < 0) touchDevice = HoverWeb_IsTouchDevice();
                return touchDevice == 1;
            }
        }

        /// <summary>Starts listening to the tilt sensor (once). On iPhone/iPad the next tap asks for permission.</summary>
        public static void StartTilt() => HoverWeb_StartTilt();

        public static WebTiltState TiltState => (WebTiltState)HoverWeb_TiltState();

        /// <summary>
        /// Gravity direction in Unity's accelerometer axes (device portrait axes, x right, y up, pointing down along
        /// gravity: upright portrait reads (0, -1, 0)), like Input.acceleration on a native build. False without readings.
        /// </summary>
        public static bool TryGetGravity(out Vector3 gravity)
        {
            StartTilt();
            if (TiltState != WebTiltState.Running) { gravity = Vector3.zero; return false; }
            gravity = new Vector3(HoverWeb_GravityX(), HoverWeb_GravityY(), HoverWeb_GravityZ());
            return true;
        }

        /// <summary>How the screen is turned right now, from the browser's screen angle.</summary>
        public static bool TryGetOrientation(out ScreenOrientation orientation)
        {
            orientation = HoverWeb_ScreenAngle() switch
            {
                90 => ScreenOrientation.LandscapeLeft,   // turned anticlockwise: the top of the device points left
                180 => ScreenOrientation.PortraitUpsideDown,
                270 => ScreenOrientation.LandscapeRight,
                _ => ScreenOrientation.Portrait
            };
            return true;
        }

        /// <summary>Holds the screen orientation (only works in fullscreen on Android; elsewhere nothing happens).</summary>
        public static void LockOrientation(bool on) => HoverWeb_LockOrientation(on);
#else
        public static bool IsTouchDevice => false;
        public static void StartTilt() { }
        public static WebTiltState TiltState => WebTiltState.Unavailable;
        public static bool TryGetGravity(out Vector3 gravity) { gravity = Vector3.zero; return false; }
        public static bool TryGetOrientation(out ScreenOrientation orientation) { orientation = ScreenOrientation.Portrait; return false; }
        public static void LockOrientation(bool on) { }
#endif

        /// <summary>True in a WebGL build (also when <see cref="IsTouchDevice"/> is false).</summary>
        public static bool IsWebBuild
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>Tilt steering can't work here: the player refused the sensor or the browser has none.</summary>
        public static bool TiltBlocked => IsWebBuild && (TiltState == WebTiltState.Denied || TiltState == WebTiltState.Unavailable);
    }
}
