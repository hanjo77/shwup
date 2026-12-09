using System;
using System.Collections.Generic;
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
        /// <summary>Connected to a standard cadence sensor: pedalling drives the bike.</summary>
        Connected,
        /// <summary>Connected to a device without the standard cadence profile: its data is only recorded to a log file.</summary>
        ConnectedUnknown,
    }

    /// <summary>A Bluetooth device found while searching.</summary>
    public struct CadenceDevice
    {
        public string Address;
        public string Name;
        /// <summary>Signal strength in dBm (closer to 0 = nearer).</summary>
        public int Rssi;
        /// <summary>Advertises the standard "Cycling Speed and Cadence" service.</summary>
        public bool HasCsc;
        /// <summary>Advertised service UUIDs, comma separated (for the log file).</summary>
        public string Services;
    }

    /// <summary>
    /// Bluetooth cadence sensor (e.g. Wahoo RPM, Magene S3+, the VZfit sensor) as an optional throttle.
    /// Talks to any sensor with the standard "Cycling Speed and Cadence" profile through a small native plugin
    /// (see <see cref="ICadenceBle"/>): Assets/Plugins/Android/CadenceBle.java on Quest/Android,
    /// Assets/Plugins/iOS/CadenceBle.mm on iPhone/iPad.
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
        /// <summary>Devices found while searching: standard cadence sensors first, then by signal strength.</summary>
        public IReadOnlyList<CadenceDevice> FoundDevices => foundDevices;
        /// <summary>All Bluetooth devices seen while searching, also unnamed ones (shows that scanning works).</summary>
        public int SeenDeviceCount { get; private set; }
        /// <summary>Address of the remembered sensor ("" if none).</summary>
        public static string SavedAddress => PlayerPrefs.GetString(PrefAddress, "");
        /// <summary>Where the data of unknown devices is recorded (see <see cref="CadenceSensorState.ConnectedUnknown"/>).</summary>
        public static string LogPath => System.IO.Path.Combine(Application.persistentDataPath, "cadence-log.txt");

        readonly List<CadenceDevice> foundDevices = new List<CadenceDevice>();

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

        /// <summary>Forgets the remembered sensor and searches again (shows the list of found devices).</summary>
        public void SearchNewSensor()
        {
            PlayerPrefs.DeleteKey(PrefAddress);
            PlayerPrefs.DeleteKey(PrefName);
            PlayerPrefs.Save();
            Enabled = true;
            End();
            Begin();
        }

        /// <summary>Connects to a device from <see cref="FoundDevices"/> (chosen in the options menu) and remembers it.</summary>
        public void ConnectTo(CadenceDevice device)
        {
            // Selecting the same device again (e.g. a double click) must not tear down a running connection
            if (device.Address == SavedAddress && State is CadenceSensorState.Connecting
                    or CadenceSensorState.Connected or CadenceSensorState.ConnectedUnknown)
                return;
            PlayerPrefs.SetString(PrefAddress, device.Address);
            PlayerPrefs.SetString(PrefName, device.Name);
            PlayerPrefs.Save();
            Enabled = true;
            DeviceName = device.Name;
            crank.Reset();
            wheel.Reset();
#if UNITY_EDITOR
            State = CadenceSensorState.Connected; // simulated sensor
#elif UNITY_ANDROID || UNITY_IOS
            if (plugin == null) { Begin(); return; }
            LogFoundDevices(device);
            loggedServices = false;
            plugin.Connect(device.Address);
            State = CadenceSensorState.Connecting;
#else
            State = CadenceSensorState.Unsupported;
#endif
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
#if UNITY_ANDROID || UNITY_IOS
            PollPlugin(now);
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
#elif UNITY_ANDROID || UNITY_IOS
            BeginPlugin();
#else
            State = CadenceSensorState.Unsupported;
#endif
        }

        void End()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            plugin?.Disconnect();
#endif
            State = CadenceSensorState.Off;
            DeviceName = "";
            Rpm = 0f;
            foundDevices.Clear();
            SeenDeviceCount = 0;
        }

        void OnApplicationQuit()
        {
            // Free the sensor, so other apps (e.g. VZfit) can connect to it again
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            plugin?.Disconnect();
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

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        // ------------------------------------------------------------------ Android / Quest and iOS

        // Keep in sync with CadenceBle.java / CadenceBle.mm
        const int JavaIdle = 0, JavaScanning = 1, JavaConnecting = 2, JavaConnected = 3, JavaConnectedUnknown = 4;
        const string PermScan = "android.permission.BLUETOOTH_SCAN";
        const string PermConnect = "android.permission.BLUETOOTH_CONNECT";
        const string PermLocation = "android.permission.ACCESS_FINE_LOCATION";

        ICadenceBle plugin;
        bool permissionPending;
        int unansweredPermissions; // the callbacks may come from another thread, so they only count down
        float nextRetry;
        float nextListUpdate;
        bool loggedServices;
        readonly System.Text.StringBuilder rawBuffer = new System.Text.StringBuilder();

        void BeginPlugin()
        {
            if (plugin == null)
            {
                try
                {
#if UNITY_ANDROID
                    plugin = new AndroidCadenceBle();
#else
                    plugin = new IosCadenceBle();
#endif
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[HoverRacer] Cadence plugin not available: {e.Message}");
                    State = CadenceSensorState.Unsupported;
                    return;
                }
            }
            if (!plugin.IsBluetoothSupported()) { State = CadenceSensorState.Unsupported; return; }
#if UNITY_IOS
            // iOS asks for the Bluetooth permission by itself when the plugin starts; a "no" arrives as lastError
            StartScanning();
#else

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
#endif
        }

#if UNITY_ANDROID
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
#endif

        void StartScanning()
        {
            if (!plugin.IsBluetoothEnabled())
            {
                State = CadenceSensorState.BluetoothOff;
                nextRetry = Time.unscaledTime + 2f;
                return;
            }
            plugin.StartScan();
            State = CadenceSensorState.Searching;
        }

        void PollPlugin(float now)
        {
            if (plugin == null) return;
#if UNITY_ANDROID
            if (permissionPending)
            {
                if (System.Threading.Volatile.Read(ref unansweredPermissions) <= 0) OnPermissionAnswer();
                return;
            }
#endif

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
                    if (now >= nextListUpdate)
                    {
                        nextListUpdate = now + 0.5f;
                        UpdateFoundDevices();
                        AutoConnect();
                    }
                    break;
            }

            int javaState = plugin.GetState();
            if (State is CadenceSensorState.Connecting or CadenceSensorState.Connected or CadenceSensorState.ConnectedUnknown)
            {
                State = javaState switch
                {
                    JavaConnected => CadenceSensorState.Connected,
                    JavaConnectedUnknown => CadenceSensorState.ConnectedUnknown,
                    _ => CadenceSensorState.Connecting,
                };
                string name = plugin.GetConnectedName();
                if (!string.IsNullOrEmpty(name)) DeviceName = name;
            }
            if (State == CadenceSensorState.ConnectedUnknown && !loggedServices)
            {
                loggedServices = true;
                AppendLog($"--- connected to {DeviceName}: no standard cadence service, recording all notifications\n" +
                          plugin.GetServiceDump());
            }

            string error = plugin.GetLastError();
            if (error == "permission") State = CadenceSensorState.NoPermission;
            else if (error == "unsupported") State = CadenceSensorState.Unsupported;
            else if (error == "bluetooth_off") { State = CadenceSensorState.BluetoothOff; nextRetry = now + 2f; }

            // Read all packets that arrived since the last frame
            for (int i = 0; i < 32; i++)
            {
                string hex = plugin.PollMeasurement();
                if (hex == null) break;
                if (CscParser.TryParseHex(hex, out CscMeasurement m)) Feed(m, now);
            }
            // Packets of devices with an unknown protocol: record them, so the protocol can be worked out
            rawBuffer.Clear();
            for (int i = 0; i < 128; i++)
            {
                string raw = plugin.PollRawPacket();
                if (raw == null) break;
                rawBuffer.Append(now.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append(' ').Append(raw).Append('\n');
            }
            if (rawBuffer.Length > 0) AppendLog(rawBuffer.ToString());
        }

        /// <summary>
        /// Reads the device list from the plugin and keeps only what the menu should offer: standard cadence
        /// sensors (CSC service), plus the remembered device so the current choice stays visible.
        /// Remotes, TVs, phones etc. are left out (SeenDeviceCount still counts them).
        /// </summary>
        void UpdateFoundDevices()
        {
            SeenDeviceCount = plugin.GetSeenDeviceCount();
            foundDevices.Clear();
            string list = plugin.GetFoundDevices();
            if (string.IsNullOrEmpty(list)) return;
            string saved = SavedAddress;
            foreach (string line in list.Split('\n'))
            {
                string[] f = line.Split('\t');
                if (f.Length < 5 || f[0].Length == 0) continue;
                bool hasCsc = f[3] == "1";
                if (!hasCsc && f[0] != saved) continue;
                int.TryParse(f[2], out int rssi);
                foundDevices.Add(new CadenceDevice { Address = f[0], Name = f[1], Rssi = rssi, HasCsc = hasCsc, Services = f[4] });
            }
            // Cadence sensors first, then nearest
            foundDevices.Sort((a, b) =>
            {
                if (a.HasCsc != b.HasCsc) return a.HasCsc ? -1 : 1;
                return b.Rssi.CompareTo(a.Rssi);
            });
        }

        /// <summary>Connects by itself only to the remembered device, or (if none) to a standard cadence sensor.</summary>
        void AutoConnect()
        {
            string saved = SavedAddress;
            foreach (CadenceDevice d in foundDevices)
            {
                if (saved.Length > 0 ? d.Address == saved : d.HasCsc)
                {
                    ConnectTo(d);
                    return;
                }
            }
        }

        void LogFoundDevices(CadenceDevice chosen)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss}  connecting to {chosen.Name} ({chosen.Address})\n");
            sb.Append($"devices seen: {SeenDeviceCount}, cadence sensors:\n");
            foreach (CadenceDevice d in foundDevices)
                sb.Append($"  {d.Name}  {d.Address}  rssi {d.Rssi}  csc {(d.HasCsc ? "yes" : "no")}  services {d.Services}\n");
            AppendLog(sb.ToString());
        }

        /// <summary>Appends a line to <see cref="LogPath"/> (and logcat). Stops at 2 MB, so it cannot fill the headset.</summary>
        static void AppendLog(string text)
        {
            Debug.Log("[HoverRacer] Cadence: " + text);
            try
            {
                var info = new System.IO.FileInfo(LogPath);
                if (info.Exists && info.Length > 2 * 1024 * 1024) return;
                System.IO.File.AppendAllText(LogPath, text.EndsWith("\n") ? text : text + "\n", new System.Text.UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[HoverRacer] Cadence log failed: {e.Message}");
            }
        }
#endif
    }
}
