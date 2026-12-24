namespace NokiaGadgets.Core;

public sealed class JblDeviceInfo
{
    public JblDeviceInfo(
        string? name,
        ushort? productId,
        int? batteryPercent,
        bool isCharging,
        string? serial,
        string? firmware)
    {
        Name = name;
        ProductId = productId;
        BatteryPercent = batteryPercent;
        IsCharging = isCharging;
        Serial = serial;
        Firmware = firmware;
    }

    public string? Name { get; }

    public ushort? ProductId { get; }

    public int? BatteryPercent { get; }

    public bool IsCharging { get; }

    public string? Serial { get; }

    public string? Firmware { get; }
}
