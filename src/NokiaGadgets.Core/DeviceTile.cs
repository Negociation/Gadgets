using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class DeviceTile
{
    public DeviceTile(
        string bluetoothAddress,
        string displayName,
        string hardwareName,
        string iconKey,
        AccessoryKind kind,
        AccessoryTransport transport,
        bool isConnected,
        int? batteryPercent,
        bool isCharging = false)
    {
        BluetoothAddress = bluetoothAddress;
        DisplayName = displayName;
        HardwareName = hardwareName;
        IconKey = iconKey;
        Kind = kind;
        Transport = transport;
        IsConnected = isConnected;
        BatteryPercent = isConnected ? batteryPercent : null;
        IsCharging = isConnected && isCharging;
    }

    public string BluetoothAddress { get; }

    public string DisplayName { get; }

    public string HardwareName { get; }

    public string IconKey { get; }

    public AccessoryKind Kind { get; }

    public AccessoryTransport Transport { get; }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }

    public bool IsCharging { get; }
}
