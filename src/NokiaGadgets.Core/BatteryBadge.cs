using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class BatteryBadge
{
    public BatteryBadge(bool isVisible, string text, string glyph)
    {
        IsVisible = isVisible;
        Text = text;
        Glyph = glyph;
    }

    public bool IsVisible { get; }

    public string Text { get; }

    public string Glyph { get; }

    public static BatteryBadge For(bool isConnected, int? batteryPercent, bool isCharging = false)
    {
        if (!isConnected || batteryPercent is null)
        {
            return new BatteryBadge(false, string.Empty, string.Empty);
        }

        return new BatteryBadge(true, batteryPercent.Value + "%", GlyphFor(batteryPercent.Value, isCharging));
    }

    public static BatteryBadge ForDevice(ConnectedDevice device)
    {
        return ForDevice(device, NokiaAccessoryCatalog.Resolve(device));
    }

    public static BatteryBadge ForDevice(ConnectedDevice device, AccessoryProfile profile)
    {
        if (!device.IsConnected || !AccessoryGattBatteryPolicy.UsesGenericBattery(device.BluetoothAddress, profile))
        {
            return For(device.IsConnected, device.BatteryPercent, device.IsCharging);
        }

        if (device.BatteryPercent is >= 0 and <= 100)
        {
            return For(true, device.BatteryPercent, device.IsCharging);
        }

        return new BatteryBadge(true, GenericGattBattery.UnavailableText, "\uE996");
    }

    public static string GlyphFor(int batteryPercent, bool isCharging = false)
    {
        var clamped = batteryPercent < 0 ? 0 : batteryPercent > 100 ? 100 : batteryPercent;
        if (isCharging)
        {
            if (clamped == 100)
            {
                return "\uEA93";
            }

            if (clamped >= 90)
            {
                return "\uE83E";
            }

            return ((char)(0xE85A + (clamped / 10))).ToString();
        }

        if (clamped == 100)
        {
            return "\uE83F";
        }

        return ((char)(0xE850 + (clamped / 10))).ToString();
    }
}
