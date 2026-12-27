using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Devices.Enumeration.Pnp;
using Windows.Storage.Streams;

namespace NokiaGadgets.Monitor;

internal interface IMonitorDeviceBatteryReader : IAccessoryBatteryReader
{
    Task<int?> ReadDeviceAsync(ConnectedDevice device, bool lowEnergy);

    void Forget(string address);
}

internal sealed class MonitorBatteryReader : IMonitorDeviceBatteryReader
{
    public Task<int?> ReadBatteryAsync(string bluetoothAddress, bool lowEnergy)
    {
        return ReadAsync(bluetoothAddress, lowEnergy);
    }

    private const string BatteryLifeProperty = "System.Devices.BatteryLife";
    private const string SystemClassSelector =
        "System.Devices.ClassGuid:=\"{4D36E97D-E325-11CE-BFC1-08002BE10318}\"";

    private static readonly TimeSpan GenericReadTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan GenericSuccessLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan GenericFailureLifetime = TimeSpan.FromMinutes(1);
    private readonly object _genericGate = new();
    private readonly Dictionary<string, GenericBatteryRead> _genericReads = new(StringComparer.OrdinalIgnoreCase);

    public async Task<int?> ReadDeviceAsync(ConnectedDevice device, bool lowEnergy)
    {
        var address = device.BluetoothAddress;
        if (!AccessoryGattBatteryPolicy.UsesGenericBattery(device))
        {
            return await ReadAsync(address, lowEnergy).ConfigureAwait(false);
        }

        var handsFree = await ReadHandsFreeAsync().ConfigureAwait(false);
        if (handsFree.TryGetValue(address, out var handsFreePercent))
        {
            return handsFreePercent;
        }

        var property = await ReadBatteryLifeAsync(address, lowEnergy).ConfigureAwait(false);
        var percent = HandsFreeBattery.TryReadPercent(property);
        if (percent != null)
        {
            return percent;
        }

        lock (_genericGate)
        {
            if (!_genericReads.TryGetValue(address, out var state))
            {
                state = new GenericBatteryRead();
                _genericReads[address] = state;
            }

            if (!state.IsReading && DateTime.UtcNow >= state.ExpiresAtUtc)
            {
                state.IsReading = true;
                // Connection notifications must not wait for Bluetooth discovery.
                _ = Task.Run(() => RefreshGenericAsync(address, state));
            }

            return state.Percent;
        }
    }

    public void Forget(string address)
    {
        lock (_genericGate)
        {
            _genericReads.Remove(address);
        }
    }

    private async Task RefreshGenericAsync(string address, GenericBatteryRead state)
    {
        int? percent = null;
        try
        {
            var read = ReadGattAsync(address, true);
            var finished = await Task.WhenAny(read, Task.Delay(GenericReadTimeout)).ConfigureAwait(false);
            if (finished == read)
            {
                percent = await read.ConfigureAwait(false);
            }
            else
            {
                System.Diagnostics.Trace.WriteLine("Tempo esgotado ao ler a bateria GATT de " + address);
                _ = read.ContinueWith(
                    task => System.Diagnostics.Trace.WriteLine(task.Exception),
                    TaskContinuationOptions.OnlyOnFaulted);
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.WriteLine("Falha ao ler a bateria GATT de " + address + ": " + exception.Message);
        }

        lock (_genericGate)
        {
            state.Percent = percent;
            state.ExpiresAtUtc = DateTime.UtcNow
                + (percent.HasValue ? GenericSuccessLifetime : GenericFailureLifetime);
            state.IsReading = false;
        }
    }

    private sealed class GenericBatteryRead
    {
        public int? Percent { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public bool IsReading { get; set; }
    }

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
            var queries = new List<(PnpObjectType Type, string Filter)>
            {
                (PnpObjectType.Device, SystemClassSelector),
                (PnpObjectType.Device, HandsFreeBattery.BluetoothClassSelector)
            };
            queries.AddRange(HandsFreeBattery.InterfaceSelectors.Select(selector => (PnpObjectType.DeviceInterface, selector)));

            foreach (var query in queries)
            {
                try
                {
                    var found = await PnpObject.FindAllAsync(
                        query.Type,
                        new[] { HandsFreeBattery.PropertyKey },
                        query.Filter);
                    foreach (var device in found)
                    {
                        var address = HandsFreeBattery.TryBatteryAddressFromDeviceId(device.Id);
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
                        if (percent != null && !batteries.ContainsKey(address))
                        {
                            batteries[address] = percent.Value;
                        }
                    }
                }
                catch (Exception exception)
                {
                    System.Diagnostics.Trace.WriteLine(
                        "Falha ao ler a bateria do Windows (" + query.Filter + "): " + exception.Message);
                }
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

    private static async Task<int?> ReadGattAsync(string bluetoothAddress, bool usesGenericBattery = false)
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

            if (!usesGenericBattery)
            {
                return DataReader.FromBuffer(result.Value).ReadByte();
            }

            var bytes = new byte[result.Value.Length];
            DataReader.FromBuffer(result.Value).ReadBytes(bytes);
            return GenericGattBattery.Parse(bytes);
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
