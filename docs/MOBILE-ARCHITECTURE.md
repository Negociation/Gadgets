# Windows 10 Mobile architecture

This document describes Nokia Gadgets 1.0.23 on Windows 10 Mobile. The reference device is a Lumia 930 (RM-1045), ARM32, running Windows 10 Mobile 10.0.15254. Paths are relative to the repository root.

PC and mobile share one UWP application, one set of device definitions, and one persistence layer. On PC, a full-trust desktop process, `NokiaGadgets.Monitor`, monitors accessories. On mobile, the patched Nokia Device Hub service and a separate Hands-Free patch provide equivalent data to the UWP app through files.

See [ADDING-DEVICES.md](ADDING-DEVICES.md) before adding or changing device support, and [BUILD-AND-DEPLOY.md](BUILD-AND-DEPLOY.md) for builds and tests.

## 1. Overview

```mermaid
flowchart TD
    Accessory[Bluetooth accessory] --> Hub[Nokia Device Hub: NokDeviceHubSvc]
    Accessory --> HFP[Hands-Free service: BTAGService.dll]
    Hub --> OEM[DeviceHub/Devices]
    OEM --> HubPatch[Device Hub patch: Update2/NokCgSvc.dll]
    HubPatch --> Drop[devicehub-drop snapshots]
    HubPatch --> Events[devicehub-events queue]
    HFP --> HF[NokiaGadgets/handsfree battery records]
    HubPatch -->|manufacturer notification trigger| BG[DeviceHubEventTask]
    Timer[15-minute timer] --> BT[AccessoryMonitorTask]
    BG --> Core[Shared Core services]
    BT --> Core
    FG[UWP foreground polling] --> Core
    Drop --> Core
    Events --> Core
    HF --> Core
    Core --> DB[(SQLite: nokia-gadgets.db)]
    Core --> UI[Shared UWP views and view models]
    Core --> Toast[Toast notifications]
    DB --> UI
```

### Projects

| Project | Target | Responsibility |
| --- | --- | --- |
| `src/NokiaGadgets.Domain` | .NET Standard 2.0 | Domain entities and interfaces: `ConnectedDevice`, `AccessoryProfile`, `AccessoryKind`, stores |
| `src/NokiaGadgets.Core` | .NET Standard 2.0 | Shared device catalogs, protocol parsing, battery policies, notifications, event processing |
| `src/NokiaGadgets.Persistence` | .NET Standard 2.0 | SQLite stores shared by the UWP app and the desktop Monitor |
| `src/NokiaGadgets.Uwp.Runtime` | UWP | WinRT adapters and monitoring composition used by foreground and background code |
| `src/NokiaGadgets.Background` | UWP Windows Runtime component | Background task entry points |
| `src/NokiaGadgets.Uwp` | UWP | Shared XAML UI, view models, navigation, settings, DI registration |
| `src/NokiaGadgets.Monitor` | .NET 8 for Windows | Full-trust PC monitor; unused on mobile |
| `tools/devicehub-service` | ARM32 native | Independent Device Hub patch and installer |
| `tools/btag-service` | ARM32 native | Independent Hands-Free patch and installer |

The package identity is `NokiaGadgets.Uwp`, publisher `CN=GadgetHello`. The publisher display name on PC and mobile is `mtiag`; changing only the display name preserves the package identity. The modern AUMID is `NokiaGadgets.Uwp_x0pjpdht0k6c4!App`. The legacy Nokia app is `NokiaCorporation.DeviceHub_6d0q6r3z979nw!App`. The package family name is derived from the signing identity and is hard-coded in both native patches, so changing the signing identity requires changing those patches.

## 2. Platform selection and dependency injection

`src/NokiaGadgets.Core/AccessoryMonitoringContracts.cs` defines `MonitoringPlatform` and the shared interfaces.

| Platform | Selection | Discovery and battery | Connection control | Monitoring lifecycle |
| --- | --- | --- | --- | --- |
| `Desktop` | Device family `Windows.Desktop` | WinRT scan plus Windows and GATT battery sources; desktop Monitor also watches devices | `DesktopAccessoryConnectionRadio` sends commands to the desktop Monitor | Starts the full-trust Monitor |
| `MobileModern` | Mobile with "Usar Gadgets moderno" enabled | Device Hub snapshots, Hands-Free records, then fallbacks | `MobileAccessoryConnectionRadio` uses the OEM radio controller | Timer and Device Hub manufacturer trigger |
| `MobileLegacy` | Mobile with the setting disabled (default) | WinRT scan and fallback battery reader | `MobileAccessoryConnectionRadio` | Timer; Device Hub continues serving the legacy app |

Composition roots:

- `src/NokiaGadgets.Uwp.Runtime/Services/WinRtMonitoringComposition.cs`: selects the platform and creates the scanner, battery reader, catalog, battery refresh service, and change coordinator.
- `src/NokiaGadgets.Uwp/Services/MonitoringCompositionRoot.cs`: registers those services and the connection and lifecycle implementations in `IServiceCollection`.
- `src/NokiaGadgets.Monitor/DesktopMonitorComposition.cs`: creates the desktop Monitor watchers.

The foreground composition is cached for the lifetime of the process. Background tasks call `SelectCurrent()` each time they run. Put platform-specific transport behavior behind an interface and select it in a composition root.

### Mode toggle

`WinRtModernGadgetsSettings` stores the preference in `LocalSettings` and writes `true` or `false` to two copies of `modern-gadgets.txt`: one in the app's `LocalState` and one in the shared mailbox. Both the modern-mode and background-execution settings default to disabled.

The native services apply a change on their next cycle or command. The user must close and reopen the app to apply the change to every screen.

### Desktop counterpart

On PC, `DesktopMonitorComposition` creates watchers for Bluetooth accessories, Windows notifications, Treasure Tag alerts, audio endpoints, and the automatic setup wizard. The Monitor also watches Focus Assist and radio commands.

- The Monitor sends notices to `MonitorAppServiceHost` through the app service `com.gadgethello.nokiegadgets.monitor`. The app accepts only callers from the same package family.
- The app sends radio commands through `bluetooth-radio-command.txt`; `BluetoothRadioCommandWatcher` writes the result to `bluetooth-radio-result.txt`.
- The Monitor writes `monitor-alive.txt` every 2 seconds. While that heartbeat is at most 8 seconds old, the Monitor owns Treasure Tag GATT access. Otherwise, `WinRtTreasureTagAlertWatcher` in the UWP runtime handles it.
- Desktop builds (every platform except ARM32) generate a manifest from `Package.appxmanifest` that adds `windows.fullTrustProcess` and `runFullTrust`, allowing the app to launch the Monitor. ARM32 builds use the base manifest without these declarations because Windows 10 Mobile does not support full-trust processes. If the Monitor heartbeat is alive, the app sends radio commands to the running Monitor directly.

## 3. File-based contracts

Define these roots:

- `OEM` = `C:\Data\SharedData\OEM\Public\Nokia\DeviceHub`
- `MAILBOX` = `OEM\NokiaGadgets`
- `LOCAL` = `C:\Data\Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState`

Managed constants are in `src/NokiaGadgets.Core/DeviceHubServiceContract.cs`.

| Location | Writer | Content |
| --- | --- | --- |
| `OEM\Devices\*` | Original Nokia Device Hub | Current accessory state |
| `LOCAL\devicehub-drop\*`, `MAILBOX\devicehub-drop\*` | Device Hub patch | Copies of the accessory state |
| `LOCAL\modern-gadgets.txt`, `MAILBOX\modern-gadgets.txt` | App | Mode toggle |
| `LOCAL\devicehub-events\*.evt`, `MAILBOX\devicehub-events\*.evt` | Device Hub patch | Ordered connection and low-battery events |
| `LOCAL\service-battery-<ADDRESS>.txt`, `MAILBOX\service-battery-<ADDRESS>.txt` | Device Hub patch | Battery read from Windows Plug and Play properties, plus diagnostics |
| `MAILBOX\handsfree\handsfree-battery-<ADDRESS>.txt` | Hands-Free patch | Battery received over the existing Hands-Free connection |
| `MAILBOX\devicehub-state.bin` | Device Hub patch | Persisted previous device states and event sequence |
| `MAILBOX\previous-aumid.bin` | Device Hub patch | Saved OEM launch target |
| `MAILBOX\devicehub-events-status.txt` | Device Hub patch | Last trigger or event-write status |
| `OEM\nokia-gadgets-patch.log` | Device Hub patch | Native service log |
| `LOCAL\devicehub-events-cursor.txt` | App | Last processed event and per-device sequence |

`<ADDRESS>` in supplemental battery file names is 12 uppercase hexadecimal digits without separators.

### Device snapshot

```text
eventname|btdeviceevent
name|Example Headset
btaddress|AA:BB:CC:DD:EE:FF
state|BDS_CONNECTED
batterylevel|80
chargingstatus|1
```

Each line is `key|value`. `BDS_CONNECTED` means connected; `BDS_PAIRED` means paired and disconnected. A missing `batterylevel` means unknown. The parser is `src/NokiaGadgets.Core/DeviceHubDeviceFile.cs`.

`DeviceHubDropSelection.ReadNewest` selects the most recently modified valid copy for each address from the two drop folders. `WinRtDeviceHubDropReader` then fills missing battery values from the Plug and Play records and, after that, from the Hands-Free records.

Supplemental battery records end with `end|1`. `DeviceHubServiceBattery` accepts a value only when the record is complete, the address matches, and the percentage is between 0 and 100.

## 4. Device Hub service patch

Source: `tools/devicehub-service/`.

The Windows service `NokDeviceHubSvc` runs as LocalSystem. `Windows\System32\NokCgSvc.dll` is the host, which loads the plugin `OEM\Service\update2\NokCgSvc.dll`. The patch replaces only the Update2 plugin.

`patch_nokcgsvc.py` checks the SHA-256 of the original binary and adds a `.ngsvc` section containing the compiled `devicehub_events.c`. The compiled code is committed as `devicehub_events.json`, so installing requires Python and its packages but no C compiler.

### Worker and routing

A worker runs every 2 seconds. In modern mode it publishes snapshots and events for the modern app.

- The service filters which app may act as its client, accepting the modern or legacy package according to the toggle.
- It redirects OEM manufacturer notification triggers to `NokiaGadgets.Background.DeviceHubEventTask`.
- It sets `HKLM\SOFTWARE\Microsoft\Shell\OEM\SmartCoverSettings\AUMID` to the modern app and saves the previous value.
- It suppresses the original launches of the legacy app in modern mode, preventing duplicate legacy behavior.
- Switching to legacy mode restores the previous AUMID (or the legacy AUMID) and resets the event baseline.

### Event generation

`ng_scan` tracks up to 64 devices. The first scan after initialization stores a baseline without emitting events. Later scans emit:

- `connected`: a device connected, or a new device appeared connected.
- `disconnected`: a connected device disconnected.
- `lowbattery`: a connected device reached 20% or less, and again when it crosses 15%, 10%, or 5%.

Files named `BDS_UNKNOWN` are ignored. Each event file is named with an 8-digit hexadecimal sequence, for example `0000002A.evt`, and contains `seq`, `event`, `time` (hexadecimal Windows FILETIME), the device fields, and `end|1`. The service retains the latest 64 events.

After writing events, the service raises the manufacturer notification trigger. A failed trigger is retried on subsequent scans, up to 3 failed attempts.

### Plug and Play battery

When a connected device has no battery value, Device Hub queries the Windows battery property on present `BTHENUM`, `BTHLE`, and `BTHLEDEVICE` nodes, preferring the Hands-Free node. It refreshes these properties every 5 scans and on reconnection. The reference phone does not publish this property for the Edifier W820BT, which is why the separate Hands-Free patch exists.

## 5. Hands-Free service patch

Source: `tools/btag-service/`. This patch is installed and removed independently of Device Hub. It targets `Windows\System32\BTAGService.dll` version 10.0.15254.603, identified by SHA-256.

Classic headsets such as the Edifier W820BT report battery over the Hands-Free Profile. The original service does not recognize these battery commands. The user confirmed on the Lumia that version 1.0.18 displays the battery level.

`patch_btagservice.py` adds `.ngbtag` and `.ngreloc` sections and redirects four call sites: the AT command processor and three connection-state transitions. `BTAGService.dll` uses Control Flow Guard, so the hooks call original functions through direct branches.

| Command from headset | Patch behavior |
| --- | --- |
| `AT+BRSF=...` | Clears the previous battery record and forwards the command. If the headset supports HF indicators, adds the audio gateway indicator feature to the `+BRSF` response. |
| `AT+XAPL=...` | Advertises support for Apple-style battery reporting. |
| `AT+IPHONEACCEV=...` | Reads key 1, a value from 0 to 9, and stores `(value + 1) * 10` percent. |
| `AT+BIND...` | Advertises HFP indicator 2 (battery). |
| `AT+BIEV=2,<0-100>` | Stores the reported percentage directly. |
| Any other command | Forwards to the original handler, including call commands. |

The patch handles battery commands only when `MAILBOX\modern-gadgets.txt` is `true` and the device is not a mapped Nokia accessory. It looks up the device name in `HKLM\SYSTEM\CurrentControlSet\Services\BTHPort\Parameters\Devices\<lowercase address>` (`Name` and `FriendlyName`). The exclusion list is `isMappedNokiaName` in `btag_battery.c`.

Records are fixed at 256 bytes:

```text
btaddress|AABBCCDDEEFF
batterylevel|80
protocol|apple
state|reported
end|1
```

The remaining bytes are newlines. The record is cleared when the connection starts, when `AT+BRSF` renegotiates, and when the connection ends. Hooks preserve the Windows last-error value.

`BTAGService` runs under the restricted `WPNONETWORK` account. Its installer grants the service SID write access to the `handsfree` folder and read access to the mailbox.

## 6. Discovery and listing

`DeviceCatalogService.LoadListingAsync` reads stored devices from SQLite first. `RefreshAsync` scans, merges the result with newer live connection changes, saves it, and returns visible tiles.

On both PC and mobile, `DevicesViewModel` displays the SQLite listing before checking the Bluetooth radio or scanning. Scanning runs in the background. `IProgressiveBluetoothScanner` reports discovered devices before slow battery reads finish, so the listing can update connection states and then fill in battery levels; only the final scan is saved. `SharedScanCoordinator` lets concurrent scans from the same source share one scan. `ListingCollectionReconciler` updates existing tiles in place and adds, removes, or moves only the tiles that changed. The grid and the list use separate item templates, and only the visible control is bound to the collection. When the header and listing scroll together, `DevicesPage` updates the listing height whenever the visible collection changes, including when saved devices load after navigating back, without waiting for the background scan to finish.

`BatteryBadge` and `DeviceListingDetails` show battery levels, including `0`, and the `N/A` indicator only while the device is connected.

`WinRtBluetoothScanner` receives an `IBluetoothScanSource` (`src/NokiaGadgets.Uwp.Runtime/Services/BluetoothScanSources.cs`). In modern mobile mode, `DeviceHubBatteryMerge.ApplyAuthoritative` makes Device Hub authoritative for connection state and adds devices that exist only in Device Hub. A disconnected Device Hub entry clears the battery and charging state.

`NokiaAccessoryCatalog.Resolve` maps each device to a shared `AccessoryProfile`. Unrecognized audio devices are grouped as generic audio. Docks and Type Cover are outside the supported device scope.

NFC accessories are stored separately and merged into the listing by `DeviceCatalogService`.

## 7. Battery reading

`WinRtFallbackBatteryReader.ReadDeviceBatteryAsync` serializes reads per device and returns the first available value:

1. Modern mobile only: if Device Hub reports the device as disconnected, clear the cache and return no value.
2. Modern mobile only: Device Hub battery, including Plug and Play and merged Hands-Free values.
3. Modern mobile only: read the Hands-Free record directly, which also covers devices absent from Device Hub.
4. `AccessoryBatteryCache`: successful reads last 5 minutes; failed reads last 1 minute.
5. Windows battery property (`WinRtHandsFreeBatteryReader`).
6. GATT battery service `0x180F`, characteristic `0x2A19`.
7. JBL vendor protocol, for supported JBL devices.
8. Classic RFCOMM battery protocols, when `ClassicBatteryRfcomm.ShouldQuery` allows it.
9. Mobile audio devices: one direct Hands-Free attempt per connection cycle (`WinRtDirectHandsFreeBatteryReader`). On the reference phone, opening this separate channel failed with `HostIsDown`.

After fallback reads, modern mobile mode checks Device Hub again and discards the result if the device disconnected.

`AccessoryGattBatteryPolicy` enables generic battery handling for every Bluetooth device except mapped Nokia accessories. NFC and wired devices are excluded. `GenericGattBattery.Parse` accepts a byte from 0 to 100 or a numeric text value. A real `0` is a valid battery level. Missing or invalid values remain `null`, and `BatteryBadge` displays `N/A` for connected generic devices.

Prefer data from an existing connection. The Device Hub and Hands-Free patches provide this data without opening another Bluetooth channel.

`AccessoryBatteryRefreshService` persists refreshed values through `DeviceCatalogService.ApplyBatteryAsync`, which ignores deleted and disconnected devices.

On PC, `src/NokiaGadgets.Monitor/MonitorBatteryReader.cs` reads the Windows Hands-Free battery property, `System.Devices.BatteryLife`, and then GATT. All readers return the same normalized percentage.

## 8. Events and notifications

Three consumers process mobile changes:

| Consumer | Behavior |
| --- | --- |
| `ForegroundAccessoryEvents` | In modern mode, polls events every 2 seconds and refreshes battery every 10 seconds and after events |
| `DeviceHubEventTask` | Started by the OEM trigger; processes queued events, waits 2.5 seconds and retries once if none are available, then refreshes battery |
| `AccessoryMonitorTask` | Timer with a 15-minute interval; processes events, refreshes the catalog, and observes the resulting snapshot |

Background tasks run only when "Executar em segundo plano" is enabled. `AccessoryMonitorHost` registers the timer and, in modern mode, the `DeviceManufacturerNotificationTrigger`.

`DeviceHubEventQueue` merges both copies of the event queue by sequence number. It stops at an incomplete record so a later read can retry it. The cursor advances after each event is applied.

`AccessoryChangeCoordinator` is the single path for connection and disconnection notifications on both platforms. It holds a file lock (`FileAccessoryNotificationLock`, 15-second timeout) shared by the UI, background tasks, and other processes. Under that lock it updates SQLite, clears battery cache on mobile connection transitions, and passes the change to `AccessoryNotificationService`.

`AccessoryNotificationService` compares changes with persisted snapshots and applies per-device notification settings. `AccessoryToastIdentity` gives connection toasts a stable tag per device in the `accessory-connection` group, so a newer connection toast replaces the previous one. Route new connection changes through this coordinator.

### Treasure Tag notifications

The app sends alerts to a Treasure Tag by writing to the Immediate Alert service `0x1802`, characteristic `0x2A06`, through `WinRtGattAccessoryClient`. `DeviceDetailViewModel.WriteImmediateAlertAsync` sends manual alerts on both platforms. Forwarding system notifications to Treasure Tags is implemented only on PC, through the desktop Monitor and `MonitorAppServiceHost`; Windows 10 Mobile does not forward phone notifications to the tag.

`BluetoothLEDevice.BluetoothDeviceId` was added in Windows 10 1709 (Fall Creators Update, Universal API contract 5). Windows 10 Mobile 10.0.15254 is based on Windows 10 1703 and provides contract 4. `WinRtGattSessions` checks the contract at runtime. When `BluetoothDeviceId` is unavailable, it discovers the requested GATT service first and obtains the session from `GattDeviceService.Session`, which exists since contract 4. The asynchronous service and characteristic discovery APIs are also available since contract 4. If maintaining a session is unavailable, the app logs the error and still performs the GATT operation. Disconnect holds continue to block GATT operations. On the same older systems, `WinRtSharedGattBatteryReader` skips the cached-service selector that depends on `BluetoothDeviceId` and discovers the battery service directly on the existing connection, without maintaining a session.

In both mobile modes, `WinRtTreasureTagBackground` registers a `GattCharacteristicNotificationTrigger` for the key-press characteristic of each Treasure Tag and Treasure Tag Plus, and for the motion characteristic of Treasure Tag Plus. These registrations require "Executar em segundo plano". Windows starts `NokiaGadgets.Background.TreasureTagGattTask`, declared in the manifest with task type `bluetooth`, even when the app is closed or suspended. The task uses the same shared alert policy, mute settings, and toast content as the foreground watcher.

The task name stores the device address and alert kind. Registration is synchronized when mobile monitoring starts, every four seconds while the foreground watcher runs, after a manual connection, and when the timer or Device Hub background task runs. A new trigger is registered only while the tag is connected. An existing trigger remains registered during a temporary loss of radio contact.

Deleting a device unregisters its triggers through `WinRtDeviceStoreFactory`, and manual disconnection unregisters them before releasing the connection, because Windows keeps a BLE device connected while a GATT trigger is registered. Disabling background execution unregisters all Treasure Tag triggers. Triggers are restored when the device is added again, the user reconnects it, or background execution is enabled again. The synchronizer checks the current device state before and after registering to avoid restoring a trigger for a device that was just removed.

`LOCAL\treasure-tag-alerts-<ADDRESS>.txt` stores recent key-press and motion deliveries under a shared file lock. `FileTreasureTagAlertDeduplicator` pairs deliveries from the foreground and background sources within 10 seconds and applies the existing two-second debounce, so one press produces one notification. Device deletion removes this file.

On PC, the UWP app does not register these mobile background triggers. The full-trust desktop Monitor continues to own Treasure Tag GATT access while its heartbeat is alive, and `WinRtTreasureTagAlertWatcher` remains the UWP fallback.

## 9. Persistence, deletion, and setup

The database is `LOCAL\nokia-gadgets.db`. On PC, the UWP app and the desktop Monitor use the same database. Deletion behaves the same on both platforms.

1. Removing a device archives it in `deleted_devices`, with its own ID and deletion time, and deletes the active local record.
2. Related pins, setup state, locations, reminder icons, and external local settings are cleared (`DeletedDeviceDataCleaner`).
3. After deleting the local record, `DeviceRemoval` disconnects a Bluetooth accessory through `WinRtBluetoothConnectionController`. The Bluetooth pairing remains in Windows. The legacy Nokia Gadgets app removed devices by unpairing them. NFC and wired devices are only deleted locally.
   - Both platforms release the app's GATT sessions and Treasure Tag subscriptions, including the GATT services those subscriptions opened.
   - On mobile, the OEM radio controller disconnects the device. In modern mode, a connection reported only by Device Hub also triggers this disconnection.
   - On PC, the Monitor releases its own sessions and sends `IOCTL_BTH_DISCONNECT_DEVICE`. Removal keeps classic audio services enabled, whereas the separate manual Disconnect action disables them until the user connects again.
   - If disconnection fails, the device remains removed and the app shows an error. Windows or another application can still keep a BLE connection open.
4. If the device was connected when removed, it stays deleted until a disconnection is observed. When removal itself successfully disconnects the device, `DeviceRemoval` records that disconnection in SQLite. For five seconds afterward, a connected snapshot does not restore the device, because Device Hub may still publish the previous connection. A later connection restores it as a new record, even if the app was suspended while the user used Windows Bluetooth settings. If a full scan observes that a deleted Bluetooth device was unpaired, pairing it again restores it even if it is not yet connected. If disconnection during removal fails, the device stays deleted until a disconnection is observed. The user can also add it manually. Scans do not read battery data from deleted devices.
   - The upgrade to this version clears the waiting state of Bluetooth devices removed by earlier versions, so a device that is already connected again reappears on the next scan.
   - When the app returns to the foreground, `DevicesPage` refreshes the listing in the background. If deleted devices remain, it performs one follow-up refresh after five seconds.
5. Events that occurred before the deletion are ignored.
6. A restored Bluetooth device is marked as pending setup, and the setup wizard starts again as soon as the reconnected device is displayed. This includes generic Bluetooth accessories, which use the generic wizard, and respects the automatic wizard setting. Restoration preserves the device's Bluetooth audio type when the reconnecting source does not report it. In the background, the app can show a setup notification.

Scans capture a deletion token before scanning so that a concurrent scan does not undo a deletion or restoration. Implementation: `src/NokiaGadgets.Persistence/SqliteDeviceStore.Deletion.cs`. When adding per-device stored data, add its cleanup to this deletion flow.

## 10. Connections, UI, and navigation

`WinRtBluetoothConnectionController` uses the injected `IAccessoryConnectionRadio`. On mobile, `WinRtBtRadioController` calls the OEM Device Hub radio controller described by `DeviceHubRadioProxy`. On desktop, commands go through `WinRtBluetoothRadioBridge`.

The same XAML pages and view models render both platforms. Device-specific presentation is selected by `DeviceViewCatalog` and `DeviceViewModelCatalog`.

- `ShellLayout` selects the navigation pane: `Left` at 800 px and above, `LeftCompact` from 500 to 799 px, and `LeftMinimal` below 500 px.
- The search box opacity is 0.9; disconnected tiles use opacity 0.4.
- `LocalBackStack` lets pages register handlers for the hardware Back button. The most recently registered handler runs first.

## 11. Installation and maintenance

The phone needs Root Access enabled with WPInternals so that it loads patched system DLLs. Both installers run on the PC while the phone is in Mass Storage Mode. The phone owner runs the installers.

1. Connect the phone in Mass Storage Mode. Decline any Windows prompt to format a phone disk.
2. Run `tools\devicehub-service\install.cmd` and/or `tools\btag-service\install.cmd` as administrator.
3. Wait for `Pronto`, safely eject the disk, and restart the phone.
4. Install the ARM32 app package (1.0.18 or later for Hands-Free battery).
5. Enable "Usar Gadgets moderno" and, for notifications while the app is closed, "Executar em segundo plano". Restart the app and reconnect the accessory.

Each installer verifies hashes, saves the original binary on the PC in its `backup\` folder and on the phone, and rejects unknown binaries. Keep the PC backups: uninstall uses them. Each folder has an `uninstall.cmd` that restores only its own service. The Hands-Free installer also saves and restores the original file owner and permissions.

| Patch | PC backup | Phone backup |
| --- | --- | --- |
| Device Hub | `tools/devicehub-service/backup/` | `NokCgSvc.nokia.dll` next to the Update2 plugin |
| Hands-Free | `tools/btag-service/backup/BTAGService.dll` | `Windows\System32\BTAGService.original.dll` |

Before uninstalling the Device Hub patch, turn off "Usar Gadgets moderno" and allow the service to restore the previous OEM launch target. The Device Hub uninstaller restores the DLL and leaves the mailbox data and the registry launch target unchanged.

After changing the Hands-Free patch, verify both battery reporting and a phone call, because that service handles calls.

## 12. Diagnostics

| Source | What to check |
| --- | --- |
| App debug page | Exported diagnostic log |
| `LOCAL\diagnostics.log` | `composition`, `scan`, `oem-drop`, `service-battery`, `battery`, `gatt`, `accessory-change`, `oem-trigger`, `monitor` entries |
| `LOCAL\monitor-registration.txt`, `LOCAL\monitor-last-run.txt`, `LOCAL\monitor-error.txt` | Background registration, last run, and errors |
| `LOCAL\unhandled-errors.log`, `LOCAL\crash.txt` | Unhandled exceptions and crashes |
| `OEM\nokia-gadgets-patch.log` | Latest Device Hub worker cycle; overwritten on each cycle |
| `MAILBOX\devicehub-events-status.txt` | Native event and trigger status |

If a battery level is missing, check the mode toggle, confirm the device is connected, reconnect it so the headset renegotiates, and inspect the `battery` and `service-battery` log entries.

## 13. Limits

- Native patches support only the exact verified binaries. A phone OS or Device Hub update requires a new analysis and a new patch.
- Device Hub event tracking stores up to 64 devices and retains 64 events. The service copies current device files and does not remove previously copied snapshots when an original file disappears.
- Native Device Hub low-battery events use Device Hub and Plug and Play values; the native worker does not read the separate Hands-Free records.
- The RFCOMM fallback can probe several vendor services on generic devices, which adds delay when no earlier source returns a battery level.
- Some JBL and other third-party controls are experimental or incomplete; see [JBL-PORTABLE.md](JBL-PORTABLE.md), [JBL-PARTYBOX.md](JBL-PARTYBOX.md), and [PAIRFREE.md](PAIRFREE.md).
