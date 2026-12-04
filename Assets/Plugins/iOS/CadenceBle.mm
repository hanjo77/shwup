// Bluetooth LE client for cadence sensors on iOS (CoreBluetooth), the iOS twin of
// Assets/Plugins/Android/CadenceBle.java. Same contract, so CadenceSensor.cs uses both the same way:
// - scan for everything, list named devices and devices with the "Cycling Speed and Cadence" service (0x1816)
// - connect to one, subscribe to the CSC measurement (0x2A5B) and queue each packet as a hex string
// - devices without CSC: subscribe to everything that notifies and queue the packets for the log file
// Unity calls these functions on its main thread; CoreBluetooth calls back on the main queue too.
// iOS identifies a device by a per-phone UUID instead of a MAC address; it is used as the "address".

#import <Foundation/Foundation.h>
#import <CoreBluetooth/CoreBluetooth.h>

static const int kStateIdle = 0, kStateScanning = 1, kStateConnecting = 2, kStateConnected = 3, kStateConnectedUnknown = 4;
static const NSUInteger kMaxQueued = 256;

@interface ShwupFound : NSObject
@property (nonatomic, strong) CBPeripheral *peripheral;
@property (nonatomic, copy) NSString *name;
@property (nonatomic) int rssi;
@property (nonatomic) BOOL csc;
@property (nonatomic, copy) NSString *services;
@end
@implementation ShwupFound
@end

@interface ShwupCadenceBle : NSObject <CBCentralManagerDelegate, CBPeripheralDelegate>
@property (nonatomic, strong) CBCentralManager *central;
@property (nonatomic, strong) CBPeripheral *peripheral;
@property (nonatomic, strong) NSMutableDictionary<NSString *, ShwupFound *> *found;
@property (nonatomic, strong) NSMutableSet<NSString *> *seen;
@property (nonatomic, strong) NSMutableArray<NSString *> *measurements;
@property (nonatomic, strong) NSMutableArray<NSString *> *rawPackets;
@property (nonatomic, copy) NSString *lastError;
@property (nonatomic, copy) NSString *connectedName;
@property (nonatomic, copy) NSString *serviceDump;
@property (nonatomic, copy) NSString *targetId;
@property (nonatomic) int state;
@property (nonatomic) BOOL wantScan;
@property (nonatomic) BOOL wantConnection;
@property (nonatomic) NSInteger pendingServices;
@end

static CBUUID *CscService() { return [CBUUID UUIDWithString:@"1816"]; }
static CBUUID *CscMeasurement() { return [CBUUID UUIDWithString:@"2A5B"]; }

static NSString *Hex(NSData *data)
{
    const unsigned char *b = (const unsigned char *)data.bytes;
    NSMutableString *s = [NSMutableString stringWithCapacity:data.length * 2];
    for (NSUInteger i = 0; i < data.length; i++) [s appendFormat:@"%02x", b[i]];
    return s;
}

@implementation ShwupCadenceBle

+ (instancetype)shared
{
    static ShwupCadenceBle *instance;
    static dispatch_once_t once;
    dispatch_once(&once, ^{ instance = [ShwupCadenceBle new]; });
    return instance;
}

- (instancetype)init
{
    if ((self = [super init]))
    {
        _found = [NSMutableDictionary new];
        _seen = [NSMutableSet new];
        _measurements = [NSMutableArray new];
        _rawPackets = [NSMutableArray new];
        _lastError = @"";
        _connectedName = @"";
        _serviceDump = @"";
        // Creating the manager shows the Bluetooth permission dialog the first time (text: NSBluetoothAlwaysUsageDescription)
        _central = [[CBCentralManager alloc] initWithDelegate:self queue:nil
                                                      options:@{ CBCentralManagerOptionShowPowerAlertKey: @NO }];
    }
    return self;
}

- (void)push:(NSString *)item into:(NSMutableArray *)queue
{
    @synchronized (queue)
    {
        [queue addObject:item];
        while (queue.count > kMaxQueued) [queue removeObjectAtIndex:0];
    }
}

- (NSString *)pop:(NSMutableArray *)queue
{
    @synchronized (queue)
    {
        if (queue.count == 0) return nil;
        NSString *item = queue[0];
        [queue removeObjectAtIndex:0];
        return item;
    }
}

// ------------------------------------------------------------------ state

- (void)centralManagerDidUpdateState:(CBCentralManager *)central
{
    switch (central.state)
    {
        case CBManagerStatePoweredOn:
            self.lastError = @"";
            if (self.wantConnection && self.targetId) [self connect:self.targetId];
            else if (self.wantScan) [self startScan];
            break;
        case CBManagerStateUnauthorized:
            self.lastError = @"permission";
            self.state = kStateIdle;
            break;
        case CBManagerStatePoweredOff:
            self.lastError = @"bluetooth_off";
            self.state = kStateIdle;
            break;
        case CBManagerStateUnsupported:
            self.lastError = @"unsupported";
            self.state = kStateIdle;
            break;
        default: // unknown / resetting: wait for the next update
            break;
    }
}

- (BOOL)isEnabled
{
    // Still unknown right after start: report "on", the real answer comes as lastError
    CBManagerState s = self.central.state;
    return s == CBManagerStatePoweredOn || s == CBManagerStateUnknown || s == CBManagerStateResetting;
}

// ------------------------------------------------------------------ scanning

- (void)startScan
{
    self.lastError = @"";
    self.wantScan = YES;
    if (self.central.state != CBManagerStatePoweredOn)
    {
        // Already known to be off / not allowed: report it again (a retry clears lastError above)
        if (self.central.state != CBManagerStateUnknown && self.central.state != CBManagerStateResetting)
            [self centralManagerDidUpdateState:self.central];
        return; // otherwise it starts from centralManagerDidUpdateState
    }
    @synchronized (self.found) { [self.found removeAllObjects]; }
    [self.seen removeAllObjects];
    // Duplicates on: keeps the signal strength up to date while the list is shown
    [self.central scanForPeripheralsWithServices:nil options:@{ CBCentralManagerScanOptionAllowDuplicatesKey: @YES }];
    self.state = kStateScanning;
}

- (void)stopScan
{
    self.wantScan = NO;
    if (self.central.isScanning) [self.central stopScan];
    if (self.state == kStateScanning) self.state = kStateIdle;
}

- (void)centralManager:(CBCentralManager *)central didDiscoverPeripheral:(CBPeripheral *)peripheral
     advertisementData:(NSDictionary<NSString *, id> *)ad RSSI:(NSNumber *)RSSI
{
    NSString *address = peripheral.identifier.UUIDString;
    [self.seen addObject:address];

    NSString *name = ad[CBAdvertisementDataLocalNameKey];
    if (name.length == 0) name = peripheral.name;
    BOOL csc = NO;
    NSMutableArray<NSString *> *services = [NSMutableArray new];
    for (CBUUID *uuid in ad[CBAdvertisementDataServiceUUIDsKey])
    {
        if ([uuid isEqual:CscService()]) csc = YES;
        [services addObject:uuid.UUIDString.length == 4 ? [@"0x" stringByAppendingString:uuid.UUIDString] : uuid.UUIDString];
    }
    int rssi = RSSI.intValue;
    if (rssi == 127) return; // "not available"
    // Far away anonymous devices (phones, beacons ...) are noise; a nearby one could be a sensor without a name
    if (name.length == 0 && !csc && rssi < -70) return;

    @synchronized (self.found)
    {
        ShwupFound *f = self.found[address];
        if (!f) { f = [ShwupFound new]; self.found[address] = f; }
        f.peripheral = peripheral; // keep a strong reference, CoreBluetooth needs it to connect later
        if (name.length > 0) f.name = name;
        if (!f.name) f.name = address;
        f.rssi = rssi;
        f.csc |= csc;
        if (services.count > 0) f.services = [services componentsJoinedByString:@","];
    }
}

- (NSString *)foundDevices
{
    NSMutableString *s = [NSMutableString new];
    @synchronized (self.found)
    {
        for (NSString *address in self.found)
        {
            ShwupFound *f = self.found[address];
            NSString *name = [[f.name stringByReplacingOccurrencesOfString:@"\t" withString:@" "]
                                      stringByReplacingOccurrencesOfString:@"\n" withString:@" "];
            [s appendFormat:@"%@\t%@\t%d\t%d\t%@\n", address, name, f.rssi, f.csc ? 1 : 0, f.services ?: @""];
        }
    }
    return s;
}

// ------------------------------------------------------------------ connection

- (void)connect:(NSString *)address
{
    self.lastError = @"";
    self.targetId = address;
    self.wantConnection = YES;
    if (self.central.state != CBManagerStatePoweredOn) { self.state = kStateConnecting; return; } // continues on power on
    [self stopScan];
    [self closePeripheral];

    CBPeripheral *p = nil;
    NSString *name = nil;
    @synchronized (self.found)
    {
        ShwupFound *f = self.found[address];
        p = f.peripheral;
        name = f.name;
    }
    if (!p)
    {
        // Remembered from an earlier start: ask iOS for it by its identifier
        NSUUID *uuid = [[NSUUID alloc] initWithUUIDString:address];
        if (!uuid) { self.lastError = @"bad_address"; self.state = kStateIdle; return; }
        p = [self.central retrievePeripheralsWithIdentifiers:@[ uuid ]].firstObject;
        if (!p)
        {
            // Not known to this phone (e.g. an Android address): search for it instead
            self.wantConnection = NO;
            [self startScan];
            return;
        }
    }
    self.peripheral = p;
    p.delegate = self;
    self.connectedName = name ?: (p.name ?: address);
    self.state = kStateConnecting;
    [self.central connectPeripheral:p options:nil];
}

- (void)disconnect
{
    self.wantConnection = NO;
    [self stopScan];
    [self closePeripheral];
    self.state = kStateIdle;
    @synchronized (self.measurements) { [self.measurements removeAllObjects]; }
    @synchronized (self.rawPackets) { [self.rawPackets removeAllObjects]; }
}

- (void)closePeripheral
{
    if (self.peripheral)
    {
        self.peripheral.delegate = nil;
        [self.central cancelPeripheralConnection:self.peripheral];
    }
    self.peripheral = nil;
}

- (void)scheduleReconnect
{
    if (!self.wantConnection || !self.targetId) return;
    NSString *address = self.targetId;
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(2 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        if (self.wantConnection && [self.targetId isEqualToString:address]) [self connect:address];
    });
}

- (void)centralManager:(CBCentralManager *)central didConnectPeripheral:(CBPeripheral *)peripheral
{
    if (peripheral != self.peripheral) return;
    [peripheral discoverServices:nil];
}

- (void)centralManager:(CBCentralManager *)central didFailToConnectPeripheral:(CBPeripheral *)peripheral error:(NSError *)error
{
    if (peripheral != self.peripheral) return;
    self.state = kStateConnecting;
    [self scheduleReconnect];
}

- (void)centralManager:(CBCentralManager *)central didDisconnectPeripheral:(CBPeripheral *)peripheral error:(NSError *)error
{
    if (peripheral != self.peripheral) return;
    // Sensor asleep or out of range: keep trying while the game wants it
    self.state = self.wantConnection ? kStateConnecting : kStateIdle;
    [self scheduleReconnect];
}

- (void)peripheral:(CBPeripheral *)peripheral didDiscoverServices:(NSError *)error
{
    self.pendingServices = peripheral.services.count;
    if (self.pendingServices == 0) { [self servicesReady:peripheral]; return; }
    for (CBService *s in peripheral.services) [peripheral discoverCharacteristics:nil forService:s];
}

- (void)peripheral:(CBPeripheral *)peripheral didDiscoverCharacteristicsForService:(CBService *)service error:(NSError *)error
{
    if (--self.pendingServices <= 0) [self servicesReady:peripheral];
}

/// All services and characteristics are known: subscribe to the cadence measurement, or record everything for unknown devices.
- (void)servicesReady:(CBPeripheral *)peripheral
{
    NSMutableString *dump = [NSMutableString new];
    CBCharacteristic *measurement = nil;
    for (CBService *s in peripheral.services)
    {
        [dump appendFormat:@"service %@\n", s.UUID.UUIDString];
        for (CBCharacteristic *ch in s.characteristics)
        {
            [dump appendFormat:@"  char %@ props 0x%lx\n", ch.UUID.UUIDString, (unsigned long)ch.properties];
            if ([s.UUID isEqual:CscService()] && [ch.UUID isEqual:CscMeasurement()]) measurement = ch;
        }
    }
    self.serviceDump = dump;

    if (measurement)
    {
        [peripheral setNotifyValue:YES forCharacteristic:measurement];
        self.state = kStateConnected;
        return;
    }
    // Unknown protocol: only listen (nothing is written to the device), the packets go to the log file
    for (CBService *s in peripheral.services)
        for (CBCharacteristic *ch in s.characteristics)
            if (ch.properties & (CBCharacteristicPropertyNotify | CBCharacteristicPropertyIndicate))
                [peripheral setNotifyValue:YES forCharacteristic:ch];
    self.state = kStateConnectedUnknown;
}

- (void)peripheral:(CBPeripheral *)peripheral didUpdateValueForCharacteristic:(CBCharacteristic *)ch error:(NSError *)error
{
    if (error || !ch.value) return;
    if ([ch.UUID isEqual:CscMeasurement()]) [self push:Hex(ch.value) into:self.measurements];
    else [self push:[NSString stringWithFormat:@"notify %@ %@", ch.UUID.UUIDString, Hex(ch.value)] into:self.rawPackets];
}

@end

// ------------------------------------------------------------------ C interface for Unity (DllImport "__Internal")

// Unity frees returned strings with free(), so they must come from malloc
static char *CopyString(NSString *s)
{
    if (!s) return NULL;
    const char *utf8 = s.UTF8String;
    char *copy = (char *)malloc(strlen(utf8) + 1);
    strcpy(copy, utf8);
    return copy;
}

extern "C"
{
    bool shwup_ble_is_supported() { return [ShwupCadenceBle shared].central.state != CBManagerStateUnsupported; }
    bool shwup_ble_is_enabled() { return [[ShwupCadenceBle shared] isEnabled]; }
    void shwup_ble_start_scan() { [[ShwupCadenceBle shared] startScan]; }
    void shwup_ble_connect(const char *address) { [[ShwupCadenceBle shared] connect:[NSString stringWithUTF8String:address ?: ""]]; }
    void shwup_ble_disconnect() { [[ShwupCadenceBle shared] disconnect]; }
    int shwup_ble_get_state() { return [ShwupCadenceBle shared].state; }
    int shwup_ble_get_seen_device_count() { return (int)[ShwupCadenceBle shared].seen.count; }
    char *shwup_ble_get_last_error() { return CopyString([ShwupCadenceBle shared].lastError); }
    char *shwup_ble_get_connected_name() { return CopyString([ShwupCadenceBle shared].connectedName); }
    char *shwup_ble_get_service_dump() { return CopyString([ShwupCadenceBle shared].serviceDump); }
    char *shwup_ble_get_found_devices() { return CopyString([[ShwupCadenceBle shared] foundDevices]); }
    char *shwup_ble_poll_measurement() { ShwupCadenceBle *b = [ShwupCadenceBle shared]; return CopyString([b pop:b.measurements]); }
    char *shwup_ble_poll_raw_packet() { ShwupCadenceBle *b = [ShwupCadenceBle shared]; return CopyString([b pop:b.rawPackets]); }
}
