namespace NokiaGadgets.Core;

public static class TileLocationRotation
{
    public const double CycleSeconds = 12;

    public const double IdentityHoldSeconds = 6.4;

    public const double FadeSeconds = 0.6;

    public const double LocationHoldSeconds = 4.4;

    public static TileLocationFrame Resolve(
        string bluetoothAddress,
        double elapsedSeconds,
        bool hasLocation,
        bool usesList,
        bool isAddDevice,
        bool previewEnabled = true)
    {
        if (!previewEnabled || !hasLocation || usesList || isAddDevice)
        {
            return new TileLocationFrame(1, 0);
        }

        var phase = PositiveModulo(elapsedSeconds + ResolveStaggerSeconds(bluetoothAddress), CycleSeconds);
        var fadeOutStart = IdentityHoldSeconds;
        var locationHoldStart = IdentityHoldSeconds + FadeSeconds;
        var fadeInStart = locationHoldStart + LocationHoldSeconds;

        if (phase < fadeOutStart)
        {
            return new TileLocationFrame(1, 0);
        }

        if (phase < locationHoldStart)
        {
            var progress = (phase - fadeOutStart) / FadeSeconds;
            return new TileLocationFrame(1 - progress, progress);
        }

        if (phase < fadeInStart)
        {
            return new TileLocationFrame(0, 1);
        }

        var fadeBack = (phase - fadeInStart) / FadeSeconds;
        return new TileLocationFrame(fadeBack, 1 - fadeBack);
    }

    public static double ResolveStaggerSeconds(string bluetoothAddress)
    {
        if (string.IsNullOrWhiteSpace(bluetoothAddress))
        {
            return 0;
        }

        unchecked
        {
            var hash = 17;
            foreach (var character in bluetoothAddress.Trim().ToUpperInvariant())
            {
                hash = (hash * 31) + character;
            }

            var bucket = Math.Abs(hash % 1000);
            return CycleSeconds * bucket / 1000d;
        }
    }

    private static double PositiveModulo(double value, double modulus)
    {
        var remainder = value % modulus;
        return remainder < 0 ? remainder + modulus : remainder;
    }
}
