using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Storage;

namespace NokiaGadgets.Monitor;

internal sealed class BluetoothAccessoryWatcher
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    private readonly AccessoryChangePublisher _publisher;
    private readonly IAccessoryBatteryReader _battery;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, WatchedDevice> _devices = new(StringComparer.OrdinalIgnoreCase);
    private readonly SqliteDeviceStore _store;
    private static BluetoothAccessoryWatcher? _current;

    public BluetoothAccessoryWatcher(IAccessoryChangeTransport client, IAccessoryBatteryReader battery)
    {
        _publisher = new AccessoryChangePublisher(client);
        _battery = battery;
        _store = MonitorDeviceStoreFactory.Create();
        _current = this;
    }

    public static void ReleaseHeldDevices()
    {
        _current?.DropHeldDevices();
    }

    public static void ReleaseDevice(string bluetoothAddress)
    {
        var current = _current;
        if (current == null)
        {
            return;
        }

        current.Detach(bluetoothAddress);
    }

    private void DropHeldDevices()
    {
        foreach (var address in _devices.Keys.ToList())
        {
            if (IsDisconnectHeld(address))
            {
                Detach(address);
            }
        }
    }

    public async Task RunAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        while (Program.ShouldKeepRunning())
        {
            try
            {
                if (Program.ShouldWatchAccessories())
                {
                    await RefreshWatchedDevicesAsync().ConfigureAwait(false);
                    await PublishSnapshotsAsync(force: false).ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(RefreshInterval).ConfigureAwait(false);
        }
    }

    private async Task RefreshWatchedDevicesAsync()
    {
        var stored = await LoadWatchedAddressesAsync().ConfigureAwait(false);
        await AttachClassicAsync(stored).ConfigureAwait(false);
        await AttachLowEnergyAsync(stored).ConfigureAwait(false);

        foreach (var address in _devices.Keys.ToList())
        {
            if (!stored.Contains(address) || IsDisconnectHeld(address))
            {
                Detach(address);
            }
        }
    }

    private static bool IsDisconnectHeld(string address)
    {
        return BluetoothDisconnectHoldStore.Contains(ApplicationData.Current.LocalFolder.Path, address);
    }

    private async Task<HashSet<string>> LoadWatchedAddressesAsync()
    {
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var hidden = await _store.LoadHiddenAddressesAsync().ConfigureAwait(false);
        var hiddenSet = new HashSet<string>(hidden, StringComparer.OrdinalIgnoreCase);
        return stored
            .Select(device => device.BluetoothAddress)
            .Where(address => !hiddenSet.Contains(address) && ConnectedDevice.IsBluetoothAddress(address))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task AttachClassicAsync(HashSet<string> stored)
    {
        var found = await DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromPairingState(true));
        foreach (var info in found)
        {
            var device = await BluetoothDevice.FromIdAsync(info.Id);
            if (device == null)
            {
                continue;
            }

            var address = FormatAddress(device.BluetoothAddress);
            if (!stored.Contains(address) || _devices.ContainsKey(address) || IsDisconnectHeld(address))
            {
                device.Dispose();
                continue;
            }

            var watched = new WatchedDevice(address, device.Name ?? info.Name, lowEnergy: false, device, null);
            device.ConnectionStatusChanged += OnClassicConnectionChanged;
            _devices[address] = watched;
            if (IsDisconnectHeld(address))
            {
                Detach(address);
            }
        }
    }

    private async Task AttachLowEnergyAsync(HashSet<string> stored)
    {
        var found = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
        foreach (var info in found)
        {
            var device = await BluetoothLEDevice.FromIdAsync(info.Id);
            if (device == null)
            {
                continue;
            }

            var address = FormatAddress(device.BluetoothAddress);
            if (!stored.Contains(address) || _devices.ContainsKey(address) || IsDisconnectHeld(address))
            {
                device.Dispose();
                continue;
            }

            var watched = new WatchedDevice(address, device.Name ?? info.Name, lowEnergy: true, null, device);
            device.ConnectionStatusChanged += OnLowEnergyConnectionChanged;
            _devices[address] = watched;
            if (IsDisconnectHeld(address))
            {
                Detach(address);
            }
        }
    }

    private async void OnClassicConnectionChanged(BluetoothDevice sender, object args)
    {
        await PublishDeviceAsync(FormatAddress(sender.BluetoothAddress), force: true).ConfigureAwait(false);
    }

    private async void OnLowEnergyConnectionChanged(BluetoothLEDevice sender, object args)
    {
        await PublishDeviceAsync(FormatAddress(sender.BluetoothAddress), force: true).ConfigureAwait(false);
    }

    private async Task PublishSnapshotsAsync(bool force)
    {
        foreach (var address in _devices.Keys.ToList())
        {
            await PublishDeviceAsync(address, force).ConfigureAwait(false);
        }
    }

    private async Task PublishDeviceAsync(string address, bool force)
    {
        if (!_devices.TryGetValue(address, out var watched))
        {
            return;
        }

        try
        {
            var connected = await ReadConnectedAsync(watched).ConfigureAwait(false);
            if (IsDisconnectHeld(address))
            {
                return;
            }

            int? battery = null;
            if (connected)
            {
                battery = _battery is IMonitorDeviceBatteryReader monitor
                    ? await monitor.ReadDeviceAsync(
                        ConnectedDevice.Create(address, watched.Name, isConnected: true),
                        watched.LowEnergy).ConfigureAwait(false)
                    : await _battery.ReadBatteryAsync(address, watched.LowEnergy).ConfigureAwait(false);
            }
            else if (_battery is IMonitorDeviceBatteryReader monitor)
            {
                monitor.Forget(address);
            }

            if (connected)
            {
                battery = ConnectedDevice.Create(address, watched.Name, isConnected: true, battery).BatteryPercent;
            }

            await _publisher.PublishAsync(
                new AccessoryChangeNotice(address, watched.Name, connected, battery),
                force,
                () => Program.WriteTrace(address + " connected=" + connected + " battery=" + (battery?.ToString() ?? "-")))
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Program.WriteError(exception);
        }
    }

    private static async Task<bool> ReadConnectedAsync(WatchedDevice watched)
    {
        var rawAddress = Convert.ToUInt64(watched.Address.Replace(":", string.Empty), 16);
        if (watched.LowEnergy)
        {
            var lowEnergy = await BluetoothLEDevice.FromBluetoothAddressAsync(rawAddress);
            if (lowEnergy == null)
            {
                return watched.IsConnected;
            }

            var connected = lowEnergy.ConnectionStatus == BluetoothConnectionStatus.Connected;
            lowEnergy.Dispose();
            return connected;
        }

        var classic = await BluetoothDevice.FromBluetoothAddressAsync(rawAddress);
        if (classic == null)
        {
            return watched.IsConnected;
        }

        var classicConnected = classic.ConnectionStatus == BluetoothConnectionStatus.Connected;
        classic.Dispose();
        return classicConnected;
    }

    private void Detach(string address)
    {
        if (!_devices.TryRemove(address, out var watched))
        {
            return;
        }

        if (watched.Classic != null)
        {
            watched.Classic.ConnectionStatusChanged -= OnClassicConnectionChanged;
        }

        if (watched.LowEnergyDevice != null)
        {
            watched.LowEnergyDevice.ConnectionStatusChanged -= OnLowEnergyConnectionChanged;
        }

        watched.Dispose();
        _publisher.Forget(address);
        if (_battery is IMonitorDeviceBatteryReader monitor)
        {
            monitor.Forget(address);
        }
    }

    private static string FormatAddress(ulong bluetoothAddress)
    {
        return ConnectedDevice.NormalizeAddress(bluetoothAddress.ToString("X12"));
    }

    private sealed class WatchedDevice : IDisposable
    {
        public WatchedDevice(
            string address,
            string name,
            bool lowEnergy,
            BluetoothDevice? classic,
            BluetoothLEDevice? lowEnergyDevice)
        {
            Address = address;
            Name = name ?? string.Empty;
            LowEnergy = lowEnergy;
            Classic = classic;
            LowEnergyDevice = lowEnergyDevice;
        }

        public string Address { get; }

        public string Name { get; }

        public bool LowEnergy { get; }

        public BluetoothDevice? Classic { get; }

        public BluetoothLEDevice? LowEnergyDevice { get; }

        public bool IsConnected =>
            Classic?.ConnectionStatus == BluetoothConnectionStatus.Connected
            || LowEnergyDevice?.ConnectionStatus == BluetoothConnectionStatus.Connected;

        public void Dispose()
        {
            Classic?.Dispose();
            LowEnergyDevice?.Dispose();
        }
    }
}
