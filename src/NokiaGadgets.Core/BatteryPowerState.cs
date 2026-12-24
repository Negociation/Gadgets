namespace NokiaGadgets.Core;

public static class BatteryPowerState
{
    public const byte ChargingMask = 0x30;
    public const byte ChargingValue = 0x30;

    public static bool IsCharging(byte powerState)
    {
        return (powerState & ChargingMask) == ChargingValue;
    }
}
