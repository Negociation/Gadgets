namespace NokiaGadgets.Core;

public static class ChargerBlinkPulse
{
    public const byte Start = 1;
    public const byte Clear = 0;

    public static IReadOnlyList<byte> ForLedToggle(bool enabled)
    {
        _ = enabled;
        return new[] { Clear };
    }

    public static IReadOnlyList<byte> ForNotification()
    {
        return new[] { Start };
    }
}
