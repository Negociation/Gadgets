using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtBluetoothScanner : IBluetoothScanner
    {
        private const string BatteryLifeProperty = "System.Devices.BatteryLife";

        private static readonly string[] RequestedProperties = { BatteryLifeProperty };

        private readonly IGattAccessoryClient _gatt;
        private readonly WinRtClassicBatteryReader _classicBattery;
        private readonly WinRtHandsFreeBatteryReader _handsFreeBattery;

        public WinRtBluetoothScanner(IGattAccessoryClient gatt)
        {
            _gatt = gatt;
            _classicBattery = new WinRtClassicBatteryReader();
            _handsFreeBattery = new WinRtHandsFreeBatteryReader();
        }

        public async Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            var devices = new Dictionary<string, ConnectedDevice>(StringComparer.OrdinalIgnoreCase);

            var classOfDeviceByAddress = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            await CollectClassicAsync(devices, classOfDeviceByAddress).ConfigureAwait(true);
            await CollectLowEnergyAsync(devices).ConfigureAwait(true);

            var handsFree = await _handsFreeBattery.ListAddressesAsync().ConfigureAwait(true);
            IReadOnlyList<AudioEndpointSnapshot> endpoints;
            try
            {
                endpoints = await WinRtAudioEndpointReader.ListAsync().ConfigureAwait(true);
            }
            catch (Exception)
            {
                endpoints = Array.Empty<AudioEndpointSnapshot>();
            }

            var scanned = GenericAudioDiscovery.Merge(
                    devices.Values,
                    endpoints,
                    handsFree,
                    classOfDeviceByAddress);
            var mocks = await ReadMockDevicesAsync().ConfigureAwait(true);
            return BluetoothMockDeviceCatalog.Merge(scanned, mocks)
                .OrderBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(device => device.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private async Task CollectClassicAsync(
            IDictionary<string, ConnectedDevice> devices,
            IDictionary<string, uint> classOfDeviceByAddress)
        {
            await CollectPairedClassicAsync(devices, classOfDeviceByAddress).ConfigureAwait(true);
        }

        private async Task CollectLowEnergyAsync(IDictionary<string, ConnectedDevice> devices)
        {
            await CollectPairedLowEnergyAsync(devices).ConfigureAwait(true);
        }

        private async Task CollectPairedClassicAsync(
            IDictionary<string, ConnectedDevice> devices,
            IDictionary<string, uint> classOfDeviceByAddress)
        {
            var handsFreeBatteries = await _handsFreeBattery.ReadByAddressAsync().ConfigureAwait(true);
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
                int? battery = connected ? ReadBatteryProperty(info) : null;
                if (connected && battery == null && handsFreeBatteries.TryGetValue(address, out var handsFreePercent))
                {
                    battery = handsFreePercent;
                }

                if (connected && battery == null)
                {
                    battery = await _classicBattery.ReadPercentAsync(address).ConfigureAwait(true);
                }

                if (device.ClassOfDevice != null)
                {
                    classOfDeviceByAddress[address] = device.ClassOfDevice.RawValue;
                }

                Add(devices, ConnectedDevice.Create(
                    address,
                    device.Name ?? info.Name,
                    connected,
                    battery,
                    false));
                device.Dispose();
            }
        }

        private async Task CollectPairedLowEnergyAsync(IDictionary<string, ConnectedDevice> devices)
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
                int? battery = connected ? ReadBatteryProperty(info) : null;
                var charging = false;
                if (connected && battery == null)
                {
                    battery = await ReadGattBatteryAsync(address).ConfigureAwait(true);
                }

                if (connected)
                {
                    charging = await ReadGattChargingAsync(address).ConfigureAwait(true);
                }

                Add(devices, ConnectedDevice.Create(
                    address,
                    device.Name ?? info.Name,
                    connected,
                    battery,
                    charging));
                device.Dispose();
            }
        }

        private async Task<int?> ReadGattBatteryAsync(string address)
        {
            try
            {
                var value = await _gatt.ReadByteAsync(address, NokiaUuids.Battery, NokiaUuids.BatteryLevel).ConfigureAwait(true);
                return value;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private async Task<bool> ReadGattChargingAsync(string address)
        {
            try
            {
                var value = await _gatt.ReadByteAsync(address, NokiaUuids.Battery, NokiaUuids.BatteryPowerState).ConfigureAwait(true);
                return value.HasValue && BatteryPowerState.IsCharging(value.Value);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static int? ReadBatteryProperty(DeviceInformation info)
        {
            if (info.Properties == null || !info.Properties.ContainsKey(BatteryLifeProperty) || info.Properties[BatteryLifeProperty] == null)
            {
                return null;
            }

            try
            {
                return Convert.ToInt32(info.Properties[BatteryLifeProperty]);
            }
            catch (Exception)
            {
                return null;
            }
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
    }
}
