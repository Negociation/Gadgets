/* Host test for the Hands-Free battery patch, using an in-memory file system. */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "btag_battery.c"

#define CHECK(condition) do { if (!(condition)) { \
    fprintf(stderr, "failed line %d: %s\n", __LINE__, #condition); exit(1); } } while (0)

typedef struct {
    char path[400];
    char data[1024];
    u32 size;
    int exists;
} TestFile;

static TestFile files[16];
static int fileCount;
static const char *deviceName = "EDIFIER W820BT";
static u32 lastError;

typedef struct {
    TestFile *file;
    u32 position;
} TestHandle;

static TestHandle handles[16];

static void narrow(char *out, const u16 *in) {
    u32 i = 0;
    while (in[i] && i < 399) { out[i] = (char)in[i]; i++; }
    out[i] = 0;
}

static TestFile *findFile(const char *path, int create) {
    int i;
    for (i = 0; i < fileCount; i++) {
        if (_stricmp(files[i].path, path) == 0) return &files[i];
    }
    if (!create) return 0;
    CHECK(fileCount < 16);
    strcpy_s(files[fileCount].path, sizeof(files[fileCount].path), path);
    return &files[fileCount++];
}

static void setFile(const u16 *path, const char *data) {
    char p[400];
    TestFile *f;
    narrow(p, path);
    f = findFile(p, 1);
    strcpy_s(f->data, sizeof(f->data), data);
    f->size = (u32)strlen(data);
    f->exists = 1;
}

static H testCreate(const u16 *path, u32 access, u32 share, void *security, u32 disposition, u32 flags, H templ) {
    char p[400];
    TestFile *f;
    int i;
    (void)access; (void)share; (void)security; (void)flags; (void)templ;
    narrow(p, path);
    f = findFile(p, disposition == CREATE_ALWAYS);
    if (!f || (!f->exists && disposition != CREATE_ALWAYS)) { lastError = 2; return INVALID_HANDLE; }
    if (disposition == CREATE_ALWAYS) { f->exists = 1; f->size = 0; f->data[0] = 0; }
    for (i = 0; i < 16; i++) {
        if (!handles[i].file) {
            handles[i].file = f;
            handles[i].position = 0;
            return &handles[i];
        }
    }
    CHECK(0);
    return INVALID_HANDLE;
}

static int testRead(H handle, void *buffer, u32 size, u32 *read, void *overlapped) {
    TestHandle *h = (TestHandle *)handle;
    u32 available = h->file->size - h->position;
    (void)overlapped;
    if (size > available) size = available;
    memcpy(buffer, h->file->data + h->position, size);
    h->position += size;
    *read = size;
    return 1;
}

static int testWrite(H handle, const void *buffer, u32 size, u32 *written, void *overlapped) {
    TestHandle *h = (TestHandle *)handle;
    (void)overlapped;
    CHECK(h->position + size < sizeof(h->file->data));
    memcpy(h->file->data + h->position, buffer, size);
    h->position += size;
    h->file->size = h->position;
    h->file->data[h->position] = 0;
    *written = size;
    return 1;
}

static int testClose(H handle) {
    ((TestHandle *)handle)->file = 0;
    return 1;
}

static long testRegOpen(H root, const u16 *path, u32 options, u32 access, H *key) {
    char p[400];
    (void)root; (void)options; (void)access;
    narrow(p, path);
    CHECK(strstr(p, "BTHPort\\Parameters\\Devices\\") != 0);
    *key = (H)1;
    return 0;
}

static long testRegQuery(H key, const u16 *name, u32 *reserved, u32 *type, u8 *data, u32 *size) {
    char n[400];
    const char *value;
    (void)key; (void)reserved;
    narrow(n, name);
    value = strcmp(n, "Name") == 0 ? deviceName : "";
    CHECK(*size > strlen(value));
    memcpy(data, value, strlen(value) + 1);
    *size = (u32)strlen(value) + 1;
    *type = 3;
    return 0;
}

static long testRegClose(H key) { (void)key; return 0; }
static u32 testGetError(void) { return lastError; }
static void testSetError(u32 error) { lastError = error; }

static Api api = {
    testCreate, testRead, testWrite, testClose,
    testRegOpen, testRegQuery, testRegClose,
    testGetError, testSetError
};

static u32 connectionStorage[0x800 / 4];
static u8 *connection = (u8 *)connectionStorage;

static void setAddress(u32 low, u32 high) {
    *(u32 *)(connection + OFFSET_ADDRESS) = low;
    *(u32 *)(connection + OFFSET_ADDRESS + 4) = high;
}

static const char *batteryFile(const char *address) {
    int i;
    char name[64];
    sprintf_s(name, sizeof(name), "handsfree-battery-%s.txt", address);
    for (i = 0; i < fileCount; i++) {
        if (files[i].exists && strstr(files[i].path, name)) return files[i].data;
    }
    return "";
}

static int command(const char *text) {
    *(u32 *)(connection + OFFSET_RESPONSE_STATE) = 1;
    connection[OFFSET_RESPONSE] = 0;
    return ng_command(&api, connection, text);
}

int main(void) {
    setAddress(0x3AB49A6F, 0x60F4);

    CHECK(command("AT+XAPL=0000-0000-0100,2") == ACTION_FORWARD);
    setFile(togglePath, "false");
    CHECK(command("AT+XAPL=0000-0000-0100,2") == ACTION_FORWARD);
    CHECK(command("AT+IPHONEACCEV=1,1,9") == ACTION_FORWARD);
    CHECK(batteryFile("60F43AB49A6F")[0] == 0);

    setFile(togglePath, "true");
    CHECK(command("AT+BRSF=63") == ACTION_FORWARD);
    CHECK(command("ATD123") == ACTION_FORWARD);
    CHECK(command("AT+CHUP") == ACTION_FORWARD);
    CHECK(command("AT+UNKNOWN") == ACTION_FORWARD);

    lastError = 1234;
    CHECK(command("AT+XAPL=0000-0000-0100,2") == ACTION_APPLE_FEATURES);
    CHECK(lastError == 1234);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "protocol|apple") != 0);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|") == 0);

    CHECK(command("AT+IPHONEACCEV=1,1,9") == ACTION_OK);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|100\n") != 0);
    CHECK(command("at+iphoneaccev=2,2,1,1,6") == ACTION_OK);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|70\n") != 0);
    CHECK(command("AT+IPHONEACCEV=1,1,10") == ACTION_ERROR);
    CHECK(command("AT+IPHONEACCEV=2,1,3") == ACTION_ERROR);
    CHECK(command("AT+IPHONEACCEV=1,1,") == ACTION_ERROR);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|70\n") != 0);
    CHECK(command("AT+IPHONEACCEV=1,2,0") == ACTION_OK);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|70\n") != 0);

    CHECK(command("AT+BIND=2") == ACTION_OK);
    CHECK(command("AT+BIND=?") == ACTION_BIND_SUPPORTED);
    CHECK(command("AT+BIND?") == ACTION_BIND_ENABLED);
    CHECK(command("AT+BIND=2,") == ACTION_ERROR);
    CHECK(command("AT+BIEV=2,0") == ACTION_OK);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|0\n") != 0);
    CHECK(command("AT+BIEV=2,101") == ACTION_ERROR);
    CHECK(command("AT+BIEV=1,1") == ACTION_OK);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|0\n") != 0);

    setAddress(0xDD8FEEF5, 0xF065);
    deviceName = "Nokia BH-121";
    CHECK(command("AT+XAPL=0000-0000-0100,2") == ACTION_FORWARD);
    CHECK(command("AT+BIEV=2,50") == ACTION_FORWARD);
    CHECK(batteryFile("F065DD8FEEF5")[0] == 0);

    setAddress(0x3AB49A6F, 0x60F4);
    deviceName = "EDIFIER W820BT";
    CHECK(command("AT+BRSF=319") == ACTION_FORWARD);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|") == 0);
    *(u16 *)(connection + OFFSET_REMOTE_FEATURES) = 319;
    strcpy_s((char *)connection + OFFSET_RESPONSE, 1024, "\r\n+BRSF: 999\r\n");
    *(u32 *)(connection + OFFSET_RESPONSE_STATE) = 2;
    ng_after_command(&api, connection, "AT+BRSF=319");
    CHECK(strcmp((char *)connection + OFFSET_RESPONSE, "\r\n+BRSF: 2023\r\n") == 0);

    *(u16 *)(connection + OFFSET_REMOTE_FEATURES) = 63;
    strcpy_s((char *)connection + OFFSET_RESPONSE, 1024, "\r\n+BRSF: 999\r\n");
    ng_after_command(&api, connection, "AT+BRSF=63");
    CHECK(strcmp((char *)connection + OFFSET_RESPONSE, "\r\n+BRSF: 999\r\n") == 0);

    CHECK(command("AT+BIEV=2,55") == ACTION_OK);
    ng_state(&api, connection, 2);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|55\n") != 0);
    ng_state(&api, connection, 0);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|") == 0);

    CHECK(command("AT+BIEV=2,55") == ACTION_OK);
    ng_state(&api, connection, 1);
    CHECK(strstr(batteryFile("60F43AB49A6F"), "batterylevel|") == 0);

    setFile(togglePath, "false");
    CHECK(command("AT+BIEV=2,55") == ACTION_FORWARD);
    puts("native hands-free tests passed");
    return 0;
}
