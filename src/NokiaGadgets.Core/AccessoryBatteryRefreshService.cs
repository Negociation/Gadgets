using System.Diagnostics;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class AccessoryBatteryRefreshOptions
{
    public AccessoryBatteryCache? Cache { get; set; }
    public Action<ConnectedDevice>? Changed { get; set; }
    public Action<string>? Log { get; set; }
    public Func<Task<IReadOnlyList<DeviceHubDeviceFile>>>? ReadDeviceHubAsync { get; set; }
    public TimeSpan DeviceTimeout { get; set; } = TimeSpan.FromSeconds(20);
    public TimeSpan TotalTimeout { get; set; } = TimeSpan.FromSeconds(25);
}

// Reads missing battery levels after connection notifications have been delivered.
public sealed class AccessoryBatteryRefreshService
{
    private readonly DeviceCatalogService _catalog;
    private readonly IAccessoryDeviceBatteryReader _reader;
    private readonly IAccessoryNotificationLock _lock;
    private readonly AccessoryBatteryRefreshOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public AccessoryBatteryRefreshService(
        DeviceCatalogService catalog,
        IAccessoryDeviceBatteryReader reader,
        IAccessoryNotificationLock notificationLock,
        AccessoryBatteryRefreshOptions? options = null)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _lock = notificationLock ?? throw new ArgumentNullException(nameof(notificationLock));
        _options = options ?? new AccessoryBatteryRefreshOptions();
    }

    public async Task RefreshAsync(CancellationToken cancellation = default)
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            var clock = Stopwatch.StartNew();
            var stored = await _catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var files = await ReadFilesAsync().ConfigureAwait(false);
            var current = DeviceHubBatteryMerge.ApplyAuthoritative(stored, files);
            _options.Cache?.Observe(current);
            _reader.ObserveConnections(current);

            foreach (var device in current)
            {
                if (cancellation.IsCancellationRequested || clock.Elapsed >= _options.TotalTimeout)
                {
                    break;
                }

                if (!NeedsBattery(device)
                    || await _catalog.IsHiddenAsync(device.BluetoothAddress).ConfigureAwait(false))
                {
                    continue;
                }

                var remaining = _options.TotalTimeout - clock.Elapsed;
                var timeout = remaining < _options.DeviceTimeout ? remaining : _options.DeviceTimeout;
                await RefreshDeviceAsync(device, timeout, cancellation).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public static bool NeedsBattery(ConnectedDevice device)
    {
        if (!device.IsConnected || device.BatteryPercent.HasValue
            || !ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
        {
            return false;
        }

        var transport = NokiaAccessoryCatalog.Resolve(device).Transport;
        return transport != AccessoryTransport.Nfc && transport != AccessoryTransport.Wired;
    }

    private async Task RefreshDeviceAsync(ConnectedDevice device, TimeSpan timeout, CancellationToken cancellation)
    {
        try
        {
            SharedGattBatterySnapshot battery;
            if (_options.Cache != null && _options.Cache.TryGet(device.BluetoothAddress, out var cached))
            {
                battery = cached;
            }
            else
            {
                var read = _reader.ReadDeviceBatteryAsync(device);
                using (var delayCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                {
                    var delay = Task.Delay(timeout, delayCancellation.Token);
                    var finished = await Task.WhenAny(read, delay).ConfigureAwait(false);
                    delayCancellation.Cancel();
                    if (finished == read)
                    {
                        battery = await read.ConfigureAwait(false);
                    }
                    else
                    {
                        _ = read.ContinueWith(
                            task => _options.Log?.Invoke("late read failed: " + task.Exception?.GetBaseException().Message),
                            TaskContinuationOptions.OnlyOnFaulted);
                        _options.Log?.Invoke($"addr={device.BluetoothAddress} battery read timed out");
                        battery = SharedGattBatterySnapshot.Empty;
                    }
                }

                _options.Cache?.Store(device.BluetoothAddress, battery);
            }

            if (!battery.Percent.HasValue)
            {
                return;
            }

            ConnectedDevice? updated;
            using (await _lock.AcquireAsync().ConfigureAwait(false))
            {
                var files = await ReadFilesAsync().ConfigureAwait(false);
                var file = files.FirstOrDefault(item =>
                    string.Equals(item.BluetoothAddress, device.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
                if (file != null && !file.IsConnected)
                {
                    _options.Cache?.Forget(device.BluetoothAddress);
                    return;
                }

                if (file?.BatteryPercent != null)
                {
                    battery = new SharedGattBatterySnapshot(file.BatteryPercent, file.IsCharging);
                }

                updated = await _catalog.ApplyBatteryAsync(device.BluetoothAddress, battery).ConfigureAwait(false);
                if (updated == null)
                {
                    _options.Cache?.Forget(device.BluetoothAddress);
                }
            }

            if (updated != null)
            {
                _options.Changed?.Invoke(updated);
            }
        }
        catch (Exception exception)
        {
            _options.Log?.Invoke($"addr={device.BluetoothAddress} battery refresh failed: {exception.Message}");
            _options.Cache?.Store(device.BluetoothAddress, SharedGattBatterySnapshot.Empty);
        }
    }

    private async Task<IReadOnlyList<DeviceHubDeviceFile>> ReadFilesAsync()
    {
        return _options.ReadDeviceHubAsync == null
            ? Array.Empty<DeviceHubDeviceFile>()
            : await _options.ReadDeviceHubAsync().ConfigureAwait(false);
    }
}
