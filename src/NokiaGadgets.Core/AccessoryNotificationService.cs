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

    public AccessoryNotificationService(
        IAccessorySnapshotStore store,
        IDeviceNotificationSettings settings,
        IAccessoryToastSink toasts,
        TreasureTagAlertCoordinator? alerts = null,
        IBatteryProgressToast? batteryProgress = null,
        IBluetoothRadioState? radio = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _toasts = toasts ?? throw new ArgumentNullException(nameof(toasts));
        _alerts = alerts;
        _batteryProgress = batteryProgress;
        _radio = radio ?? AlwaysOnBluetoothRadio.Instance;
    }

    public void Observe(IReadOnlyList<ConnectedDevice> devices)
    {
        var current = devices ?? Array.Empty<ConnectedDevice>();
        var previousState = _store.Load();
        if (!previousState.HasBaseline)
        {
            _store.Save(Capture(current, previousState));
            return;
        }

        foreach (var device in current)
        {
            Evaluate(device, previousState);
        }

        _store.Save(Capture(current, previousState));
    }

    public void ObserveChange(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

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

        Evaluate(device, previousState);
        snapshots[device.BluetoothAddress] = SnapshotOf(device, previousState);
        _store.Save(new AccessoryMonitorState(hasBaseline: true, snapshots));
    }

    private void Evaluate(ConnectedDevice device, AccessoryMonitorState previousState)
    {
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
            _toasts.Show(displayName, displayName + " conectado.", iconUri, launchArguments);
        }

        if (BluetoothRadioOffPolicy.SuppressesDisconnectAlerts(_radio.IsOn)
            && previous.IsConnected
            && !device.IsConnected)
        {
            _batteryProgress?.Remove(device.BluetoothAddress);
            return;
        }

        if (previous.IsConnected && !device.IsConnected && TreasureTagAlertPolicy.AppliesToLostTag(profile.Kind))
        {
            _alerts?.HandleDisconnect(
                ConnectedDevice.Create(device.BluetoothAddress, displayName, isConnected: true, previous.BatteryPercent),
                device);
        }
        else if (AccessoryNotificationPolicy.ShouldShowDisconnectToast(previous.IsConnected, device.IsConnected, connectChoice))
        {
            _toasts.Show(displayName, displayName + " desconectado.", iconUri, launchArguments);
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
            _batteryProgress?.Remove(device.BluetoothAddress);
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
            if (_batteryProgress is null)
            {
                var body = AccessoryToastCopy.LowBatteryBody(displayName, percent);
                _toasts.Show(displayName, body, iconUri, launchArguments);
            }
            else
            {
                _batteryProgress.Show(device.BluetoothAddress, displayName, percent, iconUri, launchArguments);
            }
        }
        else if (batteryChoice == DeviceNotificationCatalog.ShowNotificationChoice
            && device.IsConnected
            && level != previousLevel
            && AccessoryNotificationPolicy.IsLowBattery(level))
        {
            _batteryProgress?.Update(device.BluetoothAddress, level.GetValueOrDefault());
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
}
