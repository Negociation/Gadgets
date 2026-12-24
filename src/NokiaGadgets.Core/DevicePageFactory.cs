using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DevicePageFactory
{
    public static DevicePageModel Create(
        string bluetoothAddress,
        string name,
        bool isConnected,
        int? batteryPercent = null,
        bool isCharging = false,
        TimeSpan? remainingTime = null,
        AudioLink audioLink = AudioLink.None,
        bool hasMicrophone = false)
    {
        var device = ConnectedDevice.Create(
            bluetoothAddress,
            name,
            isConnected,
            batteryPercent,
            isCharging,
            audioLink,
            hasMicrophone);
        var profile = NokiaAccessoryCatalog.Resolve(device);
        var displayName = string.IsNullOrWhiteSpace(name) ? profile.DisplayName : name;
        var connectedBattery = isConnected ? batteryPercent : null;
        var normalizedAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        return new DevicePageModel(
            normalizedAddress,
            displayName,
            profile.IconKey,
            isConnected,
            connectedBattery,
            DeviceOptionCatalog.For(profile.Kind, isConnected),
            isConnected && isCharging,
            DeviceExtraSectionCatalog.For(
                profile.Kind,
                isConnected,
                connectedBattery,
                isConnected && isCharging,
                remainingTime),
            DeviceNotificationCatalog.For(profile.Kind),
            NokiaNfcUriParser.SerialFromDeviceId(normalizedAddress));
    }
}
