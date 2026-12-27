/* Battery reporting over the existing Hands-Free connection (BTAGService 10.0.15254.603). */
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
#define KEY_READ 0x20019

#define OFFSET_ADDRESS 0x230
#define OFFSET_RESPONSE 0x248
#define OFFSET_RESPONSE_STATE 0x648
#define OFFSET_REMOTE_FEATURES 0x656
#define RESPONSE_OK 2

#define ACTION_FORWARD 0
#define ACTION_OK 1
#define ACTION_ERROR 2
#define ACTION_APPLE_FEATURES 3
#define ACTION_BIND_SUPPORTED 4
#define ACTION_BIND_ENABLED 5

#define STATE_CONNECTING 1
#define STATE_CONNECTED 2
#define HF_INDICATORS 0x100u
#define AG_INDICATORS 0x400u
#define APPLE_BATTERY_KEY 1
#define APPLE_MAX_BATTERY 9
#define APPLE_BATTERY_STEP 10
#define HFP_BATTERY_INDICATOR 2
#define MAX_PERCENT 100
#define MAX_APPLE_PAIRS 16
#define UNKNOWN (-1)
#define RECORD_SIZE 256
#define PATH_CHARS 200
#define NAME_SIZE 256

#define MAILBOX L"C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets\\"

typedef struct {
    H (*CreateFileW)(const u16 *, u32, u32, void *, u32, u32, H);
    int (*ReadFile)(H, void *, u32, u32 *, void *);
    int (*WriteFile)(H, const void *, u32, u32 *, void *);
    int (*CloseHandle)(H);
    long (*RegOpenKeyExW)(H, const u16 *, u32, u32, H *);
    long (*RegQueryValueExW)(H, const u16 *, u32 *, u32 *, u8 *, u32 *);
    long (*RegCloseKey)(H);
    u32 (*GetLastError)(void);
    void (*SetLastError)(u32);
} Api;

typedef struct {
    char data[RECORD_SIZE];
    u32 length;
} Record;

static const u16 togglePath[] = MAILBOX L"modern-gadgets.txt";
static const u16 batteryFolder[] = MAILBOX L"handsfree\\";
static const u16 deviceRegistry[] = L"SYSTEM\\CurrentControlSet\\Services\\BTHPort\\Parameters\\Devices\\";

static char lower(char c) { return c >= 'A' && c <= 'Z' ? (char)(c + 32) : c; }

static int startsWith(const char *text, const char *prefix) {
    while (*prefix) {
        if (lower(*text) != lower(*prefix)) return 0;
        text++;
        prefix++;
    }
    return 1;
}

static int equals(const char *a, const char *b) {
    while (*a && *b) {
        if (lower(*a) != lower(*b)) return 0;
        a++;
        b++;
    }
    return *a == *b;
}

static int contains(const char *text, const char *part) {
    for (; *text; text++) {
        if (startsWith(text, part)) return 1;
    }
    return 0;
}

static int number(const char **cursor, u32 *value) {
    const char *p = *cursor;
    u32 result = 0;
    int digits = 0;
    while (*p >= '0' && *p <= '9') {
        if (++digits > 5) return 0;
        result = result * 10 + (u32)(*p - '0');
        p++;
    }
    if (!digits) return 0;
    *cursor = p;
    *value = result;
    return 1;
}

static int separator(const char **cursor) {
    if (**cursor != ',') return 0;
    (*cursor)++;
    return 1;
}

static int readSmall(Api *api, const u16 *path, char *buffer, u32 capacity, u32 *read) {
    H h = api->CreateFileW(path, GENERIC_READ, FILE_SHARE_ALL, 0, OPEN_EXISTING, 0, 0);
    int ok;
    *read = 0;
    if (h == INVALID_HANDLE) return 0;
    ok = api->ReadFile(h, buffer, capacity - 1, read, 0);
    api->CloseHandle(h);
    buffer[*read < capacity ? *read : capacity - 1] = 0;
    return ok;
}

static int isModern(Api *api) {
    char value[16];
    u32 read = 0, i;
    if (!readSmall(api, togglePath, value, sizeof(value), &read)) return 0;
    if (read < 4 || value[0] != 't' || value[1] != 'r' || value[2] != 'u' || value[3] != 'e') return 0;
    for (i = 4; i < read; i++) {
        if (value[i] != '\r' && value[i] != '\n' && value[i] != ' ' && value[i] != '\t') return 0;
    }
    return 1;
}

static int addressOf(const u8 *connection, char *address) {
    u32 low = *(const u32 *)(connection + OFFSET_ADDRESS);
    u32 high = *(const u32 *)(connection + OFFSET_ADDRESS + 4) & 0xFFFF;
    int i;
    if (!low && !high) return 0;
    for (i = 0; i < 12; i++) {
        u32 nibble = i < 4 ? (high >> ((3 - i) * 4)) & 15 : (low >> ((11 - i) * 4)) & 15;
        address[i] = (char)(nibble < 10 ? '0' + nibble : 'A' + nibble - 10);
    }
    address[12] = 0;
    return 1;
}

static u32 appendWide(u16 *path, u32 n, const u16 *text) {
    while (*text && n + 1 < PATH_CHARS) path[n++] = *text++;
    path[n] = 0;
    return n;
}

static u32 appendAscii(u16 *path, u32 n, const char *text, int lowercase) {
    while (*text && n + 1 < PATH_CHARS) {
        path[n++] = (u16)(lowercase ? lower(*text) : *text);
        text++;
    }
    path[n] = 0;
    return n;
}

static void batteryPath(u16 *path, const char *address) {
    u32 n = appendWide(path, 0, batteryFolder);
    n = appendAscii(path, n, "handsfree-battery-", 0);
    n = appendAscii(path, n, address, 0);
    appendAscii(path, n, ".txt", 0);
}

static void add(Record *record, const char *text) {
    while (*text && record->length + 1 < RECORD_SIZE) record->data[record->length++] = *text++;
}

static void decimal(char *out, u32 value) {
    char reverse[11];
    u32 n = 0, i = 0;
    do {
        reverse[n++] = (char)('0' + value % 10);
        value /= 10;
    } while (value && n < 10);
    while (n) out[i++] = reverse[--n];
    out[i] = 0;
}

static void publish(Api *api, const char *address, int battery, const char *protocol, const char *state, int onlyExisting) {
    u16 path[PATH_CHARS];
    Record record;
    char digits[11];
    u32 written = 0;
    H h;
    batteryPath(path, address);
    h = api->CreateFileW(path, GENERIC_WRITE, FILE_SHARE_ALL, 0,
                         onlyExisting ? OPEN_EXISTING : CREATE_ALWAYS, 0x80, 0);
    if (h == INVALID_HANDLE) return;

    record.length = 0;
    add(&record, "btaddress|"); add(&record, address); add(&record, "\n");
    if (battery >= 0) {
        decimal(digits, (u32)battery);
        add(&record, "batterylevel|"); add(&record, digits); add(&record, "\n");
    }
    if (protocol) { add(&record, "protocol|"); add(&record, protocol); add(&record, "\n"); }
    add(&record, "state|"); add(&record, state); add(&record, "\n");
    add(&record, "end|1\n");
    /* Fixed-size records allow clearing an existing file without truncating it. */
    while (record.length < RECORD_SIZE) record.data[record.length++] = '\n';
    api->WriteFile(h, record.data, RECORD_SIZE, &written, 0);
    api->CloseHandle(h);
}

static int isMappedNokiaName(const char *name) {
    static const char *const models[] = {
        "BH-121", "MD-12", "BH-907", "BH-940", "Purity", "BH-222",
        "Treasure Tag", "Nokia Tag", "Wireless Charger", "Myrsky",
        "DT-903", "DT903", "DT-910", "CR-200"
    };
    u32 i;
    for (i = 0; i < sizeof(models) / sizeof(models[0]); i++) {
        if (contains(name, models[i])) return 1;
    }
    return 0;
}

static int registryNameIsMapped(Api *api, H key, const u16 *valueName) {
    char name[NAME_SIZE];
    u32 size = NAME_SIZE - 1, type = 0;
    if (api->RegQueryValueExW(key, valueName, 0, &type, (u8 *)name, &size)) return 0;
    if (size >= NAME_SIZE) return 0;
    name[size] = 0;
    return isMappedNokiaName(name);
}

static int isMappedNokia(Api *api, const char *address) {
    u16 path[PATH_CHARS];
    H key = 0;
    u32 n = appendWide(path, 0, deviceRegistry);
    int mapped;
    appendAscii(path, n, address, 1);
    if (api->RegOpenKeyExW(HKLM, path, 0, KEY_READ, &key)) return 0;
    mapped = registryNameIsMapped(api, key, L"Name") || registryNameIsMapped(api, key, L"FriendlyName");
    api->RegCloseKey(key);
    return mapped;
}

static int enabled(Api *api, const char *address) {
    return isModern(api) && !isMappedNokia(api, address);
}

static int appleBattery(const char *p, int *battery) {
    u32 count, i, key, value;
    *battery = UNKNOWN;
    if (!number(&p, &count) || count == 0 || count > MAX_APPLE_PAIRS) return 0;
    for (i = 0; i < count; i++) {
        if (!separator(&p) || !number(&p, &key) || !separator(&p) || !number(&p, &value)) return 0;
        if (key == APPLE_BATTERY_KEY) {
            if (value > APPLE_MAX_BATTERY) return 0;
            *battery = (int)((value + 1) * APPLE_BATTERY_STEP);
        }
    }
    return *p == 0;
}

static int validIndicatorList(const char *p) {
    u32 value;
    do {
        if (!number(&p, &value)) return 0;
        if (!*p) return 1;
    } while (separator(&p));
    return 0;
}

static int isBatteryCommand(const char *command) {
    return startsWith(command, "AT+XAPL=")
        || startsWith(command, "AT+IPHONEACCEV=")
        || startsWith(command, "AT+BIND=")
        || equals(command, "AT+BIND?")
        || startsWith(command, "AT+BIEV=");
}

static int handleCommand(Api *api, u8 *connection, const char *command) {
    char address[13];
    int battery = UNKNOWN;
    const char *p;
    u32 indicator, value;

    if (!connection || !command) return ACTION_FORWARD;
    if (startsWith(command, "AT+BRSF=")) {
        if (addressOf(connection, address)) publish(api, address, UNKNOWN, 0, "cleared", 1);
        return ACTION_FORWARD;
    }
    if (!isBatteryCommand(command) || !addressOf(connection, address) || !enabled(api, address)) {
        return ACTION_FORWARD;
    }

    if (startsWith(command, "AT+XAPL=")) {
        if (!command[8]) return ACTION_ERROR;
        publish(api, address, UNKNOWN, "apple", "negotiated", 0);
        return ACTION_APPLE_FEATURES;
    }
    if (startsWith(command, "AT+IPHONEACCEV=")) {
        if (!appleBattery(command + 15, &battery)) return ACTION_ERROR;
        if (battery >= 0) publish(api, address, battery, "apple", "reported", 0);
        return ACTION_OK;
    }
    if (equals(command, "AT+BIND=?")) return ACTION_BIND_SUPPORTED;
    if (equals(command, "AT+BIND?")) return ACTION_BIND_ENABLED;
    if (startsWith(command, "AT+BIND=")) {
        return validIndicatorList(command + 8) ? ACTION_OK : ACTION_ERROR;
    }

    p = command + sizeof("AT+BIEV=") - 1;
    if (!number(&p, &indicator) || !separator(&p) || !number(&p, &value) || *p) return ACTION_ERROR;
    if (indicator != HFP_BATTERY_INDICATOR) return ACTION_OK;
    if (value > MAX_PERCENT) return ACTION_ERROR;
    publish(api, address, (int)value, "hfp", "reported", 0);
    return ACTION_OK;
}

static void advertiseIndicators(Api *api, u8 *connection, const char *command) {
    static const char prefix[] = "\r\n+BRSF: ";
    char address[13];
    char digits[11];
    char *response;
    const char *p;
    u32 features, i, n = 0;

    if (!connection || !command || !startsWith(command, "AT+BRSF=")) return;
    if (*(u32 *)(connection + OFFSET_RESPONSE_STATE) != RESPONSE_OK) return;
    if (!(*(u16 *)(connection + OFFSET_REMOTE_FEATURES) & HF_INDICATORS)) return;
    if (!addressOf(connection, address) || !enabled(api, address)) return;

    response = (char *)connection + OFFSET_RESPONSE;
    if (!startsWith(response, prefix)) return;
    p = response + sizeof(prefix) - 1;
    if (!number(&p, &features) || p[0] != '\r' || p[1] != '\n' || p[2]) return;

    decimal(digits, features | AG_INDICATORS);
    for (i = 0; prefix[i]; i++) n++;
    for (i = 0; digits[i]; i++) response[n++] = digits[i];
    response[n++] = '\r';
    response[n++] = '\n';
    response[n] = 0;
}

int ng_command(Api *api, u8 *connection, const char *command) {
    u32 error;
    int result;
    if (!command) return ACTION_FORWARD;
    if (!isBatteryCommand(command) && !startsWith(command, "AT+BRSF=")) return ACTION_FORWARD;
    error = api->GetLastError();
    result = handleCommand(api, connection, command);
    api->SetLastError(error);
    return result;
}

void ng_after_command(Api *api, u8 *connection, const char *command) {
    u32 error;
    if (!command || !startsWith(command, "AT+BRSF=")) return;
    error = api->GetLastError();
    advertiseIndicators(api, connection, command);
    api->SetLastError(error);
}

void ng_state(Api *api, u8 *connection, u32 state) {
    char address[13];
    u32 error;
    if (!connection || state == STATE_CONNECTED) return;
    error = api->GetLastError();
    if (addressOf(connection, address)) publish(api, address, UNKNOWN, 0, "cleared", 1);
    api->SetLastError(error);
}
