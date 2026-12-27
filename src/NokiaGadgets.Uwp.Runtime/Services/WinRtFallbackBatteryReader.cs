using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Services;
using Windows.Devices.Bluetooth;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public class WinRtFallbackBatteryReader : IAccessoryDeviceBatteryReader
    {
        private const string Source = "battery";
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> DeviceGates =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        private readonly bool _usesDeviceHub;
        private readonly bool _isMobile;
        private readonly WinRtClassicBatteryReader _classic = new WinRtClassicBatteryReader();
        private readonly WinRtHandsFreeBatteryReader _windows = new WinRtHandsFreeBatteryReader();
        private readonly WinRtAccessoryGattBatteryReader _gatt = new WinRtAccessoryGattBatteryReader();
        private readonly WinRtDirectHandsFreeBatteryReader _directHandsFree = new WinRtDirectHandsFreeBatteryReader();

        public WinRtFallbackBatteryReader(MonitoringPlatform platform, AccessoryBatteryCache cache)
        {
            _usesDeviceHub = platform == MonitoringPlatform.MobileModern;
            _isMobile = platform != MonitoringPlatform.Desktop;
            Cache = cache ?? throw new ArgumentNullException(nameof(cache));
        }

        protected AccessoryBatteryCache Cache { get; }

        public async Task<int?> ReadBatteryAsync(string bluetoothAddress, bool lowEnergy)
        {
            var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            var name = string.Empty;
            try
            {
                if (lowEnergy)
                {
                    using (var device = await BluetoothLEDevice.FromBluetoothAddressAsync(Parse(address)))
                    {
                        name = device?.Name ?? string.Empty;
                    }
                }
                else
                {
                    using (var device = await BluetoothDevice.FromBluetoothAddressAsync(Parse(address)))
                    {
                        name = device?.Name ?? string.Empty;
                    }
                }
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(Source, exception);
            }

            var result = await ReadDeviceBatteryAsync(ConnectedDevice.Create(address, name, true)).ConfigureAwait(false);
            return result.Percent;
        }

        public void ObserveConnections(IReadOnlyList<ConnectedDevice> devices)
        {
            Cache.Observe(devices);
        }

        public async Task<SharedGattBatterySnapshot> ReadDeviceBatteryAsync(ConnectedDevice device)
        {
            if (device == null || !device.IsConnected || !ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
            {
                return SharedGattBatterySnapshot.Empty;
            }

            if (BluetoothDisconnectHoldStore.Contains(
                    Windows.Storage.ApplicationData.Current.LocalFolder.Path,
                    device.BluetoothAddress))
            {
                return SharedGattBatterySnapshot.Empty;
            }

            var address = device.BluetoothAddress;
            var gate = DeviceGates.GetOrAdd(address, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_usesDeviceHub)
                {
                    var file = await FindDeviceHubFileAsync(address).ConfigureAwait(false);
                    if (file != null && !file.IsConnected)
                    {
                        Cache.Forget(address);
                        return SharedGattBatterySnapshot.Empty;
                    }

                    if (file?.BatteryPercent != null)
                    {
                        return Log(address, "device-hub", new SharedGattBatterySnapshot(file.BatteryPercent, file.IsCharging));
                    }

                    var handsFree = DeviceHubServiceBattery.ReadHandsFree(
                        device, DeviceHubServiceContract.HandsFreeBatteryFolder);
                    if (handsFree.HasValue)
                    {
                        return Log(address, "hands-free-service", new SharedGattBatterySnapshot(handsFree.Value, false));
                    }
                }

                if (Cache.TryGet(address, out var cached))
                {
                    return cached;
                }

                var result = await ReadFallbacksAsync(device).ConfigureAwait(false);
                if (_usesDeviceHub)
                {
                    var file = await FindDeviceHubFileAsync(address).ConfigureAwait(false);
                    if (file != null && !file.IsConnected)
                    {
                        Cache.Forget(address);
                        return SharedGattBatterySnapshot.Empty;
                    }
                }

                Cache.Store(address, result);
                return Log(address, result.Percent.HasValue ? "fallback" : "unknown", result);
            }
            finally
            {
                gate.Release();
            }
        }

        private async Task<SharedGattBatterySnapshot> ReadFallbacksAsync(ConnectedDevice device)
        {
            var address = device.BluetoothAddress;
            var profile = NokiaAccessoryCatalog.Resolve(device);
            if (profile.Transport == AccessoryTransport.Nfc || profile.Transport == AccessoryTransport.Wired)
            {
                return SharedGattBatterySnapshot.Empty;
            }

            var windows = await AttemptAsync(address, "windows", async () =>
                new SharedGattBatterySnapshot(await _windows.ReadAsync(address).ConfigureAwait(false), false))
                .ConfigureAwait(false);
            if (windows.Percent.HasValue)
            {
                return Log(address, "windows", windows);
            }

            var usesGenericBattery = AccessoryGattBatteryPolicy.UsesGenericBattery(address, profile);
            var isTreasure = profile.Kind == AccessoryKind.TreasureTag
                || profile.Kind == AccessoryKind.TreasureTagMini
                || profile.Kind == AccessoryKind.Valora;
            var monitorOwnsTreasure = isTreasure && !_isMobile && WinRtMonitorHeartbeat.IsAlive();

            if (AccessoryGattBatteryPolicy.ShouldQuery(monitorOwnsTreasure))
            {
                var gatt = await AttemptAsync(
                    address,
                    "gatt",
                    () => usesGenericBattery
                        ? _gatt.ReadGenericAsync(address)
                        : _gatt.ReadStandardAsync(address, true)).ConfigureAwait(false);
                if (gatt.Percent.HasValue)
                {
                    return Log(address, "gatt", gatt);
                }
            }

            if (JblBattery.Supports(device.Name))
            {
                var jbl = await AttemptAsync(
                    address,
                    "jbl",
                    () => _gatt.ReadJblAsync(address, device.Name)).ConfigureAwait(false);
                if (jbl.Percent.HasValue)
                {
                    return Log(address, "jbl", jbl);
                }
            }

            if (ClassicBatteryRfcomm.ShouldQuery(device))
            {
                var classic = await AttemptAsync(address, "rfcomm", async () =>
                    new SharedGattBatterySnapshot(
                        await _classic.ReadPercentAsync(address, device.Name).ConfigureAwait(false),
                        false)).ConfigureAwait(false);
                if (classic.Percent.HasValue)
                {
                    return Log(address, "rfcomm", classic);
                }
            }

            if (_isMobile && await IsAudioDeviceAsync(device, profile).ConfigureAwait(false)
                && Cache.TryBeginHandsFree(address))
            {
                var direct = await AttemptAsync(address, "hands-free-direct", async () =>
                    new SharedGattBatterySnapshot(
                        await _directHandsFree.ReadAsync(address).ConfigureAwait(false),
                        false)).ConfigureAwait(false);
                if (direct.Percent.HasValue)
                {
                    return Log(address, "hands-free-direct", direct);
                }
            }

            return SharedGattBatterySnapshot.Empty;
        }

        private static async Task<bool> IsAudioDeviceAsync(ConnectedDevice device, AccessoryProfile profile)
        {
            if (profile.Kind == AccessoryKind.W820Bt
                || profile.Kind == AccessoryKind.GenericAudioBluetooth
                || profile.Kind == AccessoryKind.PairFreeHeadset
                || device.AudioLink == AudioLink.Bluetooth)
            {
                return true;
            }

            try
            {
                using (var classic = await BluetoothDevice.FromBluetoothAddressAsync(Parse(device.BluetoothAddress)))
                {
                    return classic?.ClassOfDevice != null
                        && classic.ClassOfDevice.MajorClass == BluetoothMajorClass.AudioVideo;
                }
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(Source, exception);
                return false;
            }
        }

        private static async Task<DeviceHubDeviceFile> FindDeviceHubFileAsync(string address)
        {
            var files = await WinRtDeviceHubDropReader.ReadAsync().ConfigureAwait(false);
            return files.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task<SharedGattBatterySnapshot> AttemptAsync(
            string address,
            string method,
            Func<Task<SharedGattBatterySnapshot>> action)
        {
            try
            {
                return await action().ConfigureAwait(false) ?? SharedGattBatterySnapshot.Empty;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(Source, "addr=" + address + " method=" + method + " failed: " + exception.Message);
                return SharedGattBatterySnapshot.Empty;
            }
        }

        private static SharedGattBatterySnapshot Log(string address, string method, SharedGattBatterySnapshot value)
        {
            RuntimeDiagnosticLog.Write(
                Source,
                "addr=" + address + " source=" + method + " battery="
                + (value.Percent.HasValue ? value.Percent.Value.ToString() : "null"));
            return value;
        }

        private static ulong Parse(string address)
        {
            return Convert.ToUInt64(ConnectedDevice.NormalizeAddress(address).Replace(":", string.Empty), 16);
        }
    }
}
