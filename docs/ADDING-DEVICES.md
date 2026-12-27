# Adding device support for PC and mobile

This guide is for developers and AI agents adding support for an accessory. It covers both Windows PC and Windows 10 Mobile.

## 1. One specification per device

A device supported on both platforms must have one shared specification. Define it once in `src/NokiaGadgets.Domain` and `src/NokiaGadgets.Core`. The UWP app (PC and mobile) and the desktop Monitor all reference these projects.

The shared specification includes:

- Identity and name matching
- Transport, service UUIDs, and characteristic UUIDs
- Protocol encoding and decoding
- Capabilities, controls, and allowed value ranges
- Battery conversion, including the meaning of `0` and unavailable values
- Icons, setup wizard, and notifications

Only the mechanism that obtains or sends data may differ by platform. For example, PC reads a classic headset's battery from Windows properties, while mobile reads a file written by the Hands-Free patch. Both must produce the same normalized percentage and the same UI.

If a platform cannot support a capability, keep the shared definition, isolate the limitation in the platform adapter selected by the composition root, and document the limitation in the device's documentation. Use runtime API checks for APIs newer than the minimum supported Windows version.

Before starting, record the specification in the change or in `docs/`:

```text
Device: <manufacturer and model>
Bluetooth names / aliases: <exact names>
Transport: <BLE GATT | classic RFCOMM | NFC | wired>
Services and characteristics: <UUIDs>
Battery: <source, encoding, valid range>
Controls: <commands and ranges>
UI family: <existing family>
Platform limitations: <none, or the specific limitation and reason>
Source and license: <where the protocol information came from>
```

## 2. Choose the smallest change

| Situation | Action |
| --- | --- |
| Unknown Bluetooth device that only needs listing and standard battery | No code change is required; pair the device and refresh the list. The list of nearby unpaired devices shows only recognized devices and Bluetooth audio (`UnpairedAccessoryDiscovery`) |
| New model in an existing family | Add the model to that family's catalog |
| New device with its own identity or artwork | Add an `AccessoryKind` and a profile |
| New device with a custom protocol or controls | Add a profile and shared protocol code, then connect platform adapters |
| New Nokia accessory with Nokia-specific battery behavior | Add a profile and review the mapped Nokia exclusions |

## 3. How devices are recognized

`NokiaAccessoryCatalog.Resolve(string)` in `src/NokiaGadgets.Core/NokiaAccessoryCatalog.cs` is the central resolver. It uses case-insensitive matching, mostly substrings. The first match wins, in this order:

1. Treasure Tag Mini, Treasure Tag Plus, other Treasure Tags
2. Wireless chargers
3. Nokia BH-121, MD-12, BH-907, BH-940, BH-222
4. JBL PlayUp and JBL PowerUp
5. JBL PartyBox, JBL portable speakers, JBL headphones
6. Any other name containing `JBL` (unknown kind, JBL wordmark)
7. `PairFreeDeviceCatalog` models, then `PairFreeBrandCatalog` brands
8. Edifier W820BT
9. Nokia DT-910 and CR-200
10. Surface pens, mice, and keyboards
11. Xbox controllers (unknown kind, Xbox icon)
12. Unknown Bluetooth device

The overload `Resolve(ConnectedDevice)` maps an unknown device to `GenericAudioCatalog` when the device has a Bluetooth or wired audio link. Generic audio is a category shared by unrecognized audio devices.

Because matching is ordered, a new rule placed after a broad rule may never run. For example, any name containing `JBL` stops at step 6, and a brand recognized by PairFree stops at step 7. Put specific names before broader ones, as the catalog does for Surface Slim Pen 2 before Surface Slim Pen.

## 4. Add a model to an existing family

1. Write a test in `tests/NokiaGadgets.Core.Tests` showing that the new name resolves to the expected kind. See `NokiaAccessoryCatalogTests.cs`.
2. Add the model:
   - JBL portable: `JblPortableCatalog.Models`; also check `JblSpeakerCatalog.FamilyFor` and select the equalizer family if the model supports one (`JblPortableEq`, `JblEqFamily`).
   - JBL PartyBox: `JblPartyBoxCatalog.Models`.
   - JBL headphones: `JblHeadphoneCatalog`.
   - Other headset brands: `PairFreeDeviceCatalog.All`, using `new PairFreeDevice(name, brand, iconKey)`. The longest matching model name wins.
   - Surface: add a profile to `NokiaAccessoryCatalog.All`, add name matching, and include the kind in the appropriate group in `SurfaceAccessoryCatalog`.
3. Run the tests. The change applies to PC and mobile automatically.

## 5. Add a new device profile

### 5.1 Tests first

Add tests describing the expected behavior and confirm they fail. Cover the canonical name, aliases, case differences, and similar names that must still resolve to existing devices.

### 5.2 Identity and profile

1. Append a new value to `src/NokiaGadgets.Domain/AccessoryKind.cs`. Keep existing values and their order: NFC records store the numeric value in SQLite.
2. Add UUIDs to `src/NokiaGadgets.Domain/NokiaUuids.cs` or to a vendor-specific UUID class such as `JblUuids.cs`.
3. Add an `AccessoryProfile` to `NokiaAccessoryCatalog.All`. Existing helpers:
   - `Classic(...)`: classic RFCOMM accessory.
   - `ClassicAudio(...)`: classic audio device using Hands-Free and Headset services, as used by the Edifier W820BT.
   - `SurfaceBle(...)`: BLE device exposing standard Device Information and Battery services.
   - `Treasure(...)`, `WirelessCharger()`, `JblControl(...)`: specialized families.
   - `Other(...)`: NFC or other transport.
   - Construct `AccessoryProfile` directly for a different combination.
4. Add the matching rule to `Resolve(string)`.

Example profile for an existing classic headset:

```csharp
ClassicAudio("Edifier W820BT", AccessoryKind.W820Bt, "w820bt"),
```

Search the repository for an existing kind with similar behavior, such as `AccessoryKind.W820Bt`, to find every catalog that needs the new kind.

### 5.3 Artwork

Add PNG files to `src/NokiaGadgets.Uwp/Assets/Devices/`:

| File | Registration in `src/NokiaGadgets.Core/ListingTileIcon.cs` |
| --- | --- |
| `Assets/Devices/<iconKey>.png` | `HasDeviceArt` |
| `Assets/Devices/List/<iconKey>.png` | `HasListIcon` |
| `Assets/Devices/Tiles/<iconKey>.png` | `HasSquareTile` |

The UWP project includes these PNG folders with wildcards. Missing artwork falls back to generic images. Keep the original PlayUp and PowerUp artwork. Unmapped JBL devices use the JBL wordmark. Do not copy Surface images or tables from third-party sources.

### 5.4 Presentation, setup, and notifications

| Concern | File in `src/NokiaGadgets.Core` unless noted |
| --- | --- |
| Tabs, find actions, customization controls | `AccessoryPivotCatalog.cs` |
| Customize view family | `DeviceViewCatalog.cs` |
| View model family | `DeviceViewModelCatalog.cs` |
| Detail page options | `DeviceOptionCatalog.cs` |
| Additional detail sections | `DeviceExtraSectionCatalog.cs` |
| Setup wizard | `DeviceWizardCatalog.cs` |
| Media controls | `AccessoryMediaCatalog.cs` |
| Map marker | `FindMapPinIcon.cs` |
| Battery availability for low-battery notification settings | `AccessoryBatteryCatalog.cs` |
| Notification options | `DeviceNotificationCatalog.cs` |

Reuse an existing family whenever possible. A new kind that is not mapped uses the generic view, generic controls, and generic Bluetooth wizard.

If the device has a battery, add its kind to `AccessoryBatteryCatalog.HasAccessoryBattery` so users can configure low-battery notifications.

For a genuinely new UI family, add values to `DeviceViewFamily` and `DeviceViewModelFamily`, then update:

- `src/NokiaGadgets.Uwp/ViewModels/DeviceDetailViewModelFactory.cs`
- `src/NokiaGadgets.Uwp/ViewModels/DevicePageViewModelFactory.cs`
- `src/NokiaGadgets.Uwp/Views/DeviceCustomizeViewFactory.cs`

`JblControlDetailViewModel` and `src/NokiaGadgets.Uwp/Views/JblControl/` are an example of a custom family. The UWP UI is shared by PC and mobile. Custom commands are dispatched in `src/NokiaGadgets.Uwp/Views/DeviceDetailPage.Customize.cs`; check `GattCommandGuard` when adding GATT writes. For NFC accessories, update `NokiaNfcUriParser.KindFromProduct`.

### 5.5 Project files and localization

- SDK-style projects (`Domain`, `Core`, `Persistence`, `Monitor`, tests) include C# files automatically.
- `NokiaGadgets.Uwp`, `NokiaGadgets.Uwp.Runtime`, and `NokiaGadgets.Background` are old-style projects. Add a `<Compile Include="..." />` entry for each new C# file and a `<Page Include="..." />` entry for each new XAML file.
- Add user-visible strings to all seven languages under `src/NokiaGadgets.Uwp/Strings/`: pt-BR, en-US, es-ES, nl-NL, id-ID, it-IT, pl-PL. For keys referenced from code, also add the key to `src/NokiaGadgets.Core/UiStringKeys.cs`, including its `All` array. Edit the affected entries and review the diff. `tools/generate_ui_strings.py` rewrites every resource file and currently contains fewer translations than the resource files, so running it would remove existing translations.

## 6. Add a custom protocol

1. Implement encoding and decoding as pure C# in `NokiaGadgets.Core`, targeting .NET Standard 2.0. Return normalized values and `null` for invalid data. `JblBattery.cs` and `JblAaFrame.cs` are examples.
2. Declare new GATT or RFCOMM service UUIDs in `src/NokiaGadgets.Uwp/Package.appxmanifest` under `bluetooth.genericAttributeProfile` or `bluetooth.rfcomm`. The same manifest is used on PC and mobile.
3. Use `IGattAccessoryClient` for shared GATT exchanges. Prefer reading data from the connection that already exists.
4. Connect the protocol to each consumer that needs it:
   - **UWP on PC and mobile:** `src/NokiaGadgets.Uwp.Runtime/Services/WinRtFallbackBatteryReader.cs` for battery. Vendor GATT access can go in `WinRtAccessoryGattBatteryReader.cs`.
   - **PC desktop Monitor:** `src/NokiaGadgets.Monitor/MonitorBatteryReader.cs` if the Monitor should also report the value. The Monitor communicates with the app through the app service `com.gadgethello.nokiegadgets.monitor`.
   - **Classic RFCOMM:** `src/NokiaGadgets.Core/ClassicBatteryRfcomm.cs` selects service UUIDs; the UWP reader is `WinRtClassicBatteryReader`.
   - **Mobile native services:** change these only if the existing managed APIs and published data cannot obtain the value. See [MOBILE-ARCHITECTURE.md](MOBILE-ARCHITECTURE.md).
5. Select platform-specific implementations in the composition roots: `WinRtMonitoringComposition`, `MonitoringCompositionRoot`, and `DesktopMonitorComposition`.
6. If the device stores per-device data, clear that data on deletion in `SqliteDeviceStore.Deletion.cs` or `DeletedDeviceDataCleaner.cs`.

### Battery rules

- Every Bluetooth device except mapped Nokia accessories uses generic battery handling automatically: GATT `0x180F` / `0x2A19`, Windows battery data, and, on modern mobile, the Hands-Free patch.
- `0` is a valid level. Unavailable data is `null` and displays as `N/A` for connected generic devices.
- Existing Device Hub battery values take priority over supplemental Hands-Free values.
- On PC, the desktop Monitor owns Treasure Tag GATT access while its heartbeat is alive (no older than 8 seconds). Preserve this ownership when adding GATT access.

### Adding a mapped Nokia accessory

Only exclude a device from generic battery handling if it has its own Nokia battery implementation.

1. Add the profile and kind as described above.
2. Add the kind to `AccessoryGattBatteryPolicy.IsMappedNokia`.
3. Add the same name patterns to `isMappedNokiaName` in `tools/btag-service/btag_battery.c`, so the native Hands-Free service leaves that device to the original handler.
4. Rebuild and reinstall the Hands-Free patch if the native code changed.
5. Test both the new Nokia device and a non-Nokia device to ensure the latter still uses generic battery handling.

## Current differences between implementations

PC and mobile resolve devices through the same catalog. The following implementation differences remain and should be considered when changing a device:

- The desktop Monitor has its own battery reader. It reads Windows battery properties and standard GATT, while the shared UWP reader also supports JBL and classic RFCOMM battery protocols.
- The native Hands-Free patch duplicates the mapped Nokia exclusion list. Include every alias of a new mapped Nokia device in both lists.
- Device Hub can fill a missing battery value from Windows Plug and Play properties for any device, including mapped Nokia devices. The original Device Hub value keeps priority.
- JBL PlayUp and JBL PowerUp are recognized profiles that still use generic battery handling.
- View families and view model families are maintained in two separate catalogs.

When adding a capability, check each of these consumers so the device behaves consistently on both platforms.

## 7. Licensing

- This repository is GPL-3.0.
- JBLControl is MIT-licensed; see [JBL-PORTABLE.md](JBL-PORTABLE.md).
- From PairFree, use only protocol facts and Bluetooth names; see [PAIRFREE.md](PAIRFREE.md).
- Record the source and license of any new protocol or artwork.

## 8. Verification checklist

- [ ] Shared tests cover recognition, aliases, collisions with existing devices, and protocol parsing.
- [ ] The same profile, capabilities, artwork, and battery semantics are used on PC and mobile.
- [ ] New UWP files are registered in the project files.
- [ ] New service UUIDs are declared in the manifest.
- [ ] Desktop Monitor and mobile adapters both deliver the device data.
- [ ] Deletion and re-adding the device work.
- [ ] `dotnet test tests/NokiaGadgets.Core.Tests/NokiaGadgets.Core.Tests.csproj` passes, apart from documented existing failures.
- [ ] The x64 desktop build and the ARM32 mobile build compile.
- [ ] The UI was checked on desktop and at a narrow mobile width.
- [ ] The device documentation lists any platform limitation.

See [BUILD-AND-DEPLOY.md](BUILD-AND-DEPLOY.md) for commands.
