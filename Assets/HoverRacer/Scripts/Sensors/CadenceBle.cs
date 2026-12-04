#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The native Bluetooth plugin behind <see cref="CadenceSensor"/>, one per platform with the same contract:
    /// Android/Quest = Assets/Plugins/Android/CadenceBle.java, iOS = Assets/Plugins/iOS/CadenceBle.mm.
    /// States: 0 idle, 1 scanning, 2 connecting, 3 connected (standard cadence), 4 connected (unknown protocol).
    /// </summary>
    interface ICadenceBle
    {
        bool IsBluetoothSupported();
        bool IsBluetoothEnabled();
        void StartScan();
        void Connect(string address);
        void Disconnect();
        int GetState();
        string GetConnectedName();
        string GetServiceDump();
        /// <summary>"" or "permission", "bluetooth_off", ...</summary>
        string GetLastError();
        /// <summary>Next queued CSC measurement as hex, or null.</summary>
        string PollMeasurement();
        /// <summary>Next queued packet of an unknown device (for the log file), or null.</summary>
        string PollRawPacket();
        int GetSeenDeviceCount();
        /// <summary>One line per device: "address \t name \t rssi \t csc(0/1) \t services".</summary>
        string GetFoundDevices();
    }

#if UNITY_ANDROID
    /// <summary>Calls into CadenceBle.java.</summary>
    sealed class AndroidCadenceBle : ICadenceBle
    {
        readonly AndroidJavaObject java;

        public AndroidCadenceBle()
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            java = new AndroidJavaObject("com.shwup.cadence.CadenceBle", activity);
        }

        public bool IsBluetoothSupported() => java.Call<bool>("isBluetoothSupported");
        public bool IsBluetoothEnabled() => java.Call<bool>("isBluetoothEnabled");
        public void StartScan() => java.Call("startScan");
        public void Connect(string address) => java.Call("connect", address);
        public void Disconnect() => java.Call("disconnect");
        public int GetState() => java.Call<int>("getState");
        public string GetConnectedName() => java.Call<string>("getConnectedName");
        public string GetServiceDump() => java.Call<string>("getServiceDump");
        public string GetLastError() => java.Call<string>("getLastError");
        public string PollMeasurement() => java.Call<string>("pollMeasurement");
        public string PollRawPacket() => java.Call<string>("pollRawPacket");
        public int GetSeenDeviceCount() => java.Call<int>("getSeenDeviceCount");
        public string GetFoundDevices() => java.Call<string>("getFoundDevices");
    }
#endif

#if UNITY_IOS
    /// <summary>
    /// Calls into CadenceBle.mm (CoreBluetooth). The first call shows iOS's Bluetooth permission dialog;
    /// its text comes from NSBluetoothAlwaysUsageDescription (set by the iOS build post-processor).
    /// </summary>
    sealed class IosCadenceBle : ICadenceBle
    {
        [DllImport("__Internal")] static extern bool shwup_ble_is_supported();
        [DllImport("__Internal")] static extern bool shwup_ble_is_enabled();
        [DllImport("__Internal")] static extern void shwup_ble_start_scan();
        [DllImport("__Internal")] static extern void shwup_ble_connect(string address);
        [DllImport("__Internal")] static extern void shwup_ble_disconnect();
        [DllImport("__Internal")] static extern int shwup_ble_get_state();
        [DllImport("__Internal")] static extern int shwup_ble_get_seen_device_count();
        // Returned char* are malloc'ed by the plugin; the marshaller turns them into strings and frees them
        [DllImport("__Internal")] static extern string shwup_ble_get_last_error();
        [DllImport("__Internal")] static extern string shwup_ble_get_connected_name();
        [DllImport("__Internal")] static extern string shwup_ble_get_service_dump();
        [DllImport("__Internal")] static extern string shwup_ble_get_found_devices();
        [DllImport("__Internal")] static extern string shwup_ble_poll_measurement();
        [DllImport("__Internal")] static extern string shwup_ble_poll_raw_packet();

        public bool IsBluetoothSupported() => shwup_ble_is_supported();
        public bool IsBluetoothEnabled() => shwup_ble_is_enabled();
        public void StartScan() => shwup_ble_start_scan();
        public void Connect(string address) => shwup_ble_connect(address);
        public void Disconnect() => shwup_ble_disconnect();
        public int GetState() => shwup_ble_get_state();
        public string GetConnectedName() => shwup_ble_get_connected_name();
        public string GetServiceDump() => shwup_ble_get_service_dump();
        public string GetLastError() => shwup_ble_get_last_error() ?? "";
        public string PollMeasurement() => shwup_ble_poll_measurement();
        public string PollRawPacket() => shwup_ble_poll_raw_packet();
        public int GetSeenDeviceCount() => shwup_ble_get_seen_device_count();
        public string GetFoundDevices() => shwup_ble_get_found_devices();
    }
#endif
}
#endif
