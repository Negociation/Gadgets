using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Devices.Enumeration.Pnp;
using Windows.Storage.Streams;

namespace NokiaGadgets.Monitor;

internal sealed class MonitorBatteryReader
{
    private const string BatteryLifeProperty = "System.Devices.BatteryLife";
    private const string SystemClassSelector =
        "System.Devices.ClassGuid:=\"{4D36E97D-E325-11CE-BFC1-08002BE10318}\"";

    public async Task<int?> ReadAsync(string bluetoothAddress, bool lowEnergy)
    {
        var handsFree = await ReadHandsFreeAsync().ConfigureAwait(false);
        if (handsFree.TryGetValue(bluetoothAddress, out var handsFreePercent))
        {
            return handsFreePercent;
        }

        var property = await ReadBatteryLifeAsync(bluetoothAddress, lowEnergy).ConfigureAwait(false);
        if (property != null)
        {
            return property;
        }

        if (lowEnergy)
        {
            return await ReadGattAsync(bluetoothAddress).ConfigureAwait(false);
        }

        return null;
    }

    private static async Task<IReadOnlyDictionary<string, int>> ReadHandsFreeAsync()
    {
        var batteries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var found = await PnpObject.FindAllAsync(
                PnpObjectType.Device,
                new[] { HandsFreeBattery.PropertyKey },
                SystemClassSelector);
            foreach (var device in found)
            {
                var address = HandsFreeBattery.TryAddressFromDeviceId(device.Id);
                if (address == null)
                {
                    continue;
                }

                object? raw = null;
                if (device.Properties != null && device.Properties.ContainsKey(HandsFreeBattery.PropertyKey))
                {
                    raw = device.Properties[HandsFreeBattery.PropertyKey];
                }

                var percent = HandsFreeBattery.TryReadPercent(raw);
                if (percent != null)
                {
                    batteries[address] = percent.Value;
                }
            }
        }
        catch (Exception)
        {
        }

        return batteries;
    }

    private static async Task<int?> ReadBatteryLifeAsync(string bluetoothAddress, bool lowEnergy)
    {
        try
        {
            var selector = lowEnergy
                ? BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)
                : BluetoothDevice.GetDeviceSelectorFromPairingState(true);
            var found = await DeviceInformation.FindAllAsync(selector, new[] { BatteryLifeProperty });
            foreach (var info in found)
            {
                var address = await ResolveAddressAsync(info.Id, lowEnergy).ConfigureAwait(false);
                if (!string.Equals(address, bluetoothAddress, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (info.Properties != null
                    && info.Properties.ContainsKey(BatteryLifeProperty)
                    && info.Properties[BatteryLifeProperty] != null)
                {
                    return Convert.ToInt32(info.Properties[BatteryLifeProperty]);
                }
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    private static async Task<int?> ReadGattAsync(string bluetoothAddress)
    {
        BluetoothLEDevice? device = null;
        GattDeviceServicesResult? services = null;
        try
        {
            var address = Convert.ToUInt64(ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty), 16);
            device = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
            if (device == null)
            {
                return null;
            }

            services = await device.GetGattServicesForUuidAsync(NokiaUuids.Battery, BluetoothCacheMode.Cached);
            if (services.Services.Count == 0)
            {
                DisposeServices(services);
                services = await device.GetGattServicesForUuidAsync(NokiaUuids.Battery, BluetoothCacheMode.Uncached);
            }

            if (services.Services.Count == 0)
            {
                return null;
            }

            var characteristics = await services.Services[0]
                .GetCharacteristicsForUuidAsync(NokiaUuids.BatteryLevel, BluetoothCacheMode.Cached);
            if (characteristics.Characteristics.Count == 0)
            {
                characteristics = await services.Services[0]
                    .GetCharacteristicsForUuidAsync(NokiaUuids.BatteryLevel, BluetoothCacheMode.Uncached);
            }

            if (characteristics.Characteristics.Count == 0)
            {
                return null;
            }

            var result = await characteristics.Characteristics[0].ReadValueAsync(BluetoothCacheMode.Uncached);
            if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
            {
                return null;
            }

            return DataReader.FromBuffer(result.Value).ReadByte();
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (services != null)
            {
                foreach (var service in services.Services)
                {
                    service.Dispose();
                }
            }

            device?.Dispose();
        }
    }

    private static void DisposeServices(GattDeviceServicesResult services)
    {
        foreach (var service in services.Services)
        {
            service.Dispose();
        }
    }

    private static async Task<string?> ResolveAddressAsync(string deviceId, bool lowEnergy)
    {
        try
        {
            if (lowEnergy)
            {
                var device = await BluetoothLEDevice.FromIdAsync(deviceId);
                if (device == null)
                {
                    return null;
                }

                var address = FormatAddress(device.BluetoothAddress);
                device.Dispose();
                return address;
            }

            var classic = await BluetoothDevice.FromIdAsync(deviceId);
            if (classic == null)
            {
                return null;
            }

            var classicAddress = FormatAddress(classic.BluetoothAddress);
            classic.Dispose();
            return classicAddress;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string FormatAddress(ulong bluetoothAddress)
    {
        return ConnectedDevice.NormalizeAddress(bluetoothAddress.ToString("X12"));
    }
}
