# Guide for AI coding agents

Nokia Gadgets is a shared UWP app for Windows PC and Windows 10 Mobile. Read the relevant document before changing code.

## Where to start

| Task | Read |
| --- | --- |
| Understand mobile behavior, Device Hub, Hands-Free, notifications, or deletion | [docs/MOBILE-ARCHITECTURE.md](docs/MOBILE-ARCHITECTURE.md) |
| Add or change support for an accessory | [docs/ADDING-DEVICES.md](docs/ADDING-DEVICES.md) |
| Build, test, version, or deploy | [docs/BUILD-AND-DEPLOY.md](docs/BUILD-AND-DEPLOY.md) |
| Change JBL or third-party headset behavior | [docs/JBL-PORTABLE.md](docs/JBL-PORTABLE.md), [docs/JBL-PARTYBOX.md](docs/JBL-PARTYBOX.md), [docs/PAIRFREE.md](docs/PAIRFREE.md) |

## Core rules

1. **Use one specification for a device on both platforms.** Define identity, matching, protocols, capabilities, battery semantics, artwork, and UI once in shared code. Platform adapters may differ only in how they transport data. Document any unavoidable platform limitation.
2. Put shared logic in `src/NokiaGadgets.Domain` or `src/NokiaGadgets.Core` (.NET Standard 2.0). Select platform implementations in the composition roots.
3. Keep the desktop `NokiaGadgets.Monitor` as a full-trust process. On PC, it owns Treasure Tag GATT access while its heartbeat is alive.
4. Keep the Device Hub and Hands-Free patches independent, with verified hashes, backups, and uninstall support. Do not write to a phone automatically; the phone owner runs the Mass Storage installers. Never format phone disks.
5. Prefer battery data from existing connections. Use generic battery handling for all devices except mapped Nokia accessories. Treat `0` as a valid level and missing data as unavailable.
6. Load the device listing from SQLite first. Route connection changes through `AccessoryChangeCoordinator`. When adding per-device data, include it in device deletion cleanup.
7. Register new files in the old-style UWP `.csproj` projects.
8. Use TDD: write a failing test, make it pass, then refactor.
9. Update the documentation when changing architecture, file contracts, or device-extension steps.

## UI conventions

- Use the responsive navigation breakpoints in `src/NokiaGadgets.Core/ShellLayout.cs`.
- Search box opacity is 0.9. Disconnected tile opacity is 0.4.
- Keep original PlayUp and PowerUp artwork. Use the JBL wordmark for unmapped JBL devices.
- Generic audio is a listing category. Docks and Type Cover are out of scope.
- Do not rerun `tools/generate_ui_strings.py` without reviewing the resulting changes.

## Safety and publishing

- Do not toggle Bluetooth or Focus/Do Not Disturb without asking.
- Preserve application data when updating the app. Follow the desktop deployment steps in the build guide.
- Never commit `*.pfx` certificates, system DLLs, backups, or exported device logs.
- Write project documentation in English.
