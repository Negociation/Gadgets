using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class DeviceListingDetails
{
    private DeviceListingDetails(
        string displayName,
        string hardwareName,
        string address,
        bool isConnected,
        int? batteryPercent,
        string? lastLocation,
        string? serialNumber,
        string? firmwareVersion,
        string? softwareVersion,
        bool showsAddress)
    {
        DisplayName = displayName;
        HardwareName = hardwareName;
        Address = address;
        IsConnected = isConnected;
        BatteryPercent = batteryPercent;
        LastLocation = lastLocation;
        SerialNumber = serialNumber;
        FirmwareVersion = firmwareVersion;
        SoftwareVersion = softwareVersion;
        ShowsHardwareName = !string.IsNullOrWhiteSpace(hardwareName)
            && !string.Equals(hardwareName, displayName, StringComparison.Ordinal);
        ShowsAddress = showsAddress;
        ShowsBattery = isConnected && batteryPercent is >= 0 and <= 100;
        ShowsLastLocation = !string.IsNullOrWhiteSpace(lastLocation);
        ShowsSerial = !string.IsNullOrWhiteSpace(serialNumber);
        ShowsFirmware = !string.IsNullOrWhiteSpace(firmwareVersion);
        ShowsSoftware = !string.IsNullOrWhiteSpace(softwareVersion);
    }

    public string DisplayName { get; }

    public string HardwareName { get; }

    public string Address { get; }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }

    public string? LastLocation { get; }

    public string? SerialNumber { get; }

    public string? FirmwareVersion { get; }

    public string? SoftwareVersion { get; }

    public bool ShowsHardwareName { get; }

    public bool ShowsAddress { get; }

    public bool ShowsBattery { get; }

    public bool ShowsLastLocation { get; }

    public bool ShowsSerial { get; }

    public bool ShowsFirmware { get; }

    public bool ShowsSoftware { get; }

    public static DeviceListingDetails From(
        string displayName,
        string hardwareName,
        string bluetoothAddress,
        bool isConnected,
        int? batteryPercent,
        string? lastLocation,
        string? storedSerial,
        string? storedFirmware,
        string? storedSoftware)
    {
        var address = bluetoothAddress ?? string.Empty;
        var serial = NokiaNfcUriParser.SerialFromDeviceId(address);
        if (string.IsNullOrWhiteSpace(serial))
        {
            serial = string.IsNullOrWhiteSpace(storedSerial) ? null : storedSerial!.Trim();
        }

        return new DeviceListingDetails(
            displayName ?? string.Empty,
            hardwareName ?? string.Empty,
            address,
            isConnected,
            batteryPercent,
            string.IsNullOrWhiteSpace(lastLocation) ? null : lastLocation!.Trim(),
            serial,
            string.IsNullOrWhiteSpace(storedFirmware) ? null : storedFirmware!.Trim(),
            string.IsNullOrWhiteSpace(storedSoftware) ? null : storedSoftware!.Trim(),
            ConnectedDevice.IsBluetoothAddress(address));
    }
}
