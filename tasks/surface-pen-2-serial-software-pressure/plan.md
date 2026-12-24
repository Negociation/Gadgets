# Implementation Plan: Surface Slim Pen 2 serial, software, pressure curves, and Windows Ink

## Overview

Show GATT Device Information strings on the Surface Slim Pen 2 page, add a local Customize slider that swaps one of 12 pressure-curve graphics, and open Windows Pen settings through `ms-settings:pen`. Do not write HID/NCP pressure to the pen in this step. Recreate the curve images; do not copy Surface Hub assets or the 12×256 lookup tables.

Facts come from `Microsoft.SurfaceHub_76.9122.158.0`:

- GATT DIS strings on `0x180A`: serial `0x2A25`, firmware `0x2A26`, software `0x2A28`
- Pressure curve range 1–12, default 6, digitizer HID, not GATT
- Settings cap card URI `ms-settings:pen`

Wizard skip on reconnect is current policy: `device_oobe` already stores `F5:11:82:D1:F4:A7 = 1`.

The Windows Ink session on the device page is already implemented. Remaining work is serial/software GATT reads and the local pressure slider.

## Affected Files

| File | Action | Description |
| ---- | ------ | ----------- |
| `src/NokiaGadgets.Domain/NokiaUuids.cs` | modify | Add Serial Number, Firmware Revision, Software Revision UUIDs |
| `src/NokiaGadgets.Core/NokiaAccessoryCatalog.cs` | modify | Map those DIS characteristics on the Slim Pen profile |
| `src/NokiaGadgets.Core/IGattAccessoryClient.cs` | modify | Add UTF-8 string read |
| `src/NokiaGadgets.Uwp.Runtime/Services/WinRtGattAccessoryClient.cs` | modify | Implement uncached string reads with existing retry |
| `src/NokiaGadgets.Core/DevicePageFactory.cs` | modify | Keep NFC serial path; pen serial/software filled later from GATT |
| `src/NokiaGadgets.Core/DevicePageModel.cs` | modify | Add optional firmware and software versions |
| `src/NokiaGadgets.Uwp/ViewModels/DeviceDetailViewModel.cs` | modify | Read DIS strings when the pen page loads |
| `src/NokiaGadgets.Uwp/ViewModels/DevicePageViewModel.cs` | modify | Bind serial and software visibility |
| `src/NokiaGadgets.Uwp/Views/DeviceDetailPage.xaml` | modify | Show firmware/software next to serial |
| `src/NokiaGadgets.Core/AccessoryPivotCatalog.cs` | modify | Pen-specific Customize options including local pressure slider |
| `src/NokiaGadgets.Core/SurfacePenPressureCurve.cs` | create | Map slider 1-12, default 6, to curve asset URI |
| `src/NokiaGadgets.Uwp/Views/DeviceDetailPage.Customize.cs` | modify | Render live curve image under the pen slider |
| `src/NokiaGadgets.Uwp/Assets/Devices/PenPressure/` | create | Recreated PressureCurve1-12 graphics |
| `src/NokiaGadgets.Core/DeviceExtraSectionCatalog.cs` | done | Windows Ink settings section for Slim Pen 2 |
| `tests/NokiaGadgets.Core.Tests/NokiaAccessoryCatalogTests.cs` | modify | Assert DIS characteristic mapping |
| `tests/NokiaGadgets.Core.Tests/SurfacePenPressureCurveTests.cs` | create | Curve index and URI mapping |
| `tests/NokiaGadgets.Core.Tests/DeviceExtraSectionCatalogTests.cs` | done | Windows Ink section, URI, and overview order |

## Step-by-Step

### Step 1: Map Device Information characteristics

**Files:** `NokiaUuids.cs`, `NokiaAccessoryCatalog.cs`, `NokiaAccessoryCatalogTests.cs`

**Changes:**
- Add standard DIS UUIDs:
  - Serial Number String `00002A25-0000-1000-8000-00805F9B34FB`
  - Firmware Revision String `00002A26-0000-1000-8000-00805F9B34FB`
  - Software Revision String `00002A28-0000-1000-8000-00805F9B34FB`
- Include them on `SlimPen()` GATT characteristics.
- Battery Level stays mapped.

**Tests:**
- Slim Pen profile contains `0x2A25`, `0x2A26`, `0x2A28`.

### Step 2: Read GATT strings

**Files:** `IGattAccessoryClient.cs`, `WinRtGattAccessoryClient.cs`

**Changes:**
- Add `Task<string?> ReadStringAsync(address, serviceUuid, characteristicUuid)`.
- Decode the full buffer as UTF-8, trim NULs/whitespace.
- Reuse `WithCharacteristicAsync` retry/session behavior.
- Mock devices return deterministic serial/software strings.
- Parse versions with `Version.TryParse`, matching Surface `QueryFirmwareVersionAsync` / `QuerySoftwareVersionAsync`.

**Tests:**
- Empty/missing characteristic returns null.
- UTF-8 payload is trimmed.

### Step 3: Show serial and software on the pen page

**Files:** `DevicePageModel.cs`, `DeviceDetailViewModel.cs`, `DevicePageViewModel.cs`, `DeviceDetailPage.xaml`, `UiStringKeys.cs`

**Changes:**
- After page load, if kind is `SurfaceSlimPen2` and connected, read serial, firmware, and software.
- Bind `HeroSerial` for GATT serial, not only NFC.
- Show firmware and software as separate lines when present, matching Surface device details.
- Do not block listing refresh on these reads.

**Tests:**
- Serial/software present => visible.
- Missing values => collapsed.

### Step 4: Local pressure slider and curve graphics

**Files:** `AccessoryPivotCatalog.cs`, `SurfacePenPressureCurve.cs`, customize UI, assets

**Changes:**
- Give `SurfaceSlimPen2` its own experience: accessory name + local slider `pen-pressure` min 1 max 12, default 6, no GATT UUIDs.
- Map level N to `ms-appx:///Assets/Devices/PenPressure/PressureCurveN.png`.
- Recreate 12 blue response curves: low sensitivity rises late; high sensitivity rises early.
- On slider change, update the image immediately and persist with existing local slider save.
- Copy for low/high sensitivity matches Surface meaning.
- Do not call digitizer HID set/reset in this step.

**Tests:**
- Level 1, 6, 12 resolve to the matching asset.
- Out-of-range values clamp to 1-12.
- Default is 6.
- Pen customize options include `pen-pressure` and exclude GATT writes.

### Step 5: Windows Ink settings session

**Status:** implemented.

**Behavior:**
- Slim Pen 2 overview inserts `configuracoes-windows-ink` after Personalizar.
- Tap launches `ms-settings:pen`.
- Other accessories do not get this section.

## Test Strategy

- Unit tests: catalog mapping, curve resolver, serial/software visibility, Windows Ink section.
- Integration tests: GATT string reader with mock payloads.
- Manual testing: open the connected pen, confirm serial `0F3DG3B261300D` and firmware/software if the device exposes DIS strings; move the slider and confirm the curve changes and survives navigation; tap Configurações and confirm Windows Pen settings open.

## Risks & Considerations

- The physical pen may expose serial/software only while connected; disconnected page should hide the fields.
- Surface shows Firmware and Software as separate details; keep both reads.
- Pressure write remains out of scope; the slider is local preview only. Surface itself writes through `IPenDigitizerService`, which is HID and not available to this UWP GATT path.
- Do not vendor Surface Hub PNGs or the 12×256 curve tables.
- Wizard will not relaunch until OOBE is reset for that address.
- Later Surface BLE candidates: Slim Pen 1, Arc Mouse. Type Cover, docks, and classic Surface Pen stay out of this Bluetooth catalog for now.
