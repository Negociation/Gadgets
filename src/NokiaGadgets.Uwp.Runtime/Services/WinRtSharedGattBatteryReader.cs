using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Foundation.Metadata;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtSharedGattBatteryReader
    {
        private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);

        public async Task<SharedGattBatterySnapshot> ReadAsync(string bluetoothAddress, bool usesGenericBattery = false)
        {
            RuntimeDiagnosticLog.Write("gatt", "shared attach start addr=" + bluetoothAddress);
            var read = ReadCoreAsync(bluetoothAddress, usesGenericBattery);
            var finished = await Task.WhenAny(read, Task.Delay(ReadTimeout)).ConfigureAwait(true);
            if (finished != read)
            {
                RuntimeDiagnosticLog.Write("gatt", "shared attach timeout addr=" + bluetoothAddress);
                return SharedGattBatterySnapshot.Empty;
            }

            try
            {
                var snapshot = await read.ConfigureAwait(true);
                RuntimeDiagnosticLog.Write(
                    "gatt",
                    "shared attach done addr=" + bluetoothAddress
                    + " battery=" + (snapshot.Percent.HasValue ? snapshot.Percent.Value.ToString() : "null")
                    + " charging=" + snapshot.IsCharging);
                return snapshot;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("gatt", exception);
                return SharedGattBatterySnapshot.Empty;
            }
        }

        private static async Task<SharedGattBatterySnapshot> ReadCoreAsync(
            string bluetoothAddress, bool usesGenericBattery)
        {
            BluetoothLEDevice device = null;
            GattDeviceService service = null;
            try
            {
                var address = ParseAddress(bluetoothAddress);
                device = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                if (device == null || device.ConnectionStatus != BluetoothConnectionStatus.Connected)
                {
                    RuntimeDiagnosticLog.Write(
                        "gatt",
                        "shared skip addr=" + bluetoothAddress
                        + " device=" + (device == null ? "null" : device.ConnectionStatus.ToString()));
                    return SharedGattBatterySnapshot.Empty;
                }

                service = await OpenBatteryServiceAsync(device).ConfigureAwait(true);
                if (service == null)
                {
                    RuntimeDiagnosticLog.Write("gatt", "battery service missing addr=" + bluetoothAddress);
                    return SharedGattBatterySnapshot.Empty;
                }

                var level = await ReadCharacteristicByteAsync(service, NokiaUuids.BatteryLevel, usesGenericBattery)
                    .ConfigureAwait(true);
                var power = await ReadCharacteristicByteAsync(service, NokiaUuids.BatteryPowerState).ConfigureAwait(true);
                RuntimeDiagnosticLog.Write(
                    "gatt",
                    "chars addr=" + bluetoothAddress
                    + " 2A19=" + (level.HasValue ? level.Value.ToString() : "null")
                    + " 2A1A=" + (power.HasValue ? power.Value.ToString() : "null"));
                var charging = power.HasValue && BatteryPowerState.IsCharging(power.Value);
                return new SharedGattBatterySnapshot(level, charging);
            }
            finally
            {
                service?.Dispose();
                device?.Dispose();
            }
        }

        private static async Task<GattDeviceService> OpenBatteryServiceAsync(BluetoothLEDevice device)
        {
            var cached = await FindCachedBatteryServiceAsync(device).ConfigureAwait(true);
            if (cached != null)
            {
                RuntimeDiagnosticLog.Write("gatt", "cached service id hit");
                return cached;
            }

            var result = await device.GetGattServicesForUuidAsync(NokiaUuids.Battery, BluetoothCacheMode.Cached);
            RuntimeDiagnosticLog.Write(
                "gatt",
                "GetGattServicesForUuid Cached status=" + result.Status + " count=" + result.Services.Count);
            if (result.Status != GattCommunicationStatus.Success || result.Services.Count == 0)
            {
                DisposeServices(result);
                return null;
            }

            for (var index = 1; index < result.Services.Count; index++)
            {
                result.Services[index].Dispose();
            }

            return result.Services[0];
        }

        private static async Task<GattDeviceService> FindCachedBatteryServiceAsync(BluetoothLEDevice device)
        {
            if (!ApiInformation.IsApiContractPresent(
                "Windows.Foundation.UniversalApiContract",
                BluetoothApiCompatibility.BluetoothDeviceIdContractVersion))
            {
                return null;
            }

            DeviceInformationCollection found;
            try
            {
                var selector = GattDeviceService.GetDeviceSelectorForBluetoothDeviceIdAndUuid(
                    device.BluetoothDeviceId,
                    NokiaUuids.Battery,
                    BluetoothCacheMode.Cached);
                found = await DeviceInformation.FindAllAsync(selector);
            }
            catch (Exception exception) when (BluetoothApiCompatibility.IsMissingInterface(exception))
            {
                RuntimeDiagnosticLog.Write("gatt", exception);
                return null;
            }

            RuntimeDiagnosticLog.Write("gatt", "cached selector count=" + found.Count);
            foreach (var info in found)
            {
                GattDeviceService service = null;
                try
                {
                    service = await GattDeviceService.FromIdAsync(info.Id);
                    if (service != null && service.Uuid == NokiaUuids.Battery)
                    {
                        return service;
                    }
                }
                catch (Exception exception)
                {
                    RuntimeDiagnosticLog.Write("gatt", exception);
                }

                service?.Dispose();
            }

            return null;
        }

        private static async Task<byte?> ReadCharacteristicByteAsync(
            GattDeviceService service,
            Guid characteristicUuid,
            bool usesGenericBattery = false)
        {
            var cached = await service.GetCharacteristicsForUuidAsync(characteristicUuid, BluetoothCacheMode.Cached);
            if (cached.Status != GattCommunicationStatus.Success || cached.Characteristics.Count == 0)
            {
                RuntimeDiagnosticLog.Write(
                    "gatt",
                    "char miss uuid=" + characteristicUuid + " status=" + cached.Status + " count=" + cached.Characteristics.Count);
                return null;
            }

            return await ReadCharacteristicByteAsync(cached.Characteristics[0], usesGenericBattery).ConfigureAwait(true);
        }

        private static async Task<byte?> ReadCharacteristicByteAsync(
            GattCharacteristic characteristic, bool usesGenericBattery)
        {
            var cached = await TryReadByteAsync(characteristic, BluetoothCacheMode.Cached, usesGenericBattery)
                .ConfigureAwait(true);
            if (cached != null)
            {
                return cached;
            }

            return await TryReadByteAsync(characteristic, BluetoothCacheMode.Uncached, usesGenericBattery)
                .ConfigureAwait(true);
        }

        private static async Task<byte?> TryReadByteAsync(
            GattCharacteristic characteristic, BluetoothCacheMode cacheMode, bool usesGenericBattery)
        {
            try
            {
                var result = await characteristic.ReadValueAsync(cacheMode);
                if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
                {
                    RuntimeDiagnosticLog.Write(
                        "gatt",
                        "read " + cacheMode + " uuid=" + characteristic.Uuid + " status=" + result.Status);
                    return null;
                }

                if (!usesGenericBattery)
                {
                    return DataReader.FromBuffer(result.Value).ReadByte();
                }

                var bytes = new byte[result.Value.Length];
                DataReader.FromBuffer(result.Value).ReadBytes(bytes);
                var percent = GenericGattBattery.Parse(bytes);
                return percent.HasValue ? (byte?)percent.Value : null;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("gatt", exception);
                return null;
            }
        }

        private static void DisposeServices(GattDeviceServicesResult services)
        {
            if (services == null)
            {
                return;
            }

            foreach (var item in services.Services)
            {
                item.Dispose();
            }
        }

        private static ulong ParseAddress(string bluetoothAddress)
        {
            var hex = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
            return Convert.ToUInt64(hex, 16);
        }
    }
}
