using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AccessoryChangeSources
{
    public const string List = "lista";
    public const string Details = "detalhes";
    public const string OemTrigger = "gatilho-oem";
    public const string Timer = "timer";
    public const string Foreground = "primeiro-plano";
    public const string DesktopMonitor = "monitor-desktop";
}

public sealed class AccessoryChangeCoordinatorOptions
{
    public Func<bool> NotificationsEnabled { get; set; } = () => true;
    public Func<Task>? RefreshRadioAsync { get; set; }
    public Action<ConnectedDevice>? Changed { get; set; }
    public Action<ConnectedDevice>? ConnectionTransition { get; set; }
    public Func<ConnectedDevice, Task>? SetupRequired { get; set; }
    public Action? Notified { get; set; }
    public Action<string>? Log { get; set; }
    public DeviceHubEventQueue? Events { get; set; }
    public bool AddUnknownDevices { get; set; }
    public Func<bool> AutoWizardEnabled { get; set; } = () => false;
}

// Single path for connection and disconnection notifications on desktop and mobile.
public sealed class AccessoryChangeCoordinator
{
    private readonly DeviceCatalogService _catalog;
    private readonly AccessoryNotificationService _notifications;
    private readonly IAccessoryNotificationLock _lock;
    private readonly AccessoryChangeCoordinatorOptions _options;

    public AccessoryChangeCoordinator(
        DeviceCatalogService catalog,
        AccessoryNotificationService notifications,
        IAccessoryNotificationLock notificationLock,
        AccessoryChangeCoordinatorOptions? options = null)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _lock = notificationLock ?? throw new ArgumentNullException(nameof(notificationLock));
        _options = options ?? new AccessoryChangeCoordinatorOptions();
    }

    public async Task<bool> DispatchAsync(AccessoryChangeNotice notice, string source)
    {
        if (notice is null)
        {
            throw new ArgumentNullException(nameof(notice));
        }

        await RefreshRadioAsync().ConfigureAwait(false);
        var setup = new List<ConnectedDevice>();
        bool applied;
        using (var lease = await _lock.AcquireAsync().ConfigureAwait(false))
        {
            applied = await ApplyAsync(notice, source, lease, null, setup).ConfigureAwait(false);
        }

        await RequestSetupAsync(setup).ConfigureAwait(false);
        return applied;
    }

    public async Task<int> ProcessEventsAsync(string source)
    {
        if (_options.Events is null || _options.Events.ReadPending().Count == 0)
        {
            return 0;
        }

        await RefreshRadioAsync().ConfigureAwait(false);
        var setup = new List<ConnectedDevice>();
        int processed;
        using (var lease = await _lock.AcquireAsync().ConfigureAwait(false))
        {
            processed = await DrainAsync(source, lease, setup).ConfigureAwait(false);
        }

        await RequestSetupAsync(setup).ConfigureAwait(false);
        return processed;
    }

    // Reconciles current state even when another process already consumed the queued events.
    public async Task<int> SynchronizeLiveAsync(
        Func<Task<IReadOnlyList<AccessoryLiveSnapshot>>> readSnapshots,
        string source)
    {
        if (readSnapshots is null)
        {
            throw new ArgumentNullException(nameof(readSnapshots));
        }

        var initial = await readSnapshots().ConfigureAwait(false);
        var hasEvents = _options.Events != null && _options.Events.ReadPending().Count > 0;
        if (!hasEvents && (await FindLiveChangesAsync(initial).ConfigureAwait(false)).Count == 0)
        {
            return 0;
        }

        var setup = new List<ConnectedDevice>();
        var changed = 0;
        using (var lease = await _lock.AcquireAsync().ConfigureAwait(false))
        {
            changed += await DrainAsync(source, lease, setup).ConfigureAwait(false);
            var snapshots = await readSnapshots().ConfigureAwait(false);
            foreach (var change in await FindLiveChangesAsync(snapshots).ConfigureAwait(false))
            {
                var current = change.Current;
                var updated = change.Updated;
                if (current.IsConnected != updated.IsConnected)
                {
                    if (await ApplyAsync(
                            new AccessoryChangeNotice(
                                current.BluetoothAddress,
                                current.Name,
                                updated.IsConnected,
                                updated.BatteryPercent),
                            source,
                            lease,
                            null,
                            setup).ConfigureAwait(false))
                    {
                        changed++;
                        if (updated.IsConnected && updated.IsCharging)
                        {
                            var charging = await _catalog.ApplyLiveBatteryAsync(updated).ConfigureAwait(false);
                            if (charging != null)
                            {
                                _options.Changed?.Invoke(charging);
                            }
                        }
                    }

                    continue;
                }

                var saved = await _catalog.ApplyLiveBatteryAsync(updated).ConfigureAwait(false);
                if (saved != null)
                {
                    _options.Changed?.Invoke(saved);
                    changed++;
                }
            }
        }

        await RequestSetupAsync(setup).ConfigureAwait(false);
        return changed;
    }

    private async Task<List<LiveChange>> FindLiveChangesAsync(IReadOnlyList<AccessoryLiveSnapshot> snapshots)
    {
        var changes = new List<LiveChange>();
        if (snapshots.Count == 0)
        {
            return changes;
        }

        var byAddress = new Dictionary<string, AccessoryLiveSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (var snapshot in snapshots)
        {
            byAddress[snapshot.BluetoothAddress] = snapshot;
        }

        var hidden = new HashSet<string>(
            (await _catalog.LoadDeletedDevicesAsync().ConfigureAwait(false))
                .Where(entry => entry.IsDeleted)
                .Select(entry => entry.BluetoothAddress),
            StringComparer.OrdinalIgnoreCase);

        foreach (var current in await _catalog.LoadStoredDevicesAsync().ConfigureAwait(false))
        {
            if (!ConnectedDevice.IsBluetoothAddress(current.BluetoothAddress)
                || hidden.Contains(current.BluetoothAddress)
                || !byAddress.TryGetValue(current.BluetoothAddress, out var snapshot))
            {
                continue;
            }

            var updated = snapshot.ApplyTo(current);
            if (AccessoryLiveSnapshot.Differs(current, updated)
                && !await _catalog.IsHiddenAsync(current.BluetoothAddress).ConfigureAwait(false))
            {
                changes.Add(new LiveChange(current, updated));
            }
        }

        return changes;
    }

    private sealed class LiveChange
    {
        public LiveChange(ConnectedDevice current, ConnectedDevice updated)
        {
            Current = current;
            Updated = updated;
        }

        public ConnectedDevice Current { get; }
        public ConnectedDevice Updated { get; }
    }

    public async Task ObserveSnapshotAsync(IReadOnlyList<ConnectedDevice> devices, string source)
    {
        await RefreshRadioAsync().ConfigureAwait(false);
        var setup = new List<ConnectedDevice>();
        using (var lease = await _lock.AcquireAsync().ConfigureAwait(false))
        {
            await DrainAsync(source, lease, setup).ConfigureAwait(false);

            // Read the catalog under the lock so a stale screen cannot undo a newer event.
            var current = await _catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            if (current.Count == 0 && devices != null && devices.Count > 0)
            {
                current = devices;
            }

            var deleted = (await _catalog.LoadDeletedDevicesAsync().ConfigureAwait(false))
                .Where(entry => entry.IsDeleted)
                .Select(entry => entry.BluetoothAddress);
            current = DeviceVisibility.ExcludeRemoved(current, deleted);

            _options.Log?.Invoke(
                $"source={source} snapshot count={current.Count} at={DateTimeOffset.Now:o}");
            _notifications.Observe(current, lease);
        }

        await RequestSetupAsync(setup).ConfigureAwait(false);
    }

    private async Task<int> DrainAsync(string source, IDisposable lease, List<ConnectedDevice> setup)
    {
        var queue = _options.Events;
        if (queue is null)
        {
            return 0;
        }

        var processed = 0;
        foreach (var item in queue.ReadPending())
        {
            _options.Log?.Invoke(
                $"source={source} event={item.Sequence} kind={item.Kind} addr={item.Notice.BluetoothAddress}"
                + $" eventTime={item.OccurredAt:o} received={DateTimeOffset.Now:o}");
            await ApplyAsync(item.Notice, source, lease, item, setup).ConfigureAwait(false);
            queue.Acknowledge(item);
            processed++;
        }

        return processed;
    }

    private async Task<bool> ApplyAsync(
        AccessoryChangeNotice notice,
        string source,
        IDisposable lease,
        DeviceHubEvent? item,
        List<ConnectedDevice> setup)
    {
        var restored = false;
        var history = (await _catalog.LoadDeletedDevicesAsync().ConfigureAwait(false))
            .LastOrDefault(entry => string.Equals(
                entry.BluetoothAddress,
                notice.BluetoothAddress,
                StringComparison.OrdinalIgnoreCase));

        if (item?.OccurredAt != null && history != null
            && item.OccurredAt.Value.UtcDateTime <= history.DeletedAtUtc)
        {
            _options.Log?.Invoke($"source={source} event={item.Sequence} ignored=before-deletion");
            return false;
        }

        if (await _catalog.IsHiddenAsync(notice.BluetoothAddress).ConfigureAwait(false))
        {
            if (item != null && item.Kind == DeviceHubEvent.LowBattery)
            {
                _options.Log?.Invoke($"source={source} event={item.Sequence} ignored=deleted");
                return false;
            }

            var observed = ConnectedDevice.Create(
                notice.BluetoothAddress,
                string.IsNullOrWhiteSpace(notice.Name) ? history?.Name ?? string.Empty : notice.Name,
                notice.IsConnected,
                notice.BatteryPercent,
                item?.IsCharging ?? false);
            var result = await _catalog.ObserveDeletedDeviceAsync(
                observed,
                item?.OccurredAt?.UtcDateTime).ConfigureAwait(false);
            if (result != DeletedDeviceObservation.Restored)
            {
                _options.Log?.Invoke($"source={source} addr={notice.BluetoothAddress} ignored=deleted");
                return false;
            }

            restored = true;
            _options.Log?.Invoke($"source={source} addr={notice.BluetoothAddress} restored=new-record");
        }
        else if (item != null && history?.RestoredAtUtc != null && item.OccurredAt != null
                 && item.OccurredAt.Value.UtcDateTime <= history.RestoredAtUtc.Value
                 && !notice.IsConnected)
        {
            // A scan already restored the device after this disconnection.
            _options.Log?.Invoke($"source={source} event={item.Sequence} ignored=before-restoration");
            return false;
        }

        var stored = await _catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
        var restoredDevice = restored
            ? stored.FirstOrDefault(device =>
                string.Equals(device.BluetoothAddress, notice.BluetoothAddress, StringComparison.OrdinalIgnoreCase))
            : null;
        var storedDevice = restored
            ? null
            : stored.FirstOrDefault(device =>
                string.Equals(device.BluetoothAddress, notice.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
        if (storedDevice is null && !restored)
        {
            if (!_options.AddUnknownDevices || !notice.IsConnected)
            {
                return false;
            }
        }

        var name = string.IsNullOrWhiteSpace(notice.Name)
            ? storedDevice?.Name ?? history?.Name ?? string.Empty
            : notice.Name;
        var device = ConnectedDevice.Create(
            notice.BluetoothAddress,
            name,
            notice.IsConnected,
            notice.BatteryPercent,
            item?.IsCharging ?? storedDevice?.IsCharging ?? false,
            storedDevice?.AudioLink ?? restoredDevice?.AudioLink ?? AudioLink.None,
            storedDevice?.HasMicrophone ?? restoredDevice?.HasMicrophone ?? false);

        if (storedDevice is null)
        {
            await _catalog.AddFromConnectionAsync(device).ConfigureAwait(false);
        }
        else
        {
            await _catalog.ApplyConnectionChangeAsync(device).ConfigureAwait(false);
        }

        if (storedDevice is null || storedDevice.IsConnected != notice.IsConnected
            || (item != null && item.Kind != DeviceHubEvent.LowBattery))
        {
            try
            {
                _options.ConnectionTransition?.Invoke(device);
            }
            catch (Exception exception)
            {
                _options.Log?.Invoke("connection transition callback failed: " + exception.Message);
            }
        }

        _options.Changed?.Invoke(device);

        var startedConnection = notice.IsConnected && (storedDevice is null || !storedDevice.IsConnected);
        if (startedConnection && _options.SetupRequired != null)
        {
            var completed = await _catalog.IsOobeCompletedAsync(device.BluetoothAddress).ConfigureAwait(false);
            var hidden = await _catalog.IsHiddenAsync(device.BluetoothAddress).ConfigureAwait(false);
            var pendingRestoredSetup = (await _catalog.LoadPendingSetupAsync().ConfigureAwait(false))
                .Any(address => string.Equals(address, device.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
            var shouldLaunch = pendingRestoredSetup
                ? AutoWizardPolicy.ShouldLaunchRestored(_options.AutoWizardEnabled(), device, completed, hidden)
                : AutoWizardPolicy.ShouldLaunch(
                    _options.AutoWizardEnabled(),
                    device.IsConnected,
                    completed,
                    hidden,
                    device.Name,
                    device.AudioLink == AudioLink.Bluetooth);
            if (shouldLaunch)
            {
                setup.Add(device);
            }
        }

        if (!_options.NotificationsEnabled())
        {
            return true;
        }

        if (item != null)
        {
            _notifications.ObserveQueuedEvent(item, device, lease);
        }
        else
        {
            _notifications.ObserveChange(device, lease);
        }

        _options.Notified?.Invoke();
        return true;
    }

    private Task RefreshRadioAsync()
    {
        return _options.RefreshRadioAsync?.Invoke() ?? Task.CompletedTask;
    }

    private async Task RequestSetupAsync(IEnumerable<ConnectedDevice> devices)
    {
        if (_options.SetupRequired is null)
        {
            return;
        }

        foreach (var device in devices)
        {
            await _options.SetupRequired(device).ConfigureAwait(false);
        }
    }
}
