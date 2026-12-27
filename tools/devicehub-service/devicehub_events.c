/* Event queue and exclusive routing for the patched Device Hub service. */
typedef unsigned int u32;
typedef unsigned short u16;
typedef unsigned char u8;
typedef void *H;

#define INVALID_HANDLE ((H)-1)
#define GENERIC_READ 0x80000000u
#define GENERIC_WRITE 0x40000000u
#define OPEN_EXISTING 3
#define CREATE_ALWAYS 2
#define FILE_SHARE_ALL 7
#define HKLM ((H)0x80000002u)

#define MAX_DEVICES 64
#define RETAINED_EVENTS 64
#define STATE_MAGIC 0x3145474Eu
#define LOW_BATTERY 20
#define UNKNOWN_BATTERY (-1)
#define MAX_TRIGGER_RETRIES 3

#define LOCAL_ROOT L"C:\\Data\\Users\\DefApps\\APPDATA\\Local\\Packages\\NokiaGadgets.Uwp_x0pjpdht0k6c4\\LocalState\\"
#define MAILBOX L"C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets\\"

typedef struct {
    H (*CreateFileW)(const u16 *, u32, u32, void *, u32, u32, H);
    int (*ReadFile)(H, void *, u32, u32 *, void *);
    int (*CloseHandle)(H);
    H (*FindFirstFileW)(const u16 *, void *);
    int (*FindNextFileW)(H, void *);
    int (*FindClose)(H);
    int (*DeleteFileW)(const u16 *);
    H (*LoadLibraryExW)(const u16 *, H, u32);
    void *(*GetProcAddress)(H, const char *);
    long (*RegOpenKeyExW)(H, const u16 *, u32, u32, H *);
    long (*RegQueryValueExW)(H, const u16 *, u32 *, u32 *, u8 *, u32 *);
    long (*RegCloseKey)(H);
    void (*GetSystemTimeAsFileTime)(u32 *);
    int (*RaiseTrigger)(const u16 *);
    int (*IsModern)(void);
    void (*SetAumid)(const u16 *);
} Api;

typedef struct {
    char address[20];
    char name[128];
    int connected;
    int battery;
    int charging;
    int lowBattery;
} Device;

typedef struct {
    u32 magic;
    u32 sequence;
    u32 initialized;
    u32 count;
    Device devices[MAX_DEVICES];
} State;

static State state;
static Device current;
static char fileBuffer[4096];
static char output[1024];
static u32 outputLength;
static u32 findData[160];
static u16 pathBuffer[400];
static u16 secondPath[400];
static int loaded;
static int wasLegacy;
static int pendingTrigger;
static int triggerRetries;
static int (*writeFile)(H, const void *, u32, u32 *, void *);
static int (*createDirectory)(const u16 *, void *);

static const u16 modernTrigger[] = L"NokiaGadgets.Background.DeviceHubEventTask";
static const u16 modernAumid[] = L"NokiaGadgets.Uwp_x0pjpdht0k6c4!App";
static const u16 legacyAumid[] = L"NokiaCorporation.DeviceHub_6d0q6r3z979nw!App";
static const u16 statePath[] = MAILBOX L"devicehub-state.bin";
static const u16 backupAumidPath[] = MAILBOX L"previous-aumid.bin";
static const u16 statusPath[] = MAILBOX L"devicehub-events-status.txt";
static const u16 mailboxEvents[] = MAILBOX L"devicehub-events";
static const u16 localEvents[] = LOCAL_ROOT L"devicehub-events";

static u32 length(const char *s) { u32 n = 0; while (s[n]) n++; return n; }

static int equal(const char *a, const char *b) {
    while (*a && *a == *b) { a++; b++; }
    return *a == *b;
}

static char lower(char c) { return c >= 'A' && c <= 'Z' ? (char)(c + 32) : c; }

static int equalKey(const char *a, u32 n, const char *key) {
    u32 i;
    for (i = 0; i < n; i++) {
        if (!key[i] || lower(a[i]) != lower(key[i])) return 0;
    }
    return key[n] == 0;
}

static void copy(char *dst, const char *src, u32 capacity) {
    u32 i = 0;
    while (i + 1 < capacity && src[i]) { dst[i] = src[i]; i++; }
    dst[i] = 0;
}

static void clear(void *p, u32 n) {
    volatile u8 *b = (volatile u8 *)p;
    while (n--) *b++ = 0;
}

static void assign(Device *dst, const Device *src) {
    u32 i;
    volatile u8 *d = (volatile u8 *)dst;
    const u8 *s = (const u8 *)src;
    for (i = 0; i < sizeof(Device); i++) d[i] = s[i];
}

static int wequal(const u16 *a, const u16 *b) {
    while (*a && *a == *b) { a++; b++; }
    return *a == *b;
}

static void join(u16 *dst, const u16 *prefix, const u16 *name, int slash) {
    u32 n = 0;
    while (*prefix && n < 398) dst[n++] = *prefix++;
    if (slash && n < 398) dst[n++] = '\\';
    while (*name && n < 399) dst[n++] = *name++;
    dst[n] = 0;
}

static int hexValue(u16 c) {
    if (c >= '0' && c <= '9') return c - '0';
    if (c >= 'A' && c <= 'F') return c - 'A' + 10;
    if (c >= 'a' && c <= 'f') return c - 'a' + 10;
    return -1;
}

static void eventPath(u16 *dst, const u16 *folder, u32 sequence) {
    u16 name[13];
    int i;
    for (i = 7; i >= 0; i--) {
        u32 v = sequence & 15;
        name[i] = (u16)(v < 10 ? '0' + v : 'A' + v - 10);
        sequence >>= 4;
    }
    name[8] = '.'; name[9] = 'e'; name[10] = 'v'; name[11] = 't'; name[12] = 0;
    join(dst, folder, name, 1);
}

static int readFile(Api *api, const u16 *path, void *buffer, u32 capacity, u32 *read) {
    H h = api->CreateFileW(path, GENERIC_READ, FILE_SHARE_ALL, 0, OPEN_EXISTING, 0, 0);
    int ok;
    *read = 0;
    if (h == INVALID_HANDLE) return 0;
    ok = api->ReadFile(h, buffer, capacity, read, 0);
    api->CloseHandle(h);
    return ok;
}

static int writeBytes(Api *api, const u16 *path, const void *buffer, u32 size) {
    H h;
    u32 written = 0;
    int ok;
    if (!writeFile) return 0;
    h = api->CreateFileW(path, GENERIC_WRITE, FILE_SHARE_ALL, 0, CREATE_ALWAYS, 0x80, 0);
    if (h == INVALID_HANDLE) return 0;
    ok = writeFile(h, buffer, size, &written, 0);
    api->CloseHandle(h);
    return ok && written == size;
}

static void append(const char *s) {
    while (*s && outputLength + 1 < sizeof(output)) output[outputLength++] = *s++;
    output[outputLength] = 0;
}

static void appendNumber(u32 value) {
    char digits[11];
    u32 n = 0;
    do { digits[n++] = (char)('0' + value % 10); value /= 10; } while (value && n < 10);
    while (n && outputLength + 1 < sizeof(output)) output[outputLength++] = digits[--n];
    output[outputLength] = 0;
}

static void appendHex(u32 value) {
    int i;
    for (i = 7; i >= 0 && outputLength + 1 < sizeof(output); i--) {
        u32 v = (value >> (i * 4)) & 15;
        output[outputLength++] = (char)(v < 10 ? '0' + v : 'A' + v - 10);
    }
    output[outputLength] = 0;
}

static void field(const char *key, const char *value) {
    append(key); append("|"); append(value); append("\n");
}

static void appendTime(Api *api) {
    u32 time[2];
    api->GetSystemTimeAsFileTime(time);
    append("time|"); appendHex(time[1]); appendHex(time[0]); append("\n");
}

static int parseBattery(const char *s) {
    int value = 0;
    if (!*s) return UNKNOWN_BATTERY;
    while (*s) {
        if (*s < '0' || *s > '9') return UNKNOWN_BATTERY;
        value = value * 10 + (*s - '0');
        if (value > 100) return UNKNOWN_BATTERY;
        s++;
    }
    return value;
}

static int parseDevice(const char *data, u32 size, Device *device) {
    u32 pos = 0;
    int hasAddress = 0, hasState = 0, hasBattery = 0, hasName = 0;
    clear(device, sizeof(Device));
    device->battery = UNKNOWN_BATTERY;
    while (pos < size) {
        u32 start = pos, end, sep, i, n;
        char value[256];
        while (pos < size && data[pos] != '\n') pos++;
        end = pos;
        if (pos < size) pos++;
        while (start < end && (data[start] == ' ' || data[start] == '\t' || data[start] == '\r')) start++;
        while (end > start && (data[end - 1] == ' ' || data[end - 1] == '\t' || data[end - 1] == '\r')) end--;
        sep = start;
        while (sep < end && data[sep] != '|') sep++;
        if (sep == end) continue;
        n = 0;
        for (i = sep + 1; i < end && n + 1 < sizeof(value); i++) value[n++] = data[i];
        value[n] = 0;
        while (n && (value[0] == ' ' || value[0] == '\t')) {
            for (i = 1; i <= n; i++) value[i - 1] = value[i];
            n--;
        }
        if (!hasAddress && equalKey(data + start, sep - start, "btaddress")) {
            u32 count = 0;
            for (i = 0; value[i]; i++) {
                int h;
                if (value[i] == ':' || value[i] == '-') continue;
                h = hexValue((u8)value[i]);
                if (h < 0 || count >= 12) { count = 99; break; }
                device->address[count++] = (char)(h < 10 ? '0' + h : 'A' + h - 10);
            }
            if (count == 12) { device->address[12] = 0; hasAddress = 1; }
        } else if (!hasState && equalKey(data + start, sep - start, "state")) {
            hasState = 1;
            if (equalKey(value, length(value), "BDS_UNKNOWN")) return 0;
            device->connected = equalKey(value, length(value), "BDS_CONNECTED");
        } else if (!hasName && equalKey(data + start, sep - start, "name")) {
            hasName = 1;
            copy(device->name, value, sizeof(device->name));
        } else if (!hasBattery && equalKey(data + start, sep - start, "batterylevel")) {
            hasBattery = 1;
            device->battery = parseBattery(value);
        } else if (equalKey(data + start, sep - start, "chargingstatus")) {
            device->charging = equal(value, "1");
        }
    }
    device->lowBattery = device->connected && device->battery >= 0 && device->battery <= LOW_BATTERY;
    return hasAddress && hasState;
}

static int resolve(Api *api) {
    H module;
    if (writeFile && createDirectory) return 1;
    module = api->LoadLibraryExW(L"kernelbase.dll", 0, 0);
    if (!module) return 0;
    writeFile = (int (*)(H, const void *, u32, u32 *, void *))api->GetProcAddress(module, "WriteFile");
    createDirectory = (int (*)(const u16 *, void *))api->GetProcAddress(module, "CreateDirectoryW");
    return writeFile && createDirectory;
}

static void recoverSequence(Api *api, const u16 *folder) {
    H h;
    join(pathBuffer, folder, L"*", 1);
    h = api->FindFirstFileW(pathBuffer, findData);
    if (h == INVALID_HANDLE) return;
    do {
        const u16 *name = (const u16 *)((u8 *)findData + 44);
        u32 value = 0;
        int i, valid = 1;
        for (i = 0; i < 8; i++) {
            int v = hexValue(name[i]);
            if (v < 0) { valid = 0; break; }
            value = (value << 4) | (u32)v;
        }
        if (valid && name[8] == '.' && name[9] == 'e' && name[10] == 'v' && name[11] == 't' && !name[12]) {
            if (value > state.sequence) state.sequence = value;
        }
    } while (api->FindNextFileW(h, findData));
    api->FindClose(h);
}

static int saveState(Api *api) {
    return writeBytes(api, statePath, &state, sizeof(state));
}

static void loadState(Api *api) {
    u32 read = 0;
    if (loaded) return;
    if (!readFile(api, statePath, &state, sizeof(state), &read)
        || read != sizeof(state) || state.magic != STATE_MAGIC || state.count > MAX_DEVICES) {
        clear(&state, sizeof(state));
        state.magic = STATE_MAGIC;
    }
    recoverSequence(api, mailboxEvents);
    recoverSequence(api, localEvents);
    loaded = 1;
}

static int publishEvent(Api *api, const Device *device, const char *kind) {
    u32 sequence = state.sequence + 1;
    int localOk, mailboxOk;
    outputLength = 0;
    append("seq|"); appendNumber(sequence); append("\n");
    field("event", kind);
    appendTime(api);
    field("btaddress", device->address);
    field("name", device->name);
    field("state", device->connected ? "BDS_CONNECTED" : "BDS_PAIRED");
    if (device->battery >= 0) {
        append("batterylevel|"); appendNumber((u32)device->battery); append("\n");
    }
    field("chargingstatus", device->charging ? "1" : "0");
    field("end", "1");

    eventPath(pathBuffer, mailboxEvents, sequence);
    mailboxOk = writeBytes(api, pathBuffer, output, outputLength);
    eventPath(secondPath, localEvents, sequence);
    localOk = writeBytes(api, secondPath, output, outputLength);
    if (!mailboxOk && !localOk) return 0;

    state.sequence = sequence;
    if (sequence > RETAINED_EVENTS) {
        eventPath(pathBuffer, mailboxEvents, sequence - RETAINED_EVENTS);
        api->DeleteFileW(pathBuffer);
        eventPath(pathBuffer, localEvents, sequence - RETAINED_EVENTS);
        api->DeleteFileW(pathBuffer);
    }
    return 1;
}

static Device *findDevice(const char *address) {
    u32 i;
    for (i = 0; i < state.count; i++) {
        if (equal(state.devices[i].address, address)) return &state.devices[i];
    }
    return 0;
}

static void status(Api *api, const char *message, int result) {
    outputLength = 0;
    appendTime(api);
    field("status", message);
    append("seq|"); appendNumber(state.sequence); append("\n");
    append("result|"); appendHex((u32)result); append("\n");
    writeBytes(api, statusPath, output, outputLength);
}

static u16 registryAumid[128];
static u16 savedAumid[128];

static int readAumid(Api *api) {
    H key = 0;
    u32 type = 0, size = sizeof(registryAumid) - 2;
    long result;
    clear(registryAumid, sizeof(registryAumid));
    if (api->RegOpenKeyExW(HKLM, L"SOFTWARE\\Microsoft\\Shell\\OEM\\SmartCoverSettings", 0, 0x20019, &key)) return 0;
    result = api->RegQueryValueExW(key, L"AUMID", 0, &type, (u8 *)registryAumid, &size);
    api->RegCloseKey(key);
    if (result || type != 1) {
        clear(registryAumid, sizeof(registryAumid));
        return 0;
    }
    return 1;
}

#define PNP_LIST_CHARS 16384
#define PNP_FILTER_ENUMERATOR 0x00000001u
#define PNP_FILTER_PRESENT 0x00000100u
#define PNP_REFRESH_SCANS 5
#define PNP_TYPE_BYTE 0x00000003u
#define PNP_TYPE_UINT16 0x00000005u
#define PNP_TYPE_INT32 0x00000006u
#define PNP_TYPE_UINT32 0x00000007u
#define PNP_TYPE_BINARY 0x00001003u
#define PNP_UNAVAILABLE 0xFFFFFFFFu

typedef struct {
    u32 data1;
    u16 data2;
    u16 data3;
    u8 data4[8];
    u32 pid;
} PropertyKey;

typedef struct {
    char address[20];
    int battery;
    u32 nodes;
    u32 result;
    int valid;
} ServiceBattery;

static struct {
    u32 (*ListSize)(u32 *, const u16 *, u32);
    u32 (*List)(const u16 *, u16 *, u32, u32);
    u32 (*Locate)(u32 *, const u16 *, u32);
    u32 (*Property)(u32, const PropertyKey *, u32 *, u8 *, u32 *, u32);
} pnp;

static const PropertyKey batteryProperty = {
    0x104EA319u, 0x6EE2u, 0x4701u,
    { 0xBD, 0x47, 0x8D, 0xDB, 0xF4, 0x25, 0xBB, 0xE5 }, 2
};

static u16 *pnpList;
static u32 pnpUsed;
static H pnpHeap;
static int (*pnpFree)(H, u32, void *);
static u32 pnpEnumerationResult;
static ServiceBattery serviceBatteries[MAX_DEVICES];
static u32 serviceBatteryCount;
static u32 pnpScanCounter;
static int pnpRefresh;
static int pnpCollected;
static char servicePrevious[1024];

static void *pnpFunction(Api *api, const char *name) {
    static const u16 *const libraries[] = {
        L"api-ms-win-devices-config-l1-1-1.dll",
        L"api-ms-win-devices-config-l1-1-0.dll",
        L"cfgmgr32.dll",
        L"api-ms-win-devices-config-l1-1-2.dll",
        L"api-ms-win-devices-config-l1-1-3.dll"
    };
    u32 i;
    for (i = 0; i < sizeof(libraries) / sizeof(libraries[0]); i++) {
        H module = api->LoadLibraryExW(libraries[i], 0, 0);
        void *function;
        if (!module) continue;
        function = api->GetProcAddress(module, name);
        if (function) return function;
    }
    return 0;
}

static int pnpAvailable(void) {
    return pnp.ListSize && pnp.List && pnp.Locate && pnp.Property;
}

static void resolvePnp(Api *api) {
    static int attempted;
    if (attempted) return;
    attempted = 1;
    pnp.ListSize = (u32 (*)(u32 *, const u16 *, u32))pnpFunction(api, "CM_Get_Device_ID_List_SizeW");
    pnp.List = (u32 (*)(const u16 *, u16 *, u32, u32))pnpFunction(api, "CM_Get_Device_ID_ListW");
    pnp.Locate = (u32 (*)(u32 *, const u16 *, u32))pnpFunction(api, "CM_Locate_DevNodeW");
    pnp.Property = (u32 (*)(u32, const PropertyKey *, u32 *, u8 *, u32 *, u32))pnpFunction(api, "CM_Get_DevNode_PropertyW");
}

static void releasePnp(void) {
    if (pnpList) pnpFree(pnpHeap, 0, pnpList);
    pnpList = 0;
    pnpUsed = 0;
}

static void collectPnp(Api *api) {
    const u16 *enumerators[3];
    u32 sizes[3];
    u32 i, total = 0;
    u32 flags = PNP_FILTER_ENUMERATOR | PNP_FILTER_PRESENT;
    H module;
    static H (*getHeap)(void);
    static void *(*allocate)(H, u32, u32);
    if (pnpCollected) return;
    pnpCollected = 1;
    releasePnp();
    pnpEnumerationResult = 0;
    resolvePnp(api);
    if (!pnpAvailable()) {
        pnpEnumerationResult = PNP_UNAVAILABLE;
        return;
    }

    enumerators[0] = L"BTHENUM";
    enumerators[1] = L"BTHLE";
    enumerators[2] = L"BTHLEDEVICE";
    for (i = 0; i < 3; i++) {
        u32 result;
        sizes[i] = 0;
        result = pnp.ListSize(&sizes[i], enumerators[i], flags);
        if (!result && sizes[i] > PNP_LIST_CHARS - total) result = PNP_UNAVAILABLE;
        if (result) {
            sizes[i] = 0;
            if (!pnpEnumerationResult) pnpEnumerationResult = result;
        }
        total += sizes[i];
    }
    if (!total) return;

    if (!getHeap || !allocate || !pnpFree) {
        module = api->LoadLibraryExW(L"kernelbase.dll", 0, 0);
        if (!module) {
            pnpEnumerationResult = PNP_UNAVAILABLE;
            return;
        }
        getHeap = (H (*)(void))api->GetProcAddress(module, "GetProcessHeap");
        allocate = (void *(*)(H, u32, u32))api->GetProcAddress(module, "HeapAlloc");
        pnpFree = (int (*)(H, u32, void *))api->GetProcAddress(module, "HeapFree");
    }
    if (!getHeap || !allocate || !pnpFree) {
        pnpEnumerationResult = PNP_UNAVAILABLE;
        return;
    }
    pnpHeap = getHeap();
    pnpList = (u16 *)allocate(pnpHeap, 0x8, total * sizeof(u16));
    if (!pnpList) {
        pnpEnumerationResult = PNP_UNAVAILABLE;
        return;
    }

    for (i = 0; i < 3; i++) {
        u32 result;
        if (!sizes[i]) continue;
        result = pnp.List(enumerators[i], pnpList + pnpUsed, sizes[i], flags);
        if (!result) {
            pnpList[pnpUsed + sizes[i] - 1] = 0;
            pnpUsed += sizes[i];
        } else if (!pnpEnumerationResult) {
            pnpEnumerationResult = result;
        }
    }
}

static int wideContainsAddress(const u16 *id, const char *address) {
    u32 i, j;
    for (i = 0; id[i]; i++) {
        if (i > 0 && hexValue(id[i - 1]) >= 0) continue;
        for (j = 0; j < 12; j++) {
            int value = hexValue(id[i + j]);
            if (value < 0 || value != hexValue((u8)address[j])) break;
        }
        if (j == 12 && hexValue(id[i + 12]) < 0) return 1;
    }
    return 0;
}

static int isHandsFreeNode(const u16 *id) {
    static const char token[] = "{0000111e-";
    u32 i, j;
    for (i = 0; id[i]; i++) {
        for (j = 0; token[j]; j++) {
            u16 c = id[i + j];
            if (c >= 'A' && c <= 'Z') c = (u16)(c + 32);
            if (c != (u16)token[j]) break;
        }
        if (!token[j]) return 1;
    }
    return 0;
}

static int decodePnpBattery(u32 type, const u8 *data, u32 size) {
    u32 value;
    if ((type == PNP_TYPE_BYTE || type == PNP_TYPE_BINARY) && size == 1) {
        value = data[0];
    } else if (type == PNP_TYPE_UINT16 && size == 2) {
        value = (u32)data[0] | ((u32)data[1] << 8);
    } else if ((type == PNP_TYPE_UINT32 || type == PNP_TYPE_INT32) && size == 4) {
        value = (u32)data[0] | ((u32)data[1] << 8) | ((u32)data[2] << 16) | ((u32)data[3] << 24);
    } else {
        return UNKNOWN_BATTERY;
    }
    return value <= 100 ? (int)value : UNKNOWN_BATTERY;
}

static ServiceBattery *findServiceBattery(const char *address, int create) {
    u32 i;
    for (i = 0; i < serviceBatteryCount; i++) {
        if (equal(serviceBatteries[i].address, address)) return &serviceBatteries[i];
    }
    if (!create || serviceBatteryCount >= MAX_DEVICES) return 0;
    clear(&serviceBatteries[serviceBatteryCount], sizeof(ServiceBattery));
    copy(serviceBatteries[serviceBatteryCount].address, address, sizeof(serviceBatteries[0].address));
    serviceBatteries[serviceBatteryCount].battery = UNKNOWN_BATTERY;
    return &serviceBatteries[serviceBatteryCount++];
}

static void serviceBatteryPath(u16 *path, const u16 *folder, const char *address) {
    static const char prefix[] = "service-battery-";
    static const char suffix[] = ".txt";
    u16 name[40];
    u32 n = 0, i;
    for (i = 0; prefix[i]; i++) name[n++] = (u16)prefix[i];
    for (i = 0; i < 12 && address[i]; i++) name[n++] = (u16)address[i];
    for (i = 0; suffix[i]; i++) name[n++] = (u16)suffix[i];
    name[n] = 0;
    join(path, folder, name, 0);
}

static void publishServiceBatteryFile(Api *api, const u16 *folder, const char *address) {
    u32 read = 0, i;
    int same = 1;
    serviceBatteryPath(pathBuffer, folder, address);
    if (readFile(api, pathBuffer, servicePrevious, sizeof(servicePrevious), &read) && read == outputLength) {
        for (i = 0; i < read; i++) {
            if (servicePrevious[i] != output[i]) { same = 0; break; }
        }
        if (same) return;
    }
    writeBytes(api, pathBuffer, output, outputLength);
}

static void removeServiceBattery(Api *api, const char *address) {
    ServiceBattery *entry = findServiceBattery(address, 0);
    if (entry && !entry->valid && entry->battery == UNKNOWN_BATTERY) return;
    serviceBatteryPath(pathBuffer, LOCAL_ROOT, address);
    api->DeleteFileW(pathBuffer);
    serviceBatteryPath(pathBuffer, MAILBOX, address);
    api->DeleteFileW(pathBuffer);
    if (!entry) entry = findServiceBattery(address, 1);
    if (entry) {
        entry->valid = 0;
        entry->battery = UNKNOWN_BATTERY;
        entry->nodes = 0;
    }
}

static void supplementServiceBattery(Api *api, Device *device) {
    ServiceBattery *entry;
    Device *previous;
    u32 pos = 0;
    int force;

    if (!device->connected || device->battery >= 0) {
        removeServiceBattery(api, device->address);
        return;
    }

    entry = findServiceBattery(device->address, 1);
    if (!entry) return;
    previous = findDevice(device->address);
    force = previous && !previous->connected;
    if (pnpRefresh || !entry->valid || force) {
        collectPnp(api);
        entry->battery = UNKNOWN_BATTERY;
        entry->nodes = 0;
        entry->result = pnpAvailable() ? PNP_UNAVAILABLE : pnpEnumerationResult;
        while (pnpAvailable() && pos < pnpUsed) {
            const u16 *id = pnpList + pos;
            u32 n = 0;
            while (pos + n < pnpUsed && id[n]) n++;
            if (!n) {
                pos++;
                continue;
            }
            pos += n + 1;
            if (wideContainsAddress(id, device->address)) {
                u32 node = 0, type = 0, size = 8, result;
                u8 data[8];
                int battery = UNKNOWN_BATTERY;
                entry->nodes++;
                result = pnp.Locate(&node, id, 0);
                if (!result) result = pnp.Property(node, &batteryProperty, &type, data, &size, 0);
                if (!result) battery = decodePnpBattery(type, data, size);
                if (entry->battery < 0 || (battery >= 0 && isHandsFreeNode(id))) {
                    if (battery >= 0 || entry->nodes == 1 || isHandsFreeNode(id)) entry->result = result;
                }
                if (battery >= 0 && (entry->battery < 0 || isHandsFreeNode(id))) {
                    entry->battery = battery;
                }
            }
        }
        entry->valid = 1;
    }

    device->battery = entry->battery;
    device->lowBattery = device->connected && device->battery >= 0 && device->battery <= LOW_BATTERY;

    outputLength = 0;
    field("btaddress", device->address);
    if (entry->battery >= 0) {
        append("batterylevel|"); appendNumber((u32)entry->battery); append("\n");
    }
    append("api|"); appendNumber((u32)pnpAvailable()); append("\n");
    append("nodes|"); appendNumber(entry->nodes); append("\n");
    append("result|"); appendHex(entry->result); append("\n");
    append("enumeration|"); appendHex(pnpEnumerationResult); append("\n");
    field("end", "1");
    publishServiceBatteryFile(api, LOCAL_ROOT, device->address);
    publishServiceBatteryFile(api, MAILBOX, device->address);
}

int ng_sync_mode(Api *api, int modern) {
    u32 read = 0;
    int isModernAumid;
    if (!resolve(api)) return 0;
    readAumid(api);
    isModernAumid = wequal(registryAumid, modernAumid);
    if (modern) {
        if (!isModernAumid) {
            if (registryAumid[0]) writeBytes(api, backupAumidPath, registryAumid, sizeof(registryAumid));
            api->SetAumid(modernAumid);
        }
        return 1;
    }

    if (isModernAumid) {
        clear(savedAumid, sizeof(savedAumid));
        if (readFile(api, backupAumidPath, savedAumid, sizeof(savedAumid) - 2, &read)
            && read > 0 && savedAumid[0] && !wequal(savedAumid, modernAumid)) {
            api->SetAumid(savedAumid);
        } else {
            api->SetAumid(legacyAumid);
        }
    }

    loadState(api);
    if (state.initialized) {
        state.initialized = 0;
        state.count = 0;
        saveState(api);
    }
    pendingTrigger = 0;
    if (!wasLegacy) {
        u32 i;
        for (i = 0; i < serviceBatteryCount; i++) {
            if (serviceBatteries[i].valid) {
                serviceBatteryPath(pathBuffer, LOCAL_ROOT, serviceBatteries[i].address);
                api->DeleteFileW(pathBuffer);
                serviceBatteryPath(pathBuffer, MAILBOX, serviceBatteries[i].address);
                api->DeleteFileW(pathBuffer);
            }
        }
        serviceBatteryCount = 0;
        pnpScanCounter = 0;
    }
    wasLegacy = 1;
    return 1;
}

static int lowStep(int battery) {
    if (battery < 0) return 101;
    if (battery <= 5) return 5;
    if (battery <= 10) return 10;
    if (battery <= 15) return 15;
    if (battery <= 20) return 20;
    return 101;
}

int ng_scan(Api *api) {
    H find;
    int changed = 0, emitted = 0, failed = 0, baseline;
    if (!resolve(api)) return 0;
    createDirectory(MAILBOX, 0);
    createDirectory(mailboxEvents, 0);
    createDirectory(localEvents, 0);
    loadState(api);
    if (wasLegacy) {
        state.initialized = 0;
        state.count = 0;
        wasLegacy = 0;
    }

    pnpCollected = 0;
    pnpRefresh = (pnpScanCounter % PNP_REFRESH_SCANS) == 0;
    pnpScanCounter++;

    find = api->FindFirstFileW(L"C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\Devices\\*", findData);
    if (find == INVALID_HANDLE) return 0;
    baseline = !state.initialized;
    do {
        u32 read = 0;
        Device *previous;
        const u16 *name = (const u16 *)((u8 *)findData + 44);
        if (findData[0] & 0x10) continue;
        join(pathBuffer, L"C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\Devices\\", name, 0);
        if (!readFile(api, pathBuffer, fileBuffer, sizeof(fileBuffer) - 1, &read)) continue;
        if (!parseDevice(fileBuffer, read, &current)) continue;
        supplementServiceBattery(api, &current);

        previous = findDevice(current.address);
        if (!previous) {
            if (state.count >= MAX_DEVICES) continue;
            if (!baseline && current.connected) {
                if (!publishEvent(api, &current, "connected")) { failed = 1; continue; }
                emitted++;
            }
            assign(&state.devices[state.count++], &current);
            changed = 1;
            continue;
        }

        if (current.connected && previous->connected && current.battery < 0) {
            current.battery = previous->battery;
            current.lowBattery = previous->lowBattery;
        }

        if (!baseline && previous->connected != current.connected) {
            if (!publishEvent(api, &current, current.connected ? "connected" : "disconnected")) {
                failed = 1;
                continue;
            }
            emitted++;
            previous->connected = current.connected;
        }

        if (!baseline && current.connected && current.lowBattery
            && (!previous->lowBattery || lowStep(current.battery) < lowStep(previous->battery))) {
            if (!publishEvent(api, &current, "lowbattery")) {
                failed = 1;
                changed = 1;
                continue;
            }
            emitted++;
        }

        if (previous->connected != current.connected || previous->battery != current.battery
            || previous->charging != current.charging || previous->lowBattery != current.lowBattery
            || !equal(previous->name, current.name)) {
            assign(previous, &current);
            changed = 1;
        }
    } while (api->FindNextFileW(find, findData));
    api->FindClose(find);

    if (baseline) {
        state.initialized = 1;
        changed = 1;
    }
    if (changed || emitted) saveState(api);

    if (emitted) {
        pendingTrigger = 1;
        triggerRetries = 0;
    }
    releasePnp();
    if (pendingTrigger) {
        int result = api->RaiseTrigger(modernTrigger);
        status(api, "trigger", result);
        if (result >= 0 || ++triggerRetries >= MAX_TRIGGER_RETRIES) pendingTrigger = 0;
    } else if (failed) {
        status(api, "event-write-failed", -1);
    }
    return emitted;
}

int ng_route_trigger(Api *api, const u16 *original) {
    if (api->IsModern()) {
        return api->RaiseTrigger(modernTrigger);
    }
    return api->RaiseTrigger(original);
}

int ng_launch(Api *api, void *self, void *protocol, void *parameter, int (*original)(void *, void *, void *)) {
    if (api->IsModern()) return 0;
    return original(self, protocol, parameter);
}

/* Background Treasure Tag sounds, played by the original Device Hub sound player. */
#define SOUND_ID_LENGTH 32
#define SOUND_REQUEST_LENGTH 50
#define SOUND_POLL_MS 500
#define SOUND_LEGACY_POLL_MS 2000
#define SOUND_EXPIRY 100000000u /* 10 seconds in FILETIME units */

typedef int (*SoundPlayerFunction)(void *, const u16 *, int);
typedef unsigned long long u64;

static const u16 soundRequest[] = LOCAL_ROOT L"treasure-tag-sound-request.txt";
static const u16 soundResponse[] = LOCAL_ROOT L"treasure-tag-sound-response.txt";
static const u16 soundCapability[] = LOCAL_ROOT L"treasure-tag-sound-service.txt";
static const u16 soundFindPhone[] = LOCAL_ROOT L"treasure-tag-find-phone.wav";
static const u16 soundLostTag[] = LOCAL_ROOT L"treasure-tag-lost-tag.wav";

static Api *soundApi;
static SoundPlayerFunction soundPlay;
static int soundThreadStarted;
static int soundAdvertised;
static void (*soundSleep)(u32);

static int soundHex(char c) {
    return hexValue((u8)c);
}

static int soundIsFresh(Api *api, const char *request) {
    u32 now[2];
    u64 requested = 0, current;
    int i;
    for (i = 0; i < 16; i++) {
        int value = soundHex(request[1 + SOUND_ID_LENGTH + i]);
        if (value < 0) return 0;
        requested = (requested << 4) | (u32)value;
    }
    api->GetSystemTimeAsFileTime(now);
    current = ((u64)now[1] << 32) | now[0];
    if (current < requested) return requested - current <= SOUND_EXPIRY;
    return current - requested <= SOUND_EXPIRY;
}

static void soundRespond(Api *api, const char *request, int result) {
    char response[SOUND_ID_LENGTH + 3];
    int i;
    for (i = 0; i < SOUND_ID_LENGTH; i++) ((volatile char *)response)[i] = request[1 + i];
    response[SOUND_ID_LENGTH] = '|';
    response[SOUND_ID_LENGTH + 1] = result == 0 ? '0' : '1';
    response[SOUND_ID_LENGTH + 2] = '\n';
    writeBytes(api, soundResponse, response, sizeof(response));
}

int ng_sound_poll(Api *api, SoundPlayerFunction play) {
    char request[SOUND_REQUEST_LENGTH + 1];
    u32 read = 0;
    int i, valid = 1, result;
    const u16 *file;

    if (!api->IsModern()) {
        if (soundAdvertised) {
            api->DeleteFileW(soundCapability);
            api->DeleteFileW(soundRequest);
            soundAdvertised = 0;
        }
        return 0;
    }

    if (!soundAdvertised) {
        api->DeleteFileW(soundRequest);
        soundAdvertised = writeBytes(api, soundCapability, "1", 1);
        return 0;
    }

    if (!readFile(api, soundRequest, request, sizeof(request), &read)) return 0;

    /* Deleting the request claims it. If the app canceled it first, do not play. */
    if (!api->DeleteFileW(soundRequest)) return 0;

    if (read != SOUND_REQUEST_LENGTH
        || (request[0] != 'F' && request[0] != 'L')
        || request[SOUND_REQUEST_LENGTH - 1] != '\n') {
        return 0;
    }
    for (i = 1; i <= SOUND_ID_LENGTH; i++) {
        if (soundHex(request[i]) < 0) valid = 0;
    }
    if (!valid) return 0;
    if (!soundIsFresh(api, request)) {
        soundRespond(api, request, 1);
        return 0;
    }

    file = request[0] == 'F' ? soundFindPhone : soundLostTag;
    result = play(0, file, request[0] == 'F' ? 1 : 0);
    soundRespond(api, request, result);
    return result == 0;
}

static u32 soundThread(void *parameter) {
    (void)parameter;
    for (;;) {
        ng_sound_poll(soundApi, soundPlay);
        soundSleep(soundAdvertised ? SOUND_POLL_MS : SOUND_LEGACY_POLL_MS);
    }
}

void ng_sound_start(Api *api, SoundPlayerFunction play) {
    H module, thread;
#if defined(_WIN64)
    H (*createThread)(void *, unsigned __int64, u32 (*)(void *), void *, u32, u32 *);
#else
    H (*createThread)(void *, u32, u32 (*)(void *), void *, u32, u32 *);
#endif
    if (soundThreadStarted || !resolve(api)) return;
    module = api->LoadLibraryExW(L"kernelbase.dll", 0, 0);
    if (!module) return;
    soundSleep = (void (*)(u32))api->GetProcAddress(module, "Sleep");
#if defined(_WIN64)
    createThread = (H (*)(void *, unsigned __int64, u32 (*)(void *), void *, u32, u32 *))api->GetProcAddress(module, "CreateThread");
#else
    createThread = (H (*)(void *, u32, u32 (*)(void *), void *, u32, u32 *))api->GetProcAddress(module, "CreateThread");
#endif
    if (!soundSleep || !createThread) return;

    /* A marker left by an earlier service instance must not advertise this one prematurely. */
    api->DeleteFileW(soundCapability);
    soundApi = api;
    soundPlay = play;
    thread = createThread(0, 0, soundThread, 0, 0, 0);
    if (thread) {
        soundThreadStarted = 1;
        api->CloseHandle(thread);
    }
}
