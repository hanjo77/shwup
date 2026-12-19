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
        [Tooltip("Body lean only (like V-Racer)")] Lean,
        [Tooltip("Thumbstick only")] Stick,
        [Tooltip("Both - the stronger signal wins")] LeanAndStick
    }

    /// <summary>
    /// Collects all inputs and provides clean values for the controller:
    /// Steer (-1..1), Throttle (0..1), Brake (0..1), Tuck (0..1).
    ///
    /// Lean steering: sideways head offset (leaning the upper body) and head tilt are mixed.
    /// VR:      right trigger = throttle, left trigger = brake/airbrake, A = use extra / confirm, B = extra into energy,
    ///          Y = recenter, X = reset onto track, thumbstick = steer (optional), left menu button = main menu
    /// Desktop: W/S or arrows = throttle/brake, A/D = steer, space = tuck, E = use extra, Q = extra into energy,
    ///          R = reset, C = recenter, Enter = confirm, Esc = main menu
    /// Gamepad: RT/LT = throttle/brake, left stick = steer, A = use extra / confirm, B = extra into energy,
    ///          X = recenter, Y = reset, Start = main menu
    /// Bike:    optional Bluetooth cadence sensor (see <see cref="CadenceSensor"/>) = throttle by pedalling;
    ///          the trigger keeps working, the stronger signal wins.
    /// </summary>
    public class BikeInput : BikeControls
    {
        // Lean tuning defaults (also used by the options preview in the main menu, where there is no bike)
        public const float DefaultLeanDistance = 0.20f, DefaultLeanRoll = 22f, DefaultRollWeight = 0.35f,
                           DefaultDeadzone = 0.08f, DefaultResponse = 1.3f;

        public HeadPoseTracker head;
        [Tooltip("Default steering mode; the player can choose another one in Options > Controls (LeanSettings)")]
        public SteeringMode steeringMode = SteeringMode.LeanAndStick;

        [Header("Lean steering (baseline; players adjust it in Options > Controls, see LeanSettings)")]
        [Tooltip("Sideways head offset (m) for full steering")]
        public float fullLeanDistance = DefaultLeanDistance;
        [Tooltip("Head tilt (degrees) for full steering")]
        public float fullLeanRoll = DefaultLeanRoll;
        [Tooltip("Share of head tilt vs. upper body offset (0 = offset only, 1 = tilt only)")]
        [Range(0f, 1f)] public float rollWeight = DefaultRollWeight;
        // Players see these three as "full steering at X cm lean / Y degrees head tilt" (SceneLeanCm, SceneHeadRoll)
        [Tooltip("Dead zone (fraction), so small head movements do not steer")]
        [Range(0f, 0.5f)] public float deadzone = DefaultDeadzone;
        [Tooltip("Response curve: >1 = fine near the centre, strong at the edges")]
        [Range(1f, 3f)] public float responseExponent = DefaultResponse;
        [Tooltip("Forward lean (m) for a full tuck")]
        public float fullTuckDistance = 0.15f;
        [Tooltip("Steering smoothing (higher = more direct)")]
        public float steerSmoothing = 12f;

        [Header("Desktop view")]
        [Tooltip("Without a headset: tilt the camera down by this many degrees so the cockpit is visible. " +
                 "In VR your own head decides where you look (never tilt the CameraRig, that would tilt the whole world)")]
        [Range(0f, 60f)] public float desktopPitch = 25f;

        [Header("Cadence sensor (exercise bike)")]
        // Start of thrust and full throttle (rpm) are player settings in the options menu, see CadenceSettings
        [Tooltip("Response curve. Top speed grows with the square root of the throttle, " +
                 "so 2 makes the speed roughly proportional to the cadence")]
        [Range(0.5f, 3f)] public float cadenceResponse = 2f;

        // Steer, Throttle, Brake and Tuck are inherited from BikeControls
        /// <summary>Raw lean signal -1..1 (for the HUD and tuning).</summary>
        public float LeanRaw { get; private set; }
        /// <summary>Throttle share coming from the cadence sensor (0..1), for the HUD.</summary>
        public float CadenceThrottle { get; private set; }

        /// <summary>Was reset pressed? Cleared when read.</summary>
        public bool ConsumeResetRequest()
        {
            bool r = resetRequested;
            resetRequested = false;
            return r;
        }

        /// <summary>Was the menu button pressed (back to the main menu)? Cleared when read.</summary>
        public bool ConsumeMenuRequest()
        {
            bool r = menuRequested;
            menuRequested = false;
            return r;
        }

        /// <summary>Was "confirm" pressed (A / Enter / gamepad A)? Used by the result screen. Cleared when read.</summary>
        public bool ConsumeConfirmRequest()
        {
            bool r = confirmRequested;
            confirmRequested = false;
            return r;
        }

        /// <summary>Was "use extra" pressed (A / E / gamepad A)? Cleared when read.</summary>
        public bool ConsumeUseItemRequest()
        {
            bool r = useItemRequested;
            useItemRequested = false;
            return r;
        }

        /// <summary>Was "back" pressed (B / gamepad B)? Used after the finish for the track selection. Cleared when read.</summary>
        public bool ConsumeBackRequest()
        {
            bool r = backRequested;
            backRequested = false;
            return r;
        }

        /// <summary>Was "extra into energy" pressed (B / Q / gamepad B)? Cleared when read.</summary>
        public bool ConsumeConvertItemRequest()
        {
            bool r = convertItemRequested;
            convertItemRequested = false;
            return r;
        }

        bool resetRequested;
        bool menuRequested;
        bool backRequested;
        bool confirmRequested;
        bool useItemRequested;
        bool convertItemRequested;
        bool prevA, prevB, prevX, prevY, prevMenu;

        void Update()
        {
            float steerLean = 0f, steerStick = 0f, throttle = 0f, brake = 0f, tuck = 0f;
            bool recenter = false;

            // --- Body lean via the headset ---
            if (head != null && head.IsTracking)
            {
                Vector3 offset = head.LocalOffset;
                LeanRaw = PlayerLeanRaw(offset.x, head.RollDegrees);
                steerLean = PlayerShape(LeanRaw);
                tuck = Mathf.Clamp01(offset.z / fullTuckDistance);
            }
            else
            {
                LeanRaw = 0f;
            }

            // --- VR controllers ---
            InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (rightHand.isValid)
            {
                if (rightHand.TryGetFeatureValue(CommonUsages.trigger, out float rt)) throttle = Mathf.Max(throttle, rt);
                if (rightHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 rs)) steerStick = AbsMax(steerStick, rs.x);
                rightHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool a);
                if (a && !prevA) { useItemRequested = true; confirmRequested = true; }
                prevA = a;
                rightHand.TryGetFeatureValue(CommonUsages.secondaryButton, out bool b);
                if (b && !prevB) { convertItemRequested = true; backRequested = true; }
                prevB = b;
            }
            if (leftHand.isValid)
            {
                if (leftHand.TryGetFeatureValue(CommonUsages.trigger, out float lt)) brake = Mathf.Max(brake, lt);
                if (leftHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 ls)) steerStick = AbsMax(steerStick, ls.x);
                leftHand.TryGetFeatureValue(CommonUsages.primaryButton, out bool x);
                if (x && !prevX) resetRequested = true;
                prevX = x;
                leftHand.TryGetFeatureValue(CommonUsages.secondaryButton, out bool y);
                if (y && !prevY) recenter = true;
                prevY = y;
                leftHand.TryGetFeatureValue(CommonUsages.menuButton, out bool menu);
                if (menu && !prevMenu) menuRequested = true;
                prevMenu = menu;
            }

            // --- Keyboard & gamepad (desktop testing) ---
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
                if (kb.escapeKey.wasPressedThisFrame) menuRequested = true;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) confirmRequested = true;
                if (kb.eKey.wasPressedThisFrame) useItemRequested = true;
                if (kb.qKey.wasPressedThisFrame) convertItemRequested = true;
            }
            Gamepad gp = Gamepad.current;
            if (gp != null)
            {
                throttle = Mathf.Max(throttle, gp.rightTrigger.ReadValue());
                brake = Mathf.Max(brake, gp.leftTrigger.ReadValue());
                steerStick = AbsMax(steerStick, gp.leftStick.ReadValue().x);
                if (gp.buttonNorth.wasPressedThisFrame) resetRequested = true;
                if (gp.startButton.wasPressedThisFrame) menuRequested = true;
                if (gp.buttonSouth.wasPressedThisFrame) { confirmRequested = true; useItemRequested = true; }
                if (gp.buttonEast.wasPressedThisFrame) { convertItemRequested = true; backRequested = true; }
                if (gp.buttonWest.wasPressedThisFrame) recenter = true;
            }
#else
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) throttle = 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) brake = 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steerStick = AbsMax(steerStick, -1f);
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steerStick = AbsMax(steerStick, 1f);
            if (Input.GetKey(KeyCode.Space)) tuck = 1f;
            if (Input.GetKeyDown(KeyCode.R)) resetRequested = true;
            if (Input.GetKeyDown(KeyCode.C)) recenter = true;
            if (Input.GetKeyDown(KeyCode.Escape)) menuRequested = true;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) confirmRequested = true;
            if (Input.GetKeyDown(KeyCode.E)) useItemRequested = true;
            if (Input.GetKeyDown(KeyCode.Q)) convertItemRequested = true;
#endif

            // --- Flat mode (phone): on-screen buttons, phone tilt or head tilt in front of the selfie camera ---
            FlatControls flat = FlatControls.Active;
            if (flat != null)
            {
                steerStick = AbsMax(steerStick, flat.Steer);
                throttle = Mathf.Max(throttle, flat.Throttle);
                brake = Mathf.Max(brake, flat.Brake);
                if (head == null || !head.IsTracking) LeanRaw = flat.SteerRaw; // HUD lean bar
                if (flat.ConsumeUseItem()) useItemRequested = true;
                if (flat.ConsumeConvertItem()) convertItemRequested = true;
                if (flat.ConsumeReset()) resetRequested = true;
                if (flat.ConsumeMenu()) menuRequested = true;
                if (flat.ConsumeConfirm()) confirmRequested = true;
            }

            // --- Cadence sensor: pedalling = throttle ---
            CadenceThrottle = 0f;
            if (CadenceSensor.Enabled)
            {
                CadenceSensor sensor = CadenceSensor.Instance;
                if (sensor.IsDriving) CadenceThrottle = CadenceToThrottle(sensor.Rpm);
                throttle = Mathf.Max(throttle, CadenceThrottle);
            }

            if (recenter && head != null) head.Recenter();
            // Without a headset the slope look lifts the view into loops and climbs (Race Profile "Slope look"; always 0 in VR)
            if (head != null && !head.IsTracking) head.transform.localRotation = Quaternion.Euler(desktopPitch - SlopeLook.CockpitPitch, 0f, 0f);

            // --- Apply steering mode ---
            SteeringMode mode = LeanSettings.Mode(steeringMode);
            float steerTarget = mode switch
            {
                SteeringMode.Lean => steerLean,
                SteeringMode.Stick => steerStick,
                _ => AbsMax(steerLean, steerStick)
            };
            // Keyboard should also work in pure lean mode on the desktop
            if (mode == SteeringMode.Lean && (head == null || !head.IsTracking)) steerTarget = steerStick;

            Steer = Mathf.Lerp(Steer, steerTarget, 1f - Mathf.Exp(-steerSmoothing * Time.deltaTime));
            Throttle = throttle;
            Brake = brake;
            Tuck = tuck;
        }

        /// <summary>
        /// The scene's lean tuning as the player sees it: the old formula Lerp(offset / fullLeanDistance, roll / fullLeanRoll,
        /// rollWeight) is the same as offset / (fullLeanDistance / (1 - rollWeight)) + roll / (fullLeanRoll / rollWeight),
        /// so these are the lean (cm) and head tilt (degrees) that each alone give full steering. 0 = that part is off.
        /// </summary>
        public static int SceneLeanCm(float fullDistance, float weight) =>
            weight >= 0.999f ? 0 : Mathf.RoundToInt(fullDistance / (1f - weight) * 100f);

        public static int SceneHeadRoll(float fullRoll, float weight) =>
            weight <= 0.001f ? 0 : Mathf.RoundToInt(fullRoll / weight);

        public int DefaultLeanCm => SceneLeanCm(fullLeanDistance, rollWeight);
        public int DefaultHeadRoll => SceneHeadRoll(fullLeanRoll, rollWeight);

        /// <summary>Lean signal -1..1 from the sideways head offset (m) and head roll (degrees, positive = tilted left), with the player's values.</summary>
        public float PlayerLeanRaw(float lateralOffset, float rollDegrees) =>
            LeanRaw01(lateralOffset, rollDegrees, LeanSettings.LeanCm(DefaultLeanCm) / 100f, LeanSettings.HeadRollDegrees(DefaultHeadRoll));

        /// <summary>Lean signal to steering with the player's dead zone and this bike's response curve.</summary>
        public float PlayerShape(float raw) => Shape(raw, LeanSettings.DeadzonePercent(deadzone) / 100f, responseExponent);

        /// <summary>
        /// Lean steering as a race would read it right now, for the live line in the options (main menu has no bike):
        /// uses the scene's player bike when there is one, otherwise the default tuning. 0 without a tracked headset.
        /// </summary>
        public static float PreviewSteer(HeadPoseTracker head, out float raw)
        {
            raw = 0f;
            if (head == null || !head.IsTracking) return 0f;
            BikeInput bike = FindFirstObjectByType<BikeInput>();
            if (bike != null)
            {
                raw = bike.PlayerLeanRaw(head.LocalOffset.x, head.RollDegrees);
                return bike.PlayerShape(raw);
            }
            raw = LeanRaw01(head.LocalOffset.x, head.RollDegrees, LeanSettings.LeanCm(DefaultSceneLeanCm) / 100f,
                            LeanSettings.HeadRollDegrees(DefaultSceneHeadRoll));
            return Shape(raw, LeanSettings.DeadzonePercent(DefaultDeadzone) / 100f, DefaultResponse);
        }

        /// <summary>Lean and head tilt of the default tuning (main menu, no bike in the scene).</summary>
        public static int DefaultSceneLeanCm => SceneLeanCm(DefaultLeanDistance, DefaultRollWeight);
        public static int DefaultSceneHeadRoll => SceneHeadRoll(DefaultLeanRoll, DefaultRollWeight);

        /// <summary>
        /// Pure lean maths (EditMode tests): sideways offset and head tilt each count as a share of their full-steering
        /// size and add up, clamped to -1..1. A size of 0 switches that part off.
        /// </summary>
        public static float LeanRaw01(float lateralOffset, float rollDegrees, float fullDistance, float fullRoll)
        {
            float lateral = fullDistance > 0f ? lateralOffset / fullDistance : 0f;
            float roll = fullRoll > 0f ? -rollDegrees / fullRoll : 0f; // tilt head right = steer right
            return Mathf.Clamp(lateral + roll, -1f, 1f);
        }

        /// <summary>Dead zone (fraction) and response curve: nothing inside the dead zone, then fine near the centre.</summary>
        public static float Shape(float x, float deadzone, float exponent)
        {
            float a = Mathf.Abs(x);
            if (a <= deadzone) return 0f;
            float n = Mathf.Clamp01((a - deadzone) / Mathf.Max(1e-3f, 1f - deadzone));
            return Mathf.Sign(x) * Mathf.Pow(n, exponent);
        }

        /// <summary>Maps cadence (rpm) to throttle 0..1 using the rider's options and the Inspector curve.</summary>
        public float CadenceToThrottle(float rpm) =>
            CadenceSettings.ToThrottle(rpm, CadenceSettings.ZeroThrustRpm, CadenceSettings.FullThrustRpm, cadenceResponse);

        static float AbsMax(float a, float b) => Mathf.Abs(a) >= Mathf.Abs(b) ? a : b;
    }
}
