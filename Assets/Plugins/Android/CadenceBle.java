package com.shwup.cadence;

import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothGatt;
import android.bluetooth.BluetoothGattCallback;
import android.bluetooth.BluetoothGattCharacteristic;
import android.bluetooth.BluetoothGattDescriptor;
import android.bluetooth.BluetoothGattService;
import android.bluetooth.BluetoothManager;
import android.bluetooth.BluetoothProfile;
import android.bluetooth.le.BluetoothLeScanner;
import android.bluetooth.le.ScanCallback;
import android.bluetooth.le.ScanFilter;
import android.bluetooth.le.ScanResult;
import android.bluetooth.le.ScanSettings;
import android.content.Context;
import android.os.Handler;
import android.os.Looper;
import android.os.ParcelUuid;
import android.util.Log;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;
import java.util.concurrent.ConcurrentLinkedQueue;

/**
 * Minimal Bluetooth Low Energy client for the standard "Cycling Speed and Cadence" profile
 * (service 0x1816, characteristic 0x2A5B). Used by CadenceSensor.cs on Android / Meta Quest.
 *
 * Unity calls the public methods from its own thread; all Bluetooth work is posted to the
 * Android main thread. Unity polls the results every frame (getState, pollMeasurement, ...),
 * so no callbacks into C# are needed. Measurements are handed over as raw hex strings and
 * decoded in C# (CscParser), where the logic is covered by EditMode tests.
 */
public class CadenceBle {
    private static final String TAG = "ShwupCadence";

    static final UUID CSC_SERVICE = UUID.fromString("00001816-0000-1000-8000-00805f9b34fb");
    static final UUID CSC_MEASUREMENT = UUID.fromString("00002a5b-0000-1000-8000-00805f9b34fb");
    static final UUID CCCD = UUID.fromString("00002902-0000-1000-8000-00805f9b34fb");

    // Keep in sync with CadenceSensor.cs
    public static final int STATE_IDLE = 0;
    public static final int STATE_SCANNING = 1;
    public static final int STATE_CONNECTING = 2;
    public static final int STATE_CONNECTED = 3;

    private static final long RECONNECT_DELAY_MS = 2000;
    private static final int MAX_QUEUED = 64;

    private final Context context;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ConcurrentLinkedQueue<String> measurements = new ConcurrentLinkedQueue<>();
    private final Map<String, String> found = new LinkedHashMap<>(); // address -> name

    private volatile int state = STATE_IDLE;
    private volatile String lastError = "";
    private volatile String connectedName = "";

    private BluetoothLeScanner scanner;
    private BluetoothGatt gatt;
    private String targetAddress;
    private boolean wantConnection;

    public CadenceBle(Context context) {
        this.context = context.getApplicationContext();
    }

    // ------------------------------------------------------------------ queries (any thread)

    public int getState() { return state; }

    public String getLastError() { return lastError; }

    public String getConnectedName() { return connectedName; }

    public boolean isBluetoothEnabled() {
        BluetoothAdapter adapter = adapter();
        return adapter != null && adapter.isEnabled();
    }

    public boolean isBluetoothSupported() { return adapter() != null; }

    /** Devices seen while scanning, one per line: "address\tname". */
    public String getFoundDevices() {
        StringBuilder sb = new StringBuilder();
        synchronized (found) {
            for (Map.Entry<String, String> e : found.entrySet())
                sb.append(e.getKey()).append('\t').append(e.getValue()).append('\n');
        }
        return sb.toString();
    }

    /** Oldest unread CSC measurement as hex string, or null when there is none. */
    public String pollMeasurement() { return measurements.poll(); }

    // ------------------------------------------------------------------ commands (any thread)

    public void startScan() {
        lastError = ""; // cleared right away, so Unity does not read a stale error before the scan starts
        main.post(this::doStartScan);
    }

    public void stopScan() { main.post(this::doStopScan); }

    public void connect(final String address) {
        lastError = "";
        main.post(() -> doConnect(address));
    }

    public void disconnect() { main.post(this::doDisconnect); }

    // ------------------------------------------------------------------ implementation (main thread)

    private BluetoothAdapter adapter() {
        BluetoothManager manager = (BluetoothManager) context.getSystemService(Context.BLUETOOTH_SERVICE);
        return manager != null ? manager.getAdapter() : null;
    }

    private void doStartScan() {
        try {
            BluetoothAdapter adapter = adapter();
            if (adapter == null || !adapter.isEnabled()) { lastError = "bluetooth_off"; return; }
            if (scanner != null) doStopScan(); // starting twice would fail with SCAN_FAILED_ALREADY_STARTED
            scanner = adapter.getBluetoothLeScanner();
            if (scanner == null) { lastError = "bluetooth_off"; return; }
            synchronized (found) { found.clear(); }

            List<ScanFilter> filters = new ArrayList<>();
            filters.add(new ScanFilter.Builder().setServiceUuid(new ParcelUuid(CSC_SERVICE)).build());
            ScanSettings settings = new ScanSettings.Builder()
                    .setScanMode(ScanSettings.SCAN_MODE_LOW_LATENCY).build();
            scanner.startScan(filters, settings, scanCallback);
            state = STATE_SCANNING;
            lastError = "";
        } catch (SecurityException e) {
            lastError = "permission";
            Log.w(TAG, "startScan: missing permission", e);
        }
    }

    private void doStopScan() {
        try {
            if (scanner != null) scanner.stopScan(scanCallback);
        } catch (SecurityException | IllegalStateException e) {
            Log.w(TAG, "stopScan failed", e);
        }
        scanner = null;
        if (state == STATE_SCANNING) state = STATE_IDLE;
    }

    private final ScanCallback scanCallback = new ScanCallback() {
        @Override
        public void onScanResult(int callbackType, ScanResult result) {
            BluetoothDevice device = result.getDevice();
            String name = null;
            if (result.getScanRecord() != null) name = result.getScanRecord().getDeviceName();
            if (name == null || name.isEmpty()) name = device.getAddress();
            synchronized (found) { found.put(device.getAddress(), name); }
        }

        @Override
        public void onScanFailed(int errorCode) {
            lastError = "scan_failed_" + errorCode;
            state = STATE_IDLE;
        }
    };

    private void doConnect(String address) {
        doStopScan();
        closeGatt();
        targetAddress = address;
        wantConnection = true;
        try {
            BluetoothAdapter adapter = adapter();
            if (adapter == null || !adapter.isEnabled()) { lastError = "bluetooth_off"; state = STATE_IDLE; return; }
            BluetoothDevice device = adapter.getRemoteDevice(address);
            String name;
            synchronized (found) { name = found.get(address); }
            connectedName = name != null ? name : address;
            state = STATE_CONNECTING;
            gatt = device.connectGatt(context, false, gattCallback, BluetoothDevice.TRANSPORT_LE);
        } catch (SecurityException e) {
            lastError = "permission";
            state = STATE_IDLE;
        } catch (IllegalArgumentException e) {
            lastError = "bad_address";
            state = STATE_IDLE;
        }
    }

    private void doDisconnect() {
        wantConnection = false;
        main.removeCallbacksAndMessages(null);
        doStopScan();
        closeGatt();
        state = STATE_IDLE;
        measurements.clear();
    }

    private void closeGatt() {
        if (gatt == null) return;
        try {
            gatt.disconnect();
            gatt.close();
        } catch (SecurityException e) {
            Log.w(TAG, "close failed", e);
        }
        gatt = null;
    }

    private void scheduleReconnect() {
        if (!wantConnection || targetAddress == null) return;
        final String address = targetAddress;
        main.postDelayed(() -> { if (wantConnection) doConnect(address); }, RECONNECT_DELAY_MS);
    }

    private final BluetoothGattCallback gattCallback = new BluetoothGattCallback() {
        @Override
        public void onConnectionStateChange(final BluetoothGatt g, int status, final int newState) {
            main.post(() -> {
                if (g != gatt) return; // callback of an old connection
                try {
                    if (newState == BluetoothProfile.STATE_CONNECTED) {
                        g.discoverServices();
                    } else if (newState == BluetoothProfile.STATE_DISCONNECTED) {
                        closeGatt();
                        state = wantConnection ? STATE_CONNECTING : STATE_IDLE;
                        scheduleReconnect(); // sensors fall asleep when you stop pedalling
                    }
                } catch (SecurityException e) {
                    lastError = "permission";
                }
            });
        }

        @Override
        public void onServicesDiscovered(final BluetoothGatt g, int status) {
            main.post(() -> {
                if (g != gatt) return;
                BluetoothGattService service = g.getService(CSC_SERVICE);
                BluetoothGattCharacteristic ch = service != null ? service.getCharacteristic(CSC_MEASUREMENT) : null;
                if (ch == null) {
                    lastError = "no_csc_service";
                    closeGatt();
                    state = STATE_IDLE;
                    return;
                }
                try {
                    g.setCharacteristicNotification(ch, true);
                    BluetoothGattDescriptor cccd = ch.getDescriptor(CCCD);
                    if (cccd != null) {
                        // Deprecated in API 33 but still works there and on all older versions
                        cccd.setValue(BluetoothGattDescriptor.ENABLE_NOTIFICATION_VALUE);
                        g.writeDescriptor(cccd);
                    }
                    state = STATE_CONNECTED;
                    lastError = "";
                } catch (SecurityException e) {
                    lastError = "permission";
                }
            });
        }

        // Android 13+ (API 33) calls this overload. No @Override, so it also compiles against older SDKs.
        public void onCharacteristicChanged(BluetoothGatt g, BluetoothGattCharacteristic ch, byte[] value) {
            push(ch, value);
        }

        // Android 12 and older
        @Override
        @SuppressWarnings("deprecation")
        public void onCharacteristicChanged(BluetoothGatt g, BluetoothGattCharacteristic ch) {
            push(ch, ch.getValue());
        }
    };

    private void push(BluetoothGattCharacteristic ch, byte[] value) {
        if (value == null || !CSC_MEASUREMENT.equals(ch.getUuid())) return;
        StringBuilder sb = new StringBuilder(value.length * 2);
        for (byte b : value) sb.append(String.format("%02x", b & 0xff));
        measurements.add(sb.toString());
        while (measurements.size() > MAX_QUEUED) measurements.poll();
    }
}
