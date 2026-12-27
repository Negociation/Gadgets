using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtBluetoothScanner : IProgressiveBluetoothScanner
    {
        private const string BatteryLifeProperty = "System.Devices.BatteryLife";
        private static readonly SharedScanCoordinator Scans = new SharedScanCoordinator();

        private static readonly string[] RequestedProperties = { BatteryLifeProperty };

        private readonly IGattAccessoryClient _gatt;
        private readonly WinRtClassicBatteryReader _classicBattery;
        private readonly WinRtHandsFreeBatteryReader _handsFreeBattery;
        private readonly WinRtSharedGattBatteryReader _sharedGattBattery;
        private readonly IBluetoothScanSource _source;
        private readonly IAccessoryDeviceBatteryReader _battery;
        private NokiaGadgets.Persistence.SqliteDeviceStore _deletionStore;
        private HashSet<string> _deletedAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public WinRtBluetoothScanner(
            IGattAccessoryClient gatt,
            IBluetoothScanSource source,
            IAccessoryDeviceBatteryReader battery = null)
        {
            _gatt = gatt;
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _battery = battery;
            _classicBattery = new WinRtClassicBatteryReader();
            _handsFreeBattery = new WinRtHandsFreeBatteryReader();
            _sharedGattBattery = new WinRtSharedGattBatteryReader();
        }

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            return ScanAsync(null);
        }

        public Task<IReadOnlyList<ConnectedDevice>> ScanAsync(
            Func<IReadOnlyList<ConnectedDevice>, Task> discovered)
        {
            var key = _source.Name + "|" + _source.UsesDeviceHub + "|" + (_battery != null);
            return Scans.RunAsync(key, ScanCoreAsync, discovered);
        }

        private async Task<IReadOnlyList<ConnectedDevice>> ScanCoreAsync(
            Func<IReadOnlyList<ConnectedDevice>, Task> discovered)
        {
            var devices = new Dictionary<string, ConnectedDevice>(StringComparer.OrdinalIgnoreCase);
            await LoadDeletedAddressesAsync().ConfigureAwait(false);
            var dropFiles = await _source.ReadDeviceHubAsync().ConfigureAwait(false);
            var useModernClient = _source.UsesDeviceHub;
            RuntimeDiagnosticLog.Write(
                "scan",
                "start platform=" + _source.Name
                + " useModern=" + useModernClient
                + " dropFiles=" + dropFiles.Count);

            var classOfDeviceByAddress = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            await CollectClassicAsync(devices, classOfDeviceByAddress, dropFiles, useModernClient).ConfigureAwait(false);
            await CollectLowEnergyAsync(devices, dropFiles, useModernClient).ConfigureAwait(false);

            var handsFree = await _handsFreeBattery.ListAddressesAsync().ConfigureAwait(false);
            IReadOnlyList<AudioEndpointSnapshot> endpoints;
            try
            {
                endpoints = await WinRtAudioEndpointReader.ListAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("scan", exception);
                endpoints = Array.Empty<AudioEndpointSnapshot>();
            }

            var scanned = GenericAudioDiscovery.Merge(
                    devices.Values,
                    endpoints,
                    handsFree,
                    classOfDeviceByAddress);
            var mocks = await ReadMockDevicesAsync().ConfigureAwait(false);
            var merged = BluetoothMockDeviceCatalog.Merge(scanned, mocks);
            var withOemBattery = _source.Apply(merged.ToList(), dropFiles);
            LogDevices("scan-merged", withOemBattery);
            if (discovered != null)
            {
                await discovered(withOemBattery
                    .OrderBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(device => device.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
                    .ToList()).ConfigureAwait(false);
            }

            var withClassicFallback = _battery != null
                ? await FillMissingBatteryAsync(withOemBattery, mocks).ConfigureAwait(false)
                : await FillMissingClassicBatteryAsync(withOemBattery).ConfigureAwait(false);
            LogDevices("scan-done", withClassicFallback);
            return withClassicFallback
                .OrderBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(device => device.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private async Task LoadDeletedAddressesAsync()
        {
            try
            {
                if (_deletionStore == null)
                {
                    _deletionStore = WinRtDeviceStoreFactory.Create();
                    await _deletionStore.InitializeAsync().ConfigureAwait(false);
                }

                var hidden = await _deletionStore.LoadHiddenAddressesAsync().ConfigureAwait(false);
                _deletedAddresses = new HashSet<string>(hidden, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception exception)
            {
                _deletionStore = null;
                RuntimeExceptionLog.Write("WinRtBluetoothScanner.LoadDeletedAddresses", exception);
            }
        }

        private bool ShouldSkipBatteryRead(string address)
        {
            return _deletedAddresses.Contains(address)
                || BluetoothDisconnectHoldStore.Contains(ApplicationData.Current.LocalFolder.Path, address);
        }

        private async Task<IReadOnlyList<ConnectedDevice>> FillMissingBatteryAsync(
            IReadOnlyList<ConnectedDevice> devices,
            IReadOnlyList<ConnectedDevice> mocks)
        {
            _battery.ObserveConnections(devices);
            var filled = new List<ConnectedDevice>(devices.Count);
            foreach (var device in devices)
            {
                if (!AccessoryBatteryRefreshService.NeedsBattery(device)
                    || ShouldSkipBatteryRead(device.BluetoothAddress)
                    || BluetoothMockDeviceCatalog.Contains(mocks, device.BluetoothAddress))
                {
                    filled.Add(device);
                    continue;
                }

                try
                {
                    var battery = await _battery.ReadDeviceBatteryAsync(device).ConfigureAwait(false);
                    filled.Add(battery.Percent.HasValue
                        ? device.WithConnection(device.IsConnected, battery.Percent, device.IsCharging || battery.IsCharging)
                        : device);
                }
                catch (Exception exception)
                {
                    RuntimeDiagnosticLog.Write("battery", exception);
                    filled.Add(device);
                }
            }

            return filled;
        }

        private async Task<IReadOnlyList<ConnectedDevice>> FillMissingClassicBatteryAsync(
            IReadOnlyList<ConnectedDevice> devices)
        {
            var filled = new List<ConnectedDevice>(devices.Count);
            foreach (var device in devices)
            {
                if (ShouldSkipBatteryRead(device.BluetoothAddress)
                    || !DeviceHubProxyPolicy.ShouldFallbackClassicRfcomm(device.IsConnected, device.BatteryPercent)
                    || !ClassicBatteryRfcomm.ShouldQuery(device))
                {
                    RuntimeDiagnosticLog.Write(
                        "scan",
                        "classic skip addr=" + device.BluetoothAddress
                        + " connected=" + device.IsConnected
                        + " battery=" + BatteryText(device.BatteryPercent)
                        + " query=" + ClassicBatteryRfcomm.ShouldQuery(device));
                    filled.Add(device);
                    continue;
                }

                RuntimeDiagnosticLog.Write("scan", "classic fallback addr=" + device.BluetoothAddress + " name=" + device.Name);
                var battery = await _classicBattery.ReadPercentAsync(device.BluetoothAddress, device.Name)
                    .ConfigureAwait(false);
                RuntimeDiagnosticLog.Write(
                    "scan",
                    "classic fallback addr=" + device.BluetoothAddress + " battery=" + BatteryText(battery));
                filled.Add(battery is null
                    ? device
                    : device.WithConnection(device.IsConnected, battery, device.IsCharging));
            }

            return filled;
        }

        private async Task CollectClassicAsync(
            IDictionary<string, ConnectedDevice> devices,
            IDictionary<string, uint> classOfDeviceByAddress,
            IReadOnlyList<DeviceHubDeviceFile> dropFiles,
            bool useModernClient)
        {
            await CollectPairedClassicAsync(devices, classOfDeviceByAddress, dropFiles, useModernClient).ConfigureAwait(false);
        }

        private async Task CollectLowEnergyAsync(
            IDictionary<string, ConnectedDevice> devices,
            IReadOnlyList<DeviceHubDeviceFile> dropFiles,
            bool useModernClient)
        {
            await CollectPairedLowEnergyAsync(devices, dropFiles, useModernClient).ConfigureAwait(false);
        }

        private async Task CollectPairedClassicAsync(
            IDictionary<string, ConnectedDevice> devices,
            IDictionary<string, uint> classOfDeviceByAddress,
            IReadOnlyList<DeviceHubDeviceFile> dropFiles,
            bool useModernClient)
        {
            var handsFreeBatteries = await _handsFreeBattery.ReadByAddressAsync().ConfigureAwait(false);
            RuntimeDiagnosticLog.Write("hands-free", "batteries=" + handsFreeBatteries.Count);
            var found = await DeviceInformation.FindAllAsync(
                BluetoothDevice.GetDeviceSelectorFromPairingState(true),
                RequestedProperties);
            foreach (var info in found)
            {
                var device = await BluetoothDevice.FromIdAsync(info.Id);
                if (device == null)
                {
                    continue;
                }

                var connected = device.ConnectionStatus == BluetoothConnectionStatus.Connected;
                var address = FormatAddress(device.BluetoothAddress);
                var skipLocalRadio = DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient);
                int? battery = connected ? ReadBatteryProperty(info) : null;
                if (connected && battery == null && handsFreeBatteries.TryGetValue(address, out var handsFreePercent))
                {
                    battery = handsFreePercent;
                }

                if (device.ClassOfDevice != null)
                {
                    classOfDeviceByAddress[address] = device.ClassOfDevice.RawValue;
                }

                RuntimeDiagnosticLog.Write(
                    "scan",
                    "classic addr=" + address
                    + " name=" + (device.Name ?? info.Name)
                    + " connected=" + connected
                    + " battery=" + BatteryText(battery)
                    + " skipLocal=" + skipLocalRadio);
                Add(devices, ConnectedDevice.Create(
                    address,
                    device.Name ?? info.Name,
                    connected,
                    battery,
                    false));
                device.Dispose();
            }
        }

        private async Task CollectPairedLowEnergyAsync(
            IDictionary<string, ConnectedDevice> devices,
            IReadOnlyList<DeviceHubDeviceFile> dropFiles,
            bool useModernClient)
        {
            var found = await DeviceInformation.FindAllAsync(
                BluetoothLEDevice.GetDeviceSelectorFromPairingState(true),
                RequestedProperties);
            foreach (var info in found)
            {
                var device = await BluetoothLEDevice.FromIdAsync(info.Id);
                if (device == null)
                {
                    continue;
                }

                var connected = device.ConnectionStatus == BluetoothConnectionStatus.Connected;
                var address = FormatAddress(device.BluetoothAddress);
                var skipLocalRadio = DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient);
                int? battery = connected ? ReadBatteryProperty(info) : null;
                var charging = false;
                var deviceHubHasBattery = useModernClient && dropFiles.Any(file =>
                    string.Equals(file.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase)
                    && file.BatteryPercent.HasValue);
                // Do not open a battery channel to a removed or disconnecting device.
                if (!ShouldSkipBatteryRead(address))
                {
                    if (deviceHubHasBattery)
                    {
                        battery = dropFiles.First(file =>
                            string.Equals(file.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase)
                            && file.BatteryPercent.HasValue).BatteryPercent;
                    }
                    else if (DeviceHubProxyPolicy.ShouldAttachOpenGatt(useModernClient, connected, battery))
                    {
                        var shared = AccessoryGattBatteryPolicy.UsesGenericBattery(
                                ConnectedDevice.Create(address, device.Name ?? info.Name, connected))
                            ? await ReadSharedGattBatteryAsync(address, true).ConfigureAwait(false)
                            : await ReadSharedGattBatteryAsync(address).ConfigureAwait(false);
                        battery = shared.Percent;
                        charging = shared.IsCharging;
                    }
                    else if (connected && battery == null && !skipLocalRadio)
                    {
                        battery = await ReadGattBatteryAsync(
                            address,
                            AccessoryGattBatteryPolicy.UsesGenericBattery(
                                ConnectedDevice.Create(address, device.Name ?? info.Name, connected))).ConfigureAwait(false);
                    }

                    if (connected && !skipLocalRadio)
                    {
                        charging = await ReadGattChargingAsync(address).ConfigureAwait(false);
                    }

                }

                RuntimeDiagnosticLog.Write(
                    "scan",
                    "le addr=" + address
                    + " name=" + (device.Name ?? info.Name)
                    + " connected=" + connected
                    + " battery=" + BatteryText(battery)
                    + " skipLocal=" + skipLocalRadio
                    + " attachGatt=" + DeviceHubProxyPolicy.ShouldAttachOpenGatt(useModernClient, connected, ReadBatteryProperty(info)));
                Add(devices, ConnectedDevice.Create(
                    address,
                    device.Name ?? info.Name,
                    connected,
                    battery,
                    charging));
                device.Dispose();
            }
        }

        private async Task<SharedGattBatterySnapshot> ReadSharedGattBatteryAsync(
            string address, bool usesGenericBattery = false)
        {
            try
            {
                return await _sharedGattBattery.ReadAsync(address, usesGenericBattery).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("gatt", exception);
                return SharedGattBatterySnapshot.Empty;
            }
        }

        private async Task<int?> ReadGattBatteryAsync(string address, bool usesGenericBattery)
        {
            try
            {
                if (usesGenericBattery)
                {
                    var bytes = await _gatt.ReadBytesAsync(address, NokiaUuids.Battery, NokiaUuids.BatteryLevel)
                        .ConfigureAwait(false);
                    return GenericGattBattery.Parse(bytes);
                }

                var value = await _gatt.ReadByteAsync(address, NokiaUuids.Battery, NokiaUuids.BatteryLevel).ConfigureAwait(false);
                return value;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("gatt", exception);
                return null;
            }
        }

        private async Task<bool> ReadGattChargingAsync(string address)
        {
            try
            {
                var value = await _gatt.ReadByteAsync(address, NokiaUuids.Battery, NokiaUuids.BatteryPowerState).ConfigureAwait(false);
                return value.HasValue && BatteryPowerState.IsCharging(value.Value);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("gatt", exception);
                return false;
            }
        }

        private static int? ReadBatteryProperty(DeviceInformation info)
        {
            if (info.Properties == null)
            {
                return null;
            }

            object life = info.Properties.ContainsKey(BatteryLifeProperty) ? info.Properties[BatteryLifeProperty] : null;
            object handsFree = info.Properties.ContainsKey(HandsFreeBattery.PropertyKey)
                ? info.Properties[HandsFreeBattery.PropertyKey]
                : null;
            return HandsFreeBattery.TryReadPercent(life) ?? HandsFreeBattery.TryReadPercent(handsFree);
        }

        internal static async Task<IReadOnlyList<ConnectedDevice>> ReadMockDevicesAsync()
        {
            try
            {
                var item = await ApplicationData.Current.LocalFolder
                    .TryGetItemAsync(BluetoothMockDeviceCatalog.FileName);
                var file = item as StorageFile;
                if (file == null)
                {
                    return Array.Empty<ConnectedDevice>();
                }

                var text = await FileIO.ReadTextAsync(file);
                return BluetoothMockDeviceCatalog.Parse(text);
            }
            catch (Exception)
            {
                return Array.Empty<ConnectedDevice>();
            }
        }

        private static void Add(IDictionary<string, ConnectedDevice> devices, ConnectedDevice device)
        {
            ConnectedDevice existing;
            if (!devices.TryGetValue(device.BluetoothAddress, out existing))
            {
                devices[device.BluetoothAddress] = device;
                return;
            }

            if (!existing.IsConnected && device.IsConnected)
            {
                devices[device.BluetoothAddress] = device;
            }
        }

        private static string FormatAddress(ulong bluetoothAddress)
        {
            return ConnectedDevice.NormalizeAddress(bluetoothAddress.ToString("X12"));
        }

        private static void LogDevices(string stage, IReadOnlyList<ConnectedDevice> devices)
        {
            RuntimeDiagnosticLog.Write(stage, "count=" + devices.Count);
            foreach (var device in devices)
            {
                RuntimeDiagnosticLog.Write(
                    stage,
                    "addr=" + device.BluetoothAddress
                    + " name=" + device.Name
                    + " connected=" + device.IsConnected
                    + " battery=" + BatteryText(device.BatteryPercent)
                    + " charging=" + device.IsCharging);
            }
        }

        private static string BatteryText(int? battery)
        {
            return battery.HasValue ? battery.Value.ToString() : "null";
        }
    }
}
