namespace NokiaGadgets.Core;

public readonly struct AccessoryDeviceSnapshot
{
    public AccessoryDeviceSnapshot(bool isConnected, int? batteryPercent)
    {
        IsConnected = isConnected;
        BatteryPercent = batteryPercent;
    }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }
}
