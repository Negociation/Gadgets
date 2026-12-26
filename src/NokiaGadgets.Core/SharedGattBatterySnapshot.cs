namespace NokiaGadgets.Core;

public sealed class SharedGattBatterySnapshot
{
    public static SharedGattBatterySnapshot Empty { get; } = new SharedGattBatterySnapshot(null, false);

    public SharedGattBatterySnapshot(int? percent, bool isCharging)
    {
        Percent = percent is >= 0 and <= 100 ? percent : null;
        IsCharging = isCharging;
    }

    public int? Percent { get; }

    public bool IsCharging { get; }
}
