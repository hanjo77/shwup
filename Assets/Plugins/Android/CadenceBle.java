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
import android.bluetooth.le.ScanRecord;
import android.bluetooth.le.ScanResult;
import android.bluetooth.le.ScanSettings;
import android.content.Context;
import android.os.Handler;
import android.os.Looper;
import android.os.ParcelUuid;
import android.util.Log;

import java.util.ArrayDeque;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;
import java.util.concurrent.ConcurrentLinkedQueue;

/**
 * Small Bluetooth Low Energy client for bike cadence sensors. Used by CadenceSensor.cs on Android / Meta Quest.
 *
 * - Standard sensors use the "Cycling Speed and Cadence" profile (service 0x1816, measurement 0x2A5B).
 *   Their packets go to the measurement queue and are decoded in C# (CscParser).
 * - For any other device (e.g. a sensor with its own protocol) the plugin subscribes to every characteristic
 *   that can notify and hands over all packets as "uuid hex" to the raw queue, together with a list of its
 *   services (getServiceDump). C# writes them to a log file, so the protocol can be worked out.
 *
 * Unity calls the public methods from its own thread; all Bluetooth work is posted to the Android main thread.
 * Unity polls the results every frame, so no callbacks into C# are needed.
 */
public class CadenceBle {
    private static final String TAG = "ShwupCadence";

    static final UUID CSC_SERVICE = UUID.fromString("00001816-0000-1000-8000-00805f9b34fb");
    static final UUID CSC_MEASUREMENT = UUID.fromString("00002a5b-0000-1000-8000-00805f9b34fb");
    static final UUID CCCD = UUID.fromString("00002902-0000-1000-8000-00805f9b34fb");
    static final UUID DEVICE_INFO = UUID.fromString("0000180a-0000-1000-8000-00805f9b34fb");
    // VirZOOM VZ-S sensor: vendor service + characteristics, named as in the VZfit app
    static final UUID VZ_SERVICE = UUID.fromString("6b623db8-5f53-40c1-ace1-4a965e3b655c");
    static final UUID VZ_DEVICE_DATA = UUID.fromString("43a1e71b-8e1f-4c20-84d1-f3ebc61de463"); // read
    static final UUID VZ_CMD = UUID.fromString("6fba5c80-5876-4815-9167-26d19aaa25ec");         // write/indicate
    static final UUID VZ_DATA = UUID.fromString("8ae8c95d-e52e-486d-87b9-f28b5e28f5fc");         // write/notify (motion)
    static final UUID VZ_CMD_RESPONSE = UUID.fromString("8ae8c95d-e52e-486d-87b9-f28b5e28f101"); // read/notify
    // Benign command the app sends on the command characteristic; NOT an OTA/firmware command
    static final byte VZ_CMD_GET_TIMER_STAMP = 0x14;

    // Keep in sync with CadenceSensor.cs
    public static final int STATE_IDLE = 0;
    public static final int STATE_SCANNING = 1;
    public static final int STATE_CONNECTING = 2;
    /** Connected to a standard CSC sensor. */
    public static final int STATE_CONNECTED = 3;
    /** Connected, but the device has no CSC service: only raw packets are recorded. */
    public static final int STATE_CONNECTED_UNKNOWN = 4;

    private static final long RECONNECT_DELAY_MS = 2000;
    /** Unknown devices: how often readable characteristics are polled (only changes are logged). */
    private static final long PROBE_INTERVAL_MS = 500;
    private static final int MAX_QUEUED = 256;

    private static class Found {
        String name;
        int rssi;
        boolean csc;
        String services = "";
    }

    private final Context context;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ConcurrentLinkedQueue<String> measurements = new ConcurrentLinkedQueue<>();
    private final ConcurrentLinkedQueue<String> rawPackets = new ConcurrentLinkedQueue<>();
    private final Map<String, Found> found = new LinkedHashMap<>(); // address -> info
    private final ArrayDeque<Runnable> gattOps = new ArrayDeque<>(); // BLE allows only one operation at a time
    private boolean gattBusy;
    private final List<BluetoothGattCharacteristic> probeReads = new java.util.ArrayList<>();
    private final Map<UUID, String> lastRead = new java.util.HashMap<>();

    private volatile int state = STATE_IDLE;
    private volatile String lastError = "";
    private volatile String connectedName = "";
    private volatile String serviceDump = "";
    private volatile int seenDevices;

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

    /** Services and characteristics of the connected device, one per line (for the log file). */
    public String getServiceDump() { return serviceDump; }

    /** Number of Bluetooth devices seen in the current scan, named or not (shows that scanning works at all). */
    public int getSeenDeviceCount() { return seenDevices; }

    public boolean isBluetoothEnabled() {
        BluetoothAdapter adapter = adapter();
        return adapter != null && adapter.isEnabled();
    }

    public boolean isBluetoothSupported() { return adapter() != null; }

    /**
     * Named devices (and every device with the CSC service) seen while scanning,
     * one per line: "address \t name \t rssi \t csc(0/1) \t advertised service UUIDs".
     */
    public String getFoundDevices() {
        StringBuilder sb = new StringBuilder();
        synchronized (found) {
            for (Map.Entry<String, Found> e : found.entrySet()) {
                Found f = e.getValue();
                sb.append(e.getKey()).append('\t').append(f.name).append('\t').append(f.rssi).append('\t')
                  .append(f.csc ? '1' : '0').append('\t').append(f.services).append('\n');
            }
        }
        return sb.toString();
    }

    /** Oldest unread CSC measurement as hex string, or null when there is none. */
    public String pollMeasurement() { return measurements.poll(); }

    /** Oldest unread raw packet of a non-CSC device as "characteristicUuid hex", or null. */
    public String pollRawPacket() { return rawPackets.poll(); }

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

    // ------------------------------------------------------------------ scanning (main thread)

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
            synchronized (seen) { seen.clear(); }
            seenDevices = 0;

            // No filter on purpose: some sensors do not advertise the CSC service (or use their own protocol)
            ScanSettings settings = new ScanSettings.Builder()
                    .setScanMode(ScanSettings.SCAN_MODE_LOW_LATENCY).build();
            scanner.startScan(null, settings, scanCallback);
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

    private final java.util.Set<String> seen = new java.util.HashSet<>();

    private final ScanCallback scanCallback = new ScanCallback() {
        @Override
        public void onScanResult(int callbackType, ScanResult result) {
            BluetoothDevice device = result.getDevice();
            String address = device.getAddress();
            synchronized (seen) {
                if (seen.add(address)) seenDevices = seen.size();
            }

            ScanRecord record = result.getScanRecord();
            String name = record != null ? record.getDeviceName() : null;
            boolean csc = false;
            StringBuilder services = new StringBuilder();
            if (record != null && record.getServiceUuids() != null) {
                for (ParcelUuid uuid : record.getServiceUuids()) {
                    if (CSC_SERVICE.equals(uuid.getUuid())) csc = true;
                    if (services.length() > 0) services.append(',');
                    services.append(shortUuid(uuid.getUuid()));
                }
            }
            // Far away anonymous devices (phones, beacons ...) are noise; a nearby one could be a sensor without a name
            if ((name == null || name.isEmpty()) && !csc && result.getRssi() < -70) return;

            synchronized (found) {
                Found f = found.get(address);
                if (f == null) { f = new Found(); found.put(address, f); }
                if (name != null && !name.isEmpty()) f.name = name;
                if (f.name == null) f.name = address;
                f.rssi = result.getRssi();
                f.csc |= csc;
                if (services.length() > 0) f.services = services.toString();
            }
        }

        @Override
        public void onScanFailed(int errorCode) {
            lastError = "scan_failed_" + errorCode;
            state = STATE_IDLE;
        }
    };

    // ------------------------------------------------------------------ connection (main thread)

    private void doConnect(String address) {
        doStopScan();
        closeGatt();
        synchronized (seen) { seen.clear(); }
        targetAddress = address;
        wantConnection = true;
        try {
            BluetoothAdapter adapter = adapter();
            if (adapter == null || !adapter.isEnabled()) { lastError = "bluetooth_off"; state = STATE_IDLE; return; }
            BluetoothDevice device = adapter.getRemoteDevice(address);
            String name;
            synchronized (found) {
                Found f = found.get(address);
                name = f != null ? f.name : null;
            }
            if (name == null) name = device.getName();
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
        rawPackets.clear();
    }

    private void closeGatt() {
        gattOps.clear();
        gattBusy = false;
        probeReads.clear();
        lastRead.clear();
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

    /** Queues a GATT operation; the next one starts when the previous one reports back. */
    private void enqueue(Runnable op) {
        gattOps.add(op);
        if (!gattBusy) nextOp();
    }

    private void nextOp() {
        Runnable op = gattOps.poll();
        gattBusy = op != null;
        if (op == null) return;
        try {
            op.run();
        } catch (SecurityException e) {
            lastError = "permission";
            gattBusy = false;
        }
    }

    private void subscribe(final BluetoothGatt g, final BluetoothGattCharacteristic ch) {
        enqueue(() -> {
            g.setCharacteristicNotification(ch, true);
            BluetoothGattDescriptor cccd = ch.getDescriptor(CCCD);
            if (cccd == null) { main.post(this::nextOp); return; }
            boolean indicate = (ch.getProperties() & BluetoothGattCharacteristic.PROPERTY_NOTIFY) == 0;
            // Deprecated in API 33 but still works there and on all older versions
            cccd.setValue(indicate ? BluetoothGattDescriptor.ENABLE_INDICATION_VALUE
                                   : BluetoothGattDescriptor.ENABLE_NOTIFICATION_VALUE);
            if (!g.writeDescriptor(cccd)) main.post(this::nextOp);
        });
    }

    private void read(final BluetoothGatt g, final BluetoothGattCharacteristic ch) {
        enqueue(() -> { if (!g.readCharacteristic(ch)) main.post(this::nextOp); });
    }

    private void writeChar(final BluetoothGatt g, final BluetoothGattCharacteristic ch, final byte[] value) {
        enqueue(() -> {
            ch.setValue(value);
            boolean noResponse = (ch.getProperties() & BluetoothGattCharacteristic.PROPERTY_WRITE_NO_RESPONSE) != 0;
            ch.setWriteType(noResponse ? BluetoothGattCharacteristic.WRITE_TYPE_NO_RESPONSE
                                       : BluetoothGattCharacteristic.WRITE_TYPE_DEFAULT);
            pushNote("write " + ch.getUuid() + ' ' + hex(value));
            if (!g.writeCharacteristic(ch)) main.post(this::nextOp);
        });
    }

    private void onServices(BluetoothGatt g) {
        BluetoothGattService csc = g.getService(CSC_SERVICE);
        BluetoothGattCharacteristic measurement = csc != null ? csc.getCharacteristic(CSC_MEASUREMENT) : null;

        // Describe the device for the log file: services, characteristics and what they can do
        StringBuilder dump = new StringBuilder();
        List<BluetoothGattService> services = g.getServices();
        for (BluetoothGattService s : services) {
            dump.append("service ").append(s.getUuid()).append('\n');
            for (BluetoothGattCharacteristic ch : s.getCharacteristics())
                dump.append("  char ").append(ch.getUuid()).append(' ').append(props(ch.getProperties())).append('\n');
        }
        serviceDump = dump.toString();

        if (measurement != null) {
            subscribe(g, measurement);
            state = STATE_CONNECTED;
            return;
        }

        try {
            pushNote("bond state " + g.getDevice().getBondState() + " (10 none, 11 bonding, 12 bonded)");
        } catch (SecurityException e) {
            Log.w(TAG, "bond state", e);
        }

        // VirZOOM VZ-S: it does not stream from a plain notification subscription. The VZfit app
        // enables notifications on the motion characteristic AND the command characteristic, reads
        // the device-data characteristic, then sends GET_TIMER_STAMP on the command characteristic.
        // Only after that does the sensor start streaming. We reproduce exactly that sequence.
        // The only write is GET_TIMER_STAMP on the command characteristic (0x6fba5c80); nothing is
        // written to the command-data characteristic, which is the firmware-update channel.
        BluetoothGattService vz = g.getService(VZ_SERVICE);
        if (vz != null) {
            BluetoothGattCharacteristic vzData = vz.getCharacteristic(VZ_DATA);
            BluetoothGattCharacteristic vzCmd = vz.getCharacteristic(VZ_CMD);
            BluetoothGattCharacteristic vzDeviceData = vz.getCharacteristic(VZ_DEVICE_DATA);
            if (vzData != null) {
                pushNote("VZ-S sensor: running the VZfit connection sequence");
                subscribe(g, vzData);
                if (vzCmd != null) subscribe(g, vzCmd);
                if (vzDeviceData != null) read(g, vzDeviceData);
                if (vzCmd != null) writeChar(g, vzCmd, new byte[] { VZ_CMD_GET_TIMER_STAMP });
                state = STATE_CONNECTED_UNKNOWN;
                return; // no generic probing: extra reads disturb this sensor
            }
        }

        // Unknown protocol: read the device information, listen to everything that can notify and
        // poll every readable characteristic of the vendor services (some sensors only update a value).
        // Nothing is written to the device apart from the standard notification switches (CCCD).
        probeReads.clear();
        for (BluetoothGattService s : services) {
            boolean vendor = !isSigUuid(s.getUuid());
            for (BluetoothGattCharacteristic ch : s.getCharacteristics()) {
                int p = ch.getProperties();
                boolean readable = (p & BluetoothGattCharacteristic.PROPERTY_READ) != 0;
                if (DEVICE_INFO.equals(s.getUuid()) && readable) read(g, ch);
                if ((p & (BluetoothGattCharacteristic.PROPERTY_NOTIFY | BluetoothGattCharacteristic.PROPERTY_INDICATE)) != 0)
                    subscribe(g, ch);
                if (vendor && readable) probeReads.add(ch);
            }
        }
        state = STATE_CONNECTED_UNKNOWN;
        main.postDelayed(probeTick, PROBE_INTERVAL_MS);
    }

    private final Runnable probeTick = new Runnable() {
        @Override
        public void run() {
            BluetoothGatt g = gatt;
            if (g == null || state != STATE_CONNECTED_UNKNOWN) return;
            if (!gattBusy && gattOps.isEmpty())
                for (BluetoothGattCharacteristic ch : probeReads) read(g, ch);
            main.postDelayed(this, PROBE_INTERVAL_MS);
        }
    };

    private static boolean isSigUuid(UUID uuid) {
        String s = uuid.toString();
        return s.startsWith("0000") && s.endsWith("-0000-1000-8000-00805f9b34fb");
    }

    private final BluetoothGattCallback gattCallback = new BluetoothGattCallback() {
        @Override
        public void onConnectionStateChange(final BluetoothGatt g, int status, final int newState) {
            main.post(() -> {
                if (g != gatt) return; // callback of an old connection
                try {
                    pushNote("connection state " + newState + " status " + status + " (2 connected, 0 disconnected)");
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
                lastError = "";
                onServices(g);
            });
        }

        @Override
        public void onCharacteristicWrite(BluetoothGatt g, BluetoothGattCharacteristic ch, int status) {
            pushNote("write " + ch.getUuid() + " status " + status);
            main.post(CadenceBle.this::nextOp);
        }

        @Override
        public void onDescriptorWrite(BluetoothGatt g, BluetoothGattDescriptor d, int status) {
            // status 0 = ok; 5/15 = the device wants pairing/encryption, other values = refused
            pushNote("subscribe " + d.getCharacteristic().getUuid() + " status " + status);
            main.post(CadenceBle.this::nextOp);
        }

        @Override
        @SuppressWarnings("deprecation")
        public void onCharacteristicRead(BluetoothGatt g, BluetoothGattCharacteristic ch, int status) {
            onRead(ch, ch.getValue(), status);
        }

        // Android 13+ (API 33) calls these overloads. No @Override, so they also compile against older SDKs.
        public void onCharacteristicRead(BluetoothGatt g, BluetoothGattCharacteristic ch, byte[] value, int status) {
            onRead(ch, value, status);
        }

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

    /** Logs a read value, but only when it differs from the last read of the same characteristic. */
    private void onRead(BluetoothGattCharacteristic ch, byte[] value, int status) {
        String text = status == 0 && value != null ? hex(value) : "failed status " + status;
        synchronized (lastRead) {
            if (!text.equals(lastRead.put(ch.getUuid(), text))) rawPackets.add("read " + ch.getUuid() + ' ' + text);
        }
        main.post(this::nextOp);
    }

    private void pushNote(String note) {
        rawPackets.add("# " + note);
    }

    private void push(BluetoothGattCharacteristic ch, byte[] value) {
        if (value == null) return;
        if (CSC_MEASUREMENT.equals(ch.getUuid())) {
            measurements.add(hex(value));
            while (measurements.size() > MAX_QUEUED) measurements.poll();
        } else {
            pushRaw(ch.getUuid().toString(), value);
        }
    }

    private void pushRaw(String what, byte[] value) {
        if (value == null) return;
        rawPackets.add(what + ' ' + hex(value));
        while (rawPackets.size() > MAX_QUEUED) rawPackets.poll();
    }

    private static String hex(byte[] value) {
        StringBuilder sb = new StringBuilder(value.length * 2);
        for (byte b : value) sb.append(String.format("%02x", b & 0xff));
        return sb.toString();
    }

    /** "0x1816" for Bluetooth SIG UUIDs, the full UUID otherwise. */
    private static String shortUuid(UUID uuid) {
        String s = uuid.toString();
        if (s.endsWith("-0000-1000-8000-00805f9b34fb") && s.startsWith("0000")) return "0x" + s.substring(4, 8);
        return s;
    }

    private static String props(int p) {
        StringBuilder sb = new StringBuilder("[");
        if ((p & BluetoothGattCharacteristic.PROPERTY_READ) != 0) sb.append("read ");
        if ((p & BluetoothGattCharacteristic.PROPERTY_WRITE) != 0) sb.append("write ");
        if ((p & BluetoothGattCharacteristic.PROPERTY_WRITE_NO_RESPONSE) != 0) sb.append("write-nr ");
        if ((p & BluetoothGattCharacteristic.PROPERTY_NOTIFY) != 0) sb.append("notify ");
        if ((p & BluetoothGattCharacteristic.PROPERTY_INDICATE) != 0) sb.append("indicate ");
        return sb.toString().trim() + "]";
    }
}
