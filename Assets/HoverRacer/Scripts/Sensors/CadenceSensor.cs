using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace HoverRacer
{
    public enum CadenceSensorState
    {
        /// <summary>Switched off in the options.</summary>
        Off,
        /// <summary>This platform has no Bluetooth support in the game (e.g. a Windows build).</summary>
        Unsupported,
        /// <summary>The user declined the Bluetooth permission.</summary>
        NoPermission,
        BluetoothOff,
        Searching,
        Connecting,
        Connected,
    }

    /// <summary>
    /// Bluetooth cadence sensor (e.g. Wahoo RPM, Magene S3+, the VZfit sensor) as an optional throttle.
    /// Talks to any sensor with the standard "Cycling Speed and Cadence" profile through the small
    /// Android plugin Assets/Plugins/Android/CadenceBle.java (Meta Quest = Android).
    ///
    /// Lives for the whole game (DontDestroyOnLoad): it is paired in the options menu and keeps the
    /// connection while the race scene loads. The chosen sensor is remembered in PlayerPrefs and
    /// reconnected automatically on the next start.
    ///
    /// In the Unity editor there is no Bluetooth: a simulated sensor is used instead, its cadence is
    /// set with <see cref="editorSimulatedRpm"/> (select "Cadence Sensor" under DontDestroyOnLoad in Play mode).
    /// </summary>
    public class CadenceSensor : MonoBehaviour
    {
        const string PrefEnabled = "HoverRacer.Cadence.Enabled";
        const string PrefAddress = "HoverRacer.Cadence.Address";
        const string PrefName = "HoverRacer.Cadence.Name";

        [Tooltip("No new pedal revolution for this long (s) = standing still")]
        public float stopTimeout = 2.5f;
        [Tooltip("Smoothing of the cadence. Sensors only report about once per second - lower = smoother but slower")]
        public float rpmSmoothing = 2f;
        [Tooltip("Editor only: cadence of the simulated sensor")]
        [Range(0f, 150f)] public float editorSimulatedRpm = 0f;

        public CadenceSensorState State { get; private set; } = CadenceSensorState.Off;
        /// <summary>Smoothed cadence in revolutions per minute.</summary>
        public float Rpm { get; private set; }
        /// <summary>Unsmoothed cadence from the last packets.</summary>
        public float RawRpm => calculator.Rpm;
        /// <summary>Name of the connected (or connecting) sensor.</summary>
        public string DeviceName { get; private set; } = "";
        /// <summary>True when the sensor should drive the bike right now.</summary>
        public bool IsDriving => State == CadenceSensorState.Connected;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefEnabled, 0) == 1;
            private set { PlayerPrefs.SetInt(PrefEnabled, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        static CadenceSensor instance;

        /// <summary>The one sensor object. Created on first use.</summary>
        public static CadenceSensor Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Cadence Sensor");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<CadenceSensor>();
                }
                return instance;
            }
        }

        /// <summary>Creates the sensor at game start, so a saved sensor connects while the menu is shown.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (Enabled) _ = Instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        readonly CadenceCalculator crank = new CadenceCalculator(16);
        readonly CadenceCalculator wheel = new CadenceCalculator(32);
        CadenceCalculator calculator; // the one that currently delivers data (crank preferred)

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            calculator = crank;
        }

        void Start()
        {
            if (Enabled) Begin();
        }

        // ------------------------------------------------------------------ public API (options menu)

        public void SetEnabled(bool on)
        {
            Enabled = on;
            if (!on) End();
            else if (State is CadenceSensorState.Off or CadenceSensorState.Unsupported
                     or CadenceSensorState.NoPermission or CadenceSensorState.BluetoothOff)
                Begin(); // also a retry after a declined permission or Bluetooth being off
        }

        /// <summary>Forgets the remembered sensor and connects to the next one that is found.</summary>
        public void SearchNewSensor()
        {
            PlayerPrefs.DeleteKey(PrefAddress);
            PlayerPrefs.DeleteKey(PrefName);
            PlayerPrefs.Save();
            Enabled = true;
            End();
            Begin();
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (State == CadenceSensorState.Off) { Rpm = 0f; return; }

#if UNITY_EDITOR
            // Simulated sensor: always "connected", cadence from the Inspector
            float target = editorSimulatedRpm;
#else
            float now = Time.unscaledTime;
#if UNITY_ANDROID
            PollAndroid(now);
#endif
            crank.StopTimeout = wheel.StopTimeout = stopTimeout;
            crank.Tick(now);
            wheel.Tick(now);
            float target = State == CadenceSensorState.Connected ? calculator.Rpm : 0f;
#endif
            Rpm = Mathf.Lerp(Rpm, target, 1f - Mathf.Exp(-rpmSmoothing * Time.unscaledDeltaTime));
            if (target == 0f && Rpm < 1f) Rpm = 0f;
        }

        void Begin()
        {
            crank.Reset();
            wheel.Reset();
            Rpm = 0f;
#if UNITY_EDITOR
            DeviceName = "Editor simulator";
            State = CadenceSensorState.Connected;
#elif UNITY_ANDROID
            BeginAndroid();
#else
            State = CadenceSensorState.Unsupported;
#endif
        }

        void End()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            plugin?.Call("disconnect");
#endif
            State = CadenceSensorState.Off;
            DeviceName = "";
            Rpm = 0f;
        }

        void OnApplicationQuit()
        {
            // Free the sensor, so other apps (e.g. VZfit) can connect to it again
#if UNITY_ANDROID && !UNITY_EDITOR
            plugin?.Call("disconnect");
#endif
        }

        /// <summary>Feeds one raw measurement into the calculators. Public for tests and debugging.</summary>
        public void Feed(CscMeasurement m, float now)
        {
            if (m.HasCrank)
            {
                crank.Add(m.CrankRevolutions, m.CrankEventTime, now);
                calculator = crank;
            }
            else if (m.HasWheel)
            {
                // Sensor in speed mode: use the wheel counter (still "revolutions per minute" of the part it is mounted on)
                wheel.Add(m.WheelRevolutions, m.WheelEventTime, now);
                calculator = wheel;
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // ------------------------------------------------------------------ Android / Quest

        // Keep in sync with CadenceBle.java
        const int JavaIdle = 0, JavaScanning = 1, JavaConnecting = 2, JavaConnected = 3;
        const string PermScan = "android.permission.BLUETOOTH_SCAN";
        const string PermConnect = "android.permission.BLUETOOTH_CONNECT";
        const string PermLocation = "android.permission.ACCESS_FINE_LOCATION";

        AndroidJavaObject plugin;
        bool permissionPending;
        int unansweredPermissions; // the callbacks may come from another thread, so they only count down
        float nextRetry;

        void BeginAndroid()
        {
            if (plugin == null)
            {
                try
                {
                    using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    plugin = new AndroidJavaObject("com.shwup.cadence.CadenceBle", activity);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[HoverRacer] Cadence plugin not available: {e.Message}");
                    State = CadenceSensorState.Unsupported;
                    return;
                }
            }
            if (!plugin.Call<bool>("isBluetoothSupported")) { State = CadenceSensorState.Unsupported; return; }

            string[] needed = RequiredPermissions();
            bool granted = true;
            foreach (string p in needed) granted &= Permission.HasUserAuthorizedPermission(p);
            if (!granted)
            {
                // Shows the system dialog (in VR it appears in front of the player)
                State = CadenceSensorState.Searching;
                permissionPending = true;
                unansweredPermissions = needed.Length;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => System.Threading.Interlocked.Decrement(ref unansweredPermissions);
                callbacks.PermissionDenied += _ => System.Threading.Interlocked.Decrement(ref unansweredPermissions);
                Permission.RequestUserPermissions(needed, callbacks);
                return;
            }
            StartScanning();
        }

        // Fallback: the system dialog takes the focus, so focus coming back means it was answered
        void OnApplicationFocus(bool focus)
        {
            if (focus && permissionPending) OnPermissionAnswer();
        }

        /// <summary>Runs on the main thread once every permission dialog has been answered.</summary>
        void OnPermissionAnswer()
        {
            permissionPending = false;
            if (!Enabled) return;
            foreach (string p in RequiredPermissions())
            {
                if (!Permission.HasUserAuthorizedPermission(p)) { State = CadenceSensorState.NoPermission; return; }
            }
            StartScanning();
        }

        static string[] RequiredPermissions()
        {
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            int sdk = version.GetStatic<int>("SDK_INT");
            // Android 12+ has dedicated Bluetooth permissions, older versions need location for scanning
            return sdk >= 31 ? new[] { PermScan, PermConnect } : new[] { PermLocation };
        }

        void StartScanning()
        {
            if (!plugin.Call<bool>("isBluetoothEnabled"))
            {
                State = CadenceSensorState.BluetoothOff;
                nextRetry = Time.unscaledTime + 2f;
                return;
            }
            plugin.Call("startScan");
            State = CadenceSensorState.Searching;
        }

        void PollAndroid(float now)
        {
            if (plugin == null) return;
            if (permissionPending)
            {
                if (System.Threading.Volatile.Read(ref unansweredPermissions) <= 0) OnPermissionAnswer();
                return;
            }

            switch (State)
            {
                case CadenceSensorState.BluetoothOff:
                    // Wait until the player switches Bluetooth on (Quest quick settings)
                    if (now >= nextRetry) StartScanning();
                    return;
                case CadenceSensorState.NoPermission:
                case CadenceSensorState.Unsupported:
                    return;
                case CadenceSensorState.Searching:
                    PickSensor();
                    break;
            }

            int javaState = plugin.Call<int>("getState");
            if (State == CadenceSensorState.Connecting || State == CadenceSensorState.Connected)
            {
                State = javaState == JavaConnected ? CadenceSensorState.Connected : CadenceSensorState.Connecting;
                string name = plugin.Call<string>("getConnectedName");
                if (!string.IsNullOrEmpty(name)) DeviceName = name;
            }

            string error = plugin.Call<string>("getLastError");
            if (error == "permission") State = CadenceSensorState.NoPermission;
            else if (error == "bluetooth_off") { State = CadenceSensorState.BluetoothOff; nextRetry = now + 2f; }

            // Read all packets that arrived since the last frame
            for (int i = 0; i < 32; i++)
            {
                string hex = plugin.Call<string>("pollMeasurement");
                if (hex == null) break;
                if (CscParser.TryParseHex(hex, out CscMeasurement m)) Feed(m, now);
            }
        }

        /// <summary>Connects to the remembered sensor, or to the first one found if none is remembered.</summary>
        void PickSensor()
        {
            string list = plugin.Call<string>("getFoundDevices");
            if (string.IsNullOrEmpty(list)) return;
            string saved = PlayerPrefs.GetString(PrefAddress, "");
            foreach (string line in list.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string address = line.Substring(0, tab);
                string name = line.Substring(tab + 1);
                if (saved.Length > 0 && address != saved) continue;

                PlayerPrefs.SetString(PrefAddress, address);
                PlayerPrefs.SetString(PrefName, name);
                PlayerPrefs.Save();
                DeviceName = name;
                crank.Reset();
                wheel.Reset();
                plugin.Call("connect", address);
                State = CadenceSensorState.Connecting;
                return;
            }
        }
#endif
    }
}
