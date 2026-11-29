using UnityEngine;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;


#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    public enum SteeringMode
    {
        [Tooltip("Nur Körperneigung (wie V-Racer)")] Lean,
        [Tooltip("Nur Thumbstick")] Stick,
        [Tooltip("Beides - das stärkere Signal gewinnt")] LeanAndStick
    }

    /// <summary>
    /// Sammelt alle Eingaben und liefert saubere Werte für den Controller:
    /// Steer (-1..1), Throttle (0..1), Brake (0..1), Tuck (0..1).
    ///
    /// Neigungssteuerung: Seitlicher Kopfversatz (Oberkörper lehnen) und Kopfkippen werden gemischt.
    /// VR:      Rechter Trigger = Gas, linker Trigger = Bremse/Airbrake,
    ///          A = neu zentrieren, X = auf Strecke zurücksetzen, Thumbstick = Lenken (optional)
    /// Desktop: W/S oder Pfeile = Gas/Bremse, A/D = Lenken, Leertaste = Ducken, R = Reset, C = Zentrieren
    /// Gamepad: RT/LT = Gas/Bremse, linker Stick = Lenken, Y = Reset
    /// </summary>
    public class BikeInput : MonoBehaviour
    {
        public HeadPoseTracker head;
        public SteeringMode steeringMode = SteeringMode.LeanAndStick;

        [Header("Neigungssteuerung")]
        [Tooltip("Seitlicher Kopfversatz (m) für volle Lenkung")]
        public float fullLeanDistance = 0.20f;
        [Tooltip("Kopfkippen (Grad) für volle Lenkung")]
        public float fullLeanRoll = 22f;
        [Tooltip("Anteil Kopfkippen vs. Oberkörper-Versatz (0 = nur Versatz, 1 = nur Kippen)")]
        [Range(0f, 1f)] public float rollWeight = 0.35f;
        [Tooltip("Totzone (Anteil), damit kleine Kopfbewegungen nicht lenken")]
        [Range(0f, 0.5f)] public float deadzone = 0.08f;
        [Tooltip("Kurve: >1 = feinfühlig in der Mitte, kräftig aussen")]
        [Range(1f, 3f)] public float responseExponent = 1.3f;
        [Tooltip("Nach vorne lehnen (m) für volles Ducken")]
        public float fullTuckDistance = 0.15f;
        [Tooltip("Glättung der Lenkung (höher = direkter)")]
        public float steerSmoothing = 12f;

        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Tuck { get; private set; }
        /// <summary>Ungeformtes Neigungssignal -1..1 (für HUD-Anzeige und Tuning).</summary>
        public float LeanRaw { get; private set; }

        /// <summary>Wurde Reset gedrückt? Wird beim Abfragen zurückgesetzt.</summary>
        public bool ConsumeResetRequest()
        {
            bool r = resetRequested;
            resetRequested = false;
            return r;
        }

        bool resetRequested;
        bool prevA, prevX;

        void Update()
        {
            float steerLean = 0f, steerStick = 0f, throttle = 0f, brake = 0f, tuck = 0f;
            bool recenter = false;

            // --- Körperneigung über das Headset ---
            if (head != null && head.IsTracking)
            {
                Vector3 offset = head.LocalOffset;
                float lateral = offset.x / fullLeanDistance;
                float roll = -head.RollDegrees / fullLeanRoll; // Kopf nach rechts kippen = rechts lenken
                LeanRaw = Mathf.Clamp(Mathf.Lerp(lateral, roll, rollWeight), -1f, 1f);
                steerLean = Shape(LeanRaw);
                tuck = Mathf.Clamp01(offset.z / fullTuckDistance);
            }
            else
            {
                LeanRaw = 0f;
            }

            // --- VR-Controller ---
            InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (rightHand.isValid)
            {
                if (rightHand.TryGetFeatureValue(CommonUsages.trigger, out float rt)) throttle = Mathf.Max(throttle, rt);
                if (rightHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 rs)) steerStick = AbsMax(steerStick, rs.x);
                rightHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool a);
                if (a && !prevA) recenter = true;
                prevA = a;
            }
            if (leftHand.isValid)
            {
                if (leftHand.TryGetFeatureValue(CommonUsages.trigger, out float lt)) brake = Mathf.Max(brake, lt);
                if (leftHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 ls)) steerStick = AbsMax(steerStick, ls.x);
                leftHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool x);
                if (x && !prevX) resetRequested = true;
                prevX = x;
            }

            // --- Tastatur & Gamepad (Desktop-Test) ---
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle = 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) brake = 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steerStick = AbsMax(steerStick, -1f);
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steerStick = AbsMax(steerStick, 1f);
                if (kb.spaceKey.isPressed) tuck = 1f;
                if (kb.rKey.wasPressedThisFrame) resetRequested = true;
                if (kb.cKey.wasPressedThisFrame) recenter = true;
            }
            Gamepad gp = Gamepad.current;
            if (gp != null)
            {
                throttle = Mathf.Max(throttle, gp.rightTrigger.ReadValue());
                brake = Mathf.Max(brake, gp.leftTrigger.ReadValue());
                steerStick = AbsMax(steerStick, gp.leftStick.ReadValue().x);
                if (gp.buttonNorth.wasPressedThisFrame) resetRequested = true;
            }
#else
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) throttle = 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) brake = 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steerStick = AbsMax(steerStick, -1f);
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steerStick = AbsMax(steerStick, 1f);
            if (Input.GetKey(KeyCode.Space)) tuck = 1f;
            if (Input.GetKeyDown(KeyCode.R)) resetRequested = true;
            if (Input.GetKeyDown(KeyCode.C)) recenter = true;
#endif

            if (recenter && head != null) head.Recenter();

            // --- Lenkmodus anwenden ---
            float steerTarget = steeringMode switch
            {
                SteeringMode.Lean => steerLean,
                SteeringMode.Stick => steerStick,
                _ => AbsMax(steerLean, steerStick)
            };
            // Tastatur soll auch im reinen Lean-Modus am Desktop funktionieren
            if (steeringMode == SteeringMode.Lean && (head == null || !head.IsTracking)) steerTarget = steerStick;

            Steer = Mathf.Lerp(Steer, steerTarget, 1f - Mathf.Exp(-steerSmoothing * Time.deltaTime));
            Throttle = throttle;
            Brake = brake;
            Tuck = tuck;
        }

        float Shape(float x)
        {
            float a = Mathf.Abs(x);
            if (a <= deadzone) return 0f;
            float n = Mathf.Clamp01((a - deadzone) / (1f - deadzone));
            return Mathf.Sign(x) * Mathf.Pow(n, responseExponent);
        }

        static float AbsMax(float a, float b) => Mathf.Abs(a) >= Mathf.Abs(b) ? a : b;
    }
}
