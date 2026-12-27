using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class AccessoryNotificationService
{
    private readonly IAccessorySnapshotStore _store;
    private readonly IDeviceNotificationSettings _settings;
    private readonly IAccessoryToastSink _toasts;
    private readonly TreasureTagAlertCoordinator? _alerts;
    private readonly IBatteryProgressToast? _batteryProgress;
    private readonly IBluetoothRadioState _radio;
    private readonly IAccessoryNotificationLock? _notificationLock;

    public AccessoryNotificationService(
        IAccessorySnapshotStore store,
        IDeviceNotificationSettings settings,
        IAccessoryToastSink toasts,
        TreasureTagAlertCoordinator? alerts = null,
        IBatteryProgressToast? batteryProgress = null,
        IBluetoothRadioState? radio = null,
        IAccessoryNotificationLock? notificationLock = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _toasts = toasts ?? throw new ArgumentNullException(nameof(toasts));
        _alerts = alerts;
        _batteryProgress = batteryProgress;
        _radio = radio ?? AlwaysOnBluetoothRadio.Instance;
        _notificationLock = notificationLock ?? (store as IAccessoryNotificationLockProvider)?.NotificationLock;
    }

    public void Observe(IReadOnlyList<ConnectedDevice> devices)
    {
        Observe(devices, null);
    }

    public void Observe(IReadOnlyList<ConnectedDevice> devices, IDisposable? heldLock)
    {
        using (Enter(heldLock))
        {
            var current = devices ?? Array.Empty<ConnectedDevice>();
            var previousState = _store.Load();
            if (!previousState.HasBaseline)
            {
                _store.Save(Capture(current, previousState));
                return;
            }

            var pending = new PendingNotifications(this);
            foreach (var device in current)
            {
                Evaluate(device, previousState, pending);
            }

            _store.Save(Capture(current, previousState));
            pending.Flush();
        }
    }

    public void ObserveChange(ConnectedDevice device)
    {
        ObserveChange(device, null);
    }

    public void ObserveChange(ConnectedDevice device, IDisposable? heldLock)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        using (Enter(heldLock))
        {
            var previousState = _store.Load();
            var snapshots = new Dictionary<string, AccessoryDeviceSnapshot>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in previousState.Devices)
            {
                snapshots[pair.Key] = pair.Value;
            }
            if (!previousState.HasBaseline)
            {
                snapshots[device.BluetoothAddress] = new AccessoryDeviceSnapshot(device.IsConnected, device.BatteryPercent);
                _store.Save(new AccessoryMonitorState(hasBaseline: true, snapshots));
                return;
            }

            var pending = new PendingNotifications(this);
            Evaluate(device, previousState, pending);
            snapshots[device.BluetoothAddress] = SnapshotOf(device, previousState);
            _store.Save(new AccessoryMonitorState(hasBaseline: true, snapshots));
            pending.Flush();
        }
    }

    // A queued event describes an actual transition, even when the app has no baseline yet.
    public void ObserveQueuedEvent(DeviceHubEvent item, ConnectedDevice device, IDisposable? heldLock)
    {
        if (item is null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        if (heldLock is null && _notificationLock != null)
        {
            using (var lease = _notificationLock.Acquire())
            {
                ObserveQueuedEvent(item, device, lease);
            }
            return;
        }

        var state = _store.Load();
        if (!state.HasBaseline)
        {
            var wasConnected = item.Kind != DeviceHubEvent.Connected;
            var baseline = new Dictionary<string, AccessoryDeviceSnapshot>(StringComparer.OrdinalIgnoreCase)
            {
                [device.BluetoothAddress] = new AccessoryDeviceSnapshot(wasConnected, null)
            };
            _store.Save(new AccessoryMonitorState(hasBaseline: true, baseline));
        }

        ObserveChange(device, heldLock);
    }

    private IDisposable? Enter(IDisposable? heldLock)
    {
        if (_notificationLock is null)
        {
            return null;
        }

        if (_notificationLock is FileAccessoryNotificationLock fileLock && fileLock.Owns(heldLock))
        {
            return null;
        }

        return _notificationLock.Acquire();
    }

    private void Evaluate(ConnectedDevice device, AccessoryMonitorState previousState, PendingNotifications pending)
    {
        var toasts = pending.Toasts;
        var batteryProgress = pending.BatteryProgress;
        previousState.Devices.TryGetValue(device.BluetoothAddress, out var previous);
        var profile = NokiaAccessoryCatalog.Resolve(device);
        var displayName = string.IsNullOrWhiteSpace(device.Name) ? profile.DisplayName : device.Name;
        var iconUri = ListingTileIcon.UriForList(profile.IconKey);
        var launchArguments = AccessoryToastFactory.LaunchArguments(device.BluetoothAddress);
        var connectChoice = _settings.Read(
            device.BluetoothAddress,
            DeviceNotificationCatalog.ConnectOptionId,
            DeviceNotificationCatalog.NoActionChoice);
        if (AccessoryNotificationPolicy.ShouldShowConnectToast(previous.IsConnected, device.IsConnected, connectChoice))
        {
            toasts.Show(displayName, displayName + " conectado.", iconUri, launchArguments);
        }

        if (BluetoothRadioOffPolicy.SuppressesDisconnectAlerts(_radio.IsOn)
            && previous.IsConnected
            && !device.IsConnected)
        {
            batteryProgress?.Remove(device.BluetoothAddress);
            return;
        }

        if (previous.IsConnected && !device.IsConnected && TreasureTagAlertPolicy.AppliesToLostTag(profile.Kind))
        {
            pending.Add(() => _alerts?.HandleDisconnect(
                ConnectedDevice.Create(device.BluetoothAddress, displayName, isConnected: true, previous.BatteryPercent),
                device));
        }
        else if (AccessoryNotificationPolicy.ShouldShowDisconnectToast(previous.IsConnected, device.IsConnected, connectChoice))
        {
            toasts.Show(displayName, displayName + " desconectado.", iconUri, launchArguments);
        }

        if (!AccessoryBatteryCatalog.HasAccessoryBattery(profile.Kind))
        {
            return;
        }

        var previousLevel = SessionBattery(previous);
        var level = device.BatteryPercent ?? previousLevel;
        if (AccessoryNotificationPolicy.IsLowBattery(previousLevel)
            && (!device.IsConnected || !AccessoryNotificationPolicy.IsLowBattery(level)))
        {
            batteryProgress?.Remove(device.BluetoothAddress);
            return;
        }

        var batteryChoice = _settings.Read(
            device.BluetoothAddress,
            DeviceNotificationCatalog.BatteryLowOptionId,
            DeviceNotificationCatalog.NoActionChoice);
        if (AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previousLevel,
            device.BatteryPercent,
            device.IsConnected,
            batteryChoice))
        {
            var percent = device.BatteryPercent.GetValueOrDefault();
            if (batteryProgress is null)
            {
                var body = AccessoryToastCopy.LowBatteryBody(displayName, percent);
                toasts.Show(displayName, body, iconUri, launchArguments);
            }
            else
            {
                batteryProgress.Show(device.BluetoothAddress, displayName, percent, iconUri, launchArguments);
            }
        }
        else if (batteryChoice == DeviceNotificationCatalog.ShowNotificationChoice
            && device.IsConnected
            && level != previousLevel
            && AccessoryNotificationPolicy.IsLowBattery(level))
        {
            batteryProgress?.Update(device.BluetoothAddress, level.GetValueOrDefault());
        }
    }

    private static AccessoryMonitorState Capture(
        IReadOnlyList<ConnectedDevice> devices,
        AccessoryMonitorState previousState)
    {
        var snapshots = new Dictionary<string, AccessoryDeviceSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in devices)
        {
            snapshots[device.BluetoothAddress] = SnapshotOf(device, previousState);
        }

        return new AccessoryMonitorState(hasBaseline: true, snapshots);
    }

    // The level belongs to one connection: a failed reading keeps it, a disconnect forgets it.
    private static AccessoryDeviceSnapshot SnapshotOf(ConnectedDevice device, AccessoryMonitorState previousState)
    {
        if (!device.IsConnected)
        {
            return new AccessoryDeviceSnapshot(isConnected: false, batteryPercent: null);
        }

        previousState.Devices.TryGetValue(device.BluetoothAddress, out var previous);
        return new AccessoryDeviceSnapshot(isConnected: true, device.BatteryPercent ?? SessionBattery(previous));
    }

    private static int? SessionBattery(AccessoryDeviceSnapshot snapshot)
    {
        return snapshot.IsConnected ? snapshot.BatteryPercent : null;
    }

    private sealed class PendingNotifications
    {
        private readonly List<Action> _actions = new();

        public PendingNotifications(AccessoryNotificationService owner)
        {
            Toasts = new DeferredToastSink(owner._toasts, _actions);
            BatteryProgress = owner._batteryProgress is null
                ? null
                : new DeferredBatteryProgress(owner._batteryProgress, _actions);
        }

        public IAccessoryToastSink Toasts { get; }

        public IBatteryProgressToast? BatteryProgress { get; }

        public void Add(Action action) => _actions.Add(action);

        public void Flush()
        {
            foreach (var action in _actions)
            {
                action();
            }
        }
    }

    private sealed class DeferredToastSink : IAccessoryToastSink
    {
        private readonly IAccessoryToastSink _inner;
        private readonly List<Action> _actions;

        public DeferredToastSink(IAccessoryToastSink inner, List<Action> actions)
        {
            _inner = inner;
            _actions = actions;
        }

        public void Show(string title, string body, string iconUri, string launchArguments, bool silent = false, string? audioUri = null)
        {
            var identity = AccessoryToastIdentity.Create(launchArguments, body);
            if (identity != null && _inner is ITaggedAccessoryToastSink tagged && !silent && audioUri is null)
            {
                _actions.Add(() => tagged.ShowTagged(title, body, iconUri, launchArguments, identity));
                return;
            }

            _actions.Add(() => _inner.Show(title, body, iconUri, launchArguments, silent, audioUri));
        }
    }

    private sealed class DeferredBatteryProgress : IBatteryProgressToast
    {
        private readonly IBatteryProgressToast _inner;
        private readonly List<Action> _actions;

        public DeferredBatteryProgress(IBatteryProgressToast inner, List<Action> actions)
        {
            _inner = inner;
            _actions = actions;
        }

        public void Show(string bluetoothAddress, string title, int percent, string iconUri, string launchArguments)
            => _actions.Add(() => _inner.Show(bluetoothAddress, title, percent, iconUri, launchArguments));

        public void Update(string bluetoothAddress, int percent)
            => _actions.Add(() => _inner.Update(bluetoothAddress, percent));

        public void Remove(string bluetoothAddress)
            => _actions.Add(() => _inner.Remove(bluetoothAddress));
    }
}
