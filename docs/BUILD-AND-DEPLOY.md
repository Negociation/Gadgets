# Build, test, and deploy

## Requirements

- Windows with Visual Studio 2022, the Universal Windows Platform development workload, and Windows SDK 10.0.22621.
- .NET SDK capable of building the .NET 8 desktop Monitor and the .NET 9 tests.
- MSVC ARM32 compiler to rebuild native patches.
- Python 3 with `pefile`; Device Hub patching also uses `keystone-engine`, and its tests use `capstone`.

The signing certificate (`*.pfx`) is local and must never be committed.

## Tests

Follow test-driven development: write a failing test for the expected behavior, implement the change, then refactor.

```powershell
dotnet test tests\NokiaGadgets.Core.Tests\NokiaGadgets.Core.Tests.csproj
dotnet test tests\NokiaGadgets.Core.Tests\NokiaGadgets.Core.Tests.csproj --filter FullyQualifiedName~NokiaAccessoryCatalogTests
python -m unittest discover -s tests\devicehub_service -p "test_*.py"
```

Some Device Hub tests require a local copy of the original service at `C:\oemsvc\Service\Update2\NokCgSvc.dll`.

`tools\btag-service\test_btag_battery.c` is a host test with an in-memory file system. Compile and run it from a Visual Studio developer command prompt:

```powershell
Push-Location $env:TEMP
cl /nologo "<repository>\tools\btag-service\test_btag_battery.c" /Fe:test_btag_battery.exe
.\test_btag_battery.exe
Pop-Location
```

At version 1.0.18, eight existing Core tests failed: compact overlay, closed minimal pane at widths 320, 499, and 500, and Myrsky brightness labels in pt-BR.

## Build

```powershell
$msbuild = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'

# Desktop UWP app
& $msbuild src\NokiaGadgets.Uwp\NokiaGadgets.Uwp.csproj /p:Configuration=Debug /p:Platform=x64 /v:q /nologo

# Desktop full-trust Monitor
dotnet build src\NokiaGadgets.Monitor\NokiaGadgets.Monitor.csproj -c Debug -p:Platform=x64

# Windows 10 Mobile ARM32 sideload package
& $msbuild src\NokiaGadgets.Uwp\NokiaGadgets.Uwp.csproj /p:Configuration=Release /p:Platform=ARM /p:AppxBundle=Always /p:AppxBundlePlatforms=ARM /p:GenerateAppxPackageOnBuild=true /p:UapAppxPackageBuildMode=SideloadOnly /v:q /nologo
```

The mobile package is written to `src\NokiaGadgets.Uwp\AppPackages\NokiaGadgets.Uwp_<version>_Test\`. Install ARM packages only on the phone.

## Versioning

Update all of the following together:

- `src/NokiaGadgets.Uwp/Package.appxmanifest`
- `Properties/AssemblyInfo.cs` in `NokiaGadgets.Uwp`, `NokiaGadgets.Uwp.Runtime`, and `NokiaGadgets.Background`
- `src/NokiaGadgets.Core/AppPackageVersion.cs`
- `tests/NokiaGadgets.Core.Tests/PackageVersionTests.cs`
- `tests/NokiaGadgets.Core.Tests/DeviceHubRadioProxyTests.cs`

## Desktop deployment

The deployed desktop layout is `src\NokiaGadgets.Uwp\bin\x64\Debug\AppX\`.

1. Close the app and the Monitor.
2. Preserve `AppX\NokiaGadgets.Uwp.exe`, the 8704-byte launcher stub.
3. Copy the managed `NokiaGadgets.Uwp.exe` to `AppX\entrypoint\NokiaGadgets.Uwp.exe`.
4. Copy the updated libraries and resources into `AppX`, and copy the Monitor build into `AppX\Monitor`.
5. Copy the generated `bin\x64\Debug\AppxManifest.xml` to `AppX\AppxManifest.xml` when the manifest changes. Confirm that the desktop manifest declares `windows.fullTrustProcess` and `runFullTrust`.
6. Register the existing layout: `Add-AppxPackage -Register <path>\AppX\AppxManifest.xml`.

If removing the package is unavoidable, use `Remove-AppxPackage -PreserveApplicationData` to keep user data. Prefer updating in place.

Verify UWP UI changes using UI Automation and window captures (`PrintWindow`), on both wide and narrow layouts.

## Native patches

Both patch generators write local files only. The phone owner installs them in Mass Storage Mode.

```powershell
# Device Hub
python tools\devicehub-service\build_devicehub_events.py
python tools\devicehub-service\patch_nokcgsvc.py --source <original NokCgSvc.dll> --out artifacts\NokCgSvc.patched.dll

# Hands-Free
python tools\btag-service\build_btag_battery.py
python tools\btag-service\patch_btagservice.py --source <original BTAGService.dll> --out artifacts\BTAGService.patched.dll
```

Commit the regenerated JSON blob together with its C source. The Hands-Free patcher rejects a blob whose source hash differs from the C source.

When releasing an updated patch:

- **Device Hub:** add the previously released patched SHA-256 to `$PreviousPatchedSha256` in `tools/devicehub-service/setup.ps1`.
- **Hands-Free:** update `$PatchedSha256` in `tools/btag-service/setup.ps1`. The current installer recognizes only the original file and the one patched hash it contains. Before installing a different Hands-Free patch, uninstall the existing one with the installer that installed it, or extend the new installer to recognize the previous patched hash.

Both installers support `-TestRoot`, `-TestData`, `-OutDir`, and `-Yes` for testing against simulated folders. Use those parameters to verify installer changes before running them on a phone.

Native code is freestanding and has no C runtime. Avoid constructs that require runtime helpers such as `memcpy`. Verify generated ARM branches by disassembly.

## Repository hygiene

Do not commit certificates, original or patched system DLLs, backups, installer logs, or diagnostic logs exported from a device. Diagnostic logs can contain Bluetooth addresses and device names.
