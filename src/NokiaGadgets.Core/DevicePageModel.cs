namespace NokiaGadgets.Core;

public sealed class DevicePageModel
{
    public DevicePageModel(
        string bluetoothAddress,
        string displayName,
        string iconKey,
        bool isConnected,
        int? batteryPercent,
        IReadOnlyList<DeviceOption> options,
        bool isCharging = false,
        IReadOnlyList<DeviceExtraSection>? extraSections = null,
        IReadOnlyList<DeviceNotificationOption>? notificationOptions = null,
        string? serialNumber = null,
        string? firmwareVersion = null,
        string? softwareVersion = null)
    {
        BluetoothAddress = bluetoothAddress;
        DisplayName = displayName;
        IconKey = iconKey;
        IsConnected = isConnected;
        BatteryPercent = batteryPercent;
        IsCharging = isConnected && isCharging;
        Options = options;
        ExtraSections = extraSections ?? Array.Empty<DeviceExtraSection>();
        NotificationOptions = notificationOptions ?? Array.Empty<DeviceNotificationOption>();
        SerialNumber = serialNumber;
        FirmwareVersion = firmwareVersion;
        SoftwareVersion = softwareVersion;
        ShowsConnectionStatus = isConnected;
        ShowsBattery = BatteryBadge.For(isConnected, batteryPercent, IsCharging).IsVisible;
    }

    public string BluetoothAddress { get; }

    public string DisplayName { get; }

    public string IconKey { get; }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }

    public bool IsCharging { get; }

    public bool ShowsConnectionStatus { get; }

    public bool ShowsBattery { get; }

    public IReadOnlyList<DeviceOption> Options { get; }

    public IReadOnlyList<DeviceExtraSection> ExtraSections { get; }

    public IReadOnlyList<DeviceNotificationOption> NotificationOptions { get; }

    public string? SerialNumber { get; }

    public string? FirmwareVersion { get; }

    public string? SoftwareVersion { get; }
}
