namespace NokiaGadgets.Core;

public static class DeviceHeroLayout
{
    public const double CompactBreakpoint = 500;

    public const double WideBreakpoint = 800;

    public const double CurrentIconSize = 128;

    public const double WideIconSize = 152;

    public const double W820BtIconSize = 144;

    public const double W820BtWideIconSize = 168;

    public const double ChargerCompactWidth = 220;

    public const double ChargerWideWidth = 272;

    public const double ChargerAspectWidth = 437;

    public const double ChargerAspectHeight = 137;

    public const double GenericAudioCompactHeight = 168;

    public const double GenericAudioWideHeight = 200;

    public const double GenericAudioAspectWidth = 1080;

    public const double GenericAudioAspectHeight = 468;

    public const double GenericBluetoothIconSize = 200;

    public const double GenericBluetoothWideIconSize = 232;

    public const double HorizontalHeroMargin = 48;

    public const double PageTopPadding = 56;

    public const double CompactBarTopOffset = 0;

    public const double OptionsTopMargin = 40;

    public static double ResolveIconSize(double windowWidth)
    {
        if (windowWidth >= WideBreakpoint)
        {
            return WideIconSize;
        }

        return CurrentIconSize;
    }

    public static HeroIconSize ResolveHeroSize(string? iconKey, double windowWidth)
    {
        var square = ResolveIconSize(windowWidth);
        if (string.Equals(iconKey, "w820bt", StringComparison.OrdinalIgnoreCase))
        {
            var w820bt = windowWidth >= WideBreakpoint ? W820BtWideIconSize : W820BtIconSize;
            return new HeroIconSize(w820bt, w820bt);
        }

        if (string.Equals(iconKey, "treasure-tag", StringComparison.OrdinalIgnoreCase))
        {
            return NativeAspect(square, 253, 300);
        }

        if (string.Equals(iconKey, "valora", StringComparison.OrdinalIgnoreCase))
        {
            return NativeAspect(square, 236, 277);
        }

        if (UsesGenericBluetoothHero(iconKey))
        {
            var genericBluetooth = windowWidth >= WideBreakpoint
                ? GenericBluetoothWideIconSize
                : GenericBluetoothIconSize;
            return new HeroIconSize(genericBluetooth, genericBluetooth);
        }

        if (IsGenericAudio(iconKey))
        {
            var preferredHeight = windowWidth >= WideBreakpoint ? GenericAudioWideHeight : GenericAudioCompactHeight;
            var preferredWidth = Math.Round(preferredHeight * GenericAudioAspectWidth / GenericAudioAspectHeight);
            var maxWidth = Math.Max(CurrentIconSize, windowWidth - HorizontalHeroMargin);
            var width = Math.Min(preferredWidth, maxWidth);
            var height = Math.Round(width * GenericAudioAspectHeight / GenericAudioAspectWidth);
            return new HeroIconSize(width, height);
        }

        if (!string.Equals(iconKey, "myrsky", StringComparison.OrdinalIgnoreCase))
        {
            return new HeroIconSize(square, square);
        }

        var chargerWidth = windowWidth >= WideBreakpoint ? ChargerWideWidth : ChargerCompactWidth;
        var chargerMaxWidth = Math.Max(CurrentIconSize, windowWidth - HorizontalHeroMargin);
        var fittedChargerWidth = Math.Min(chargerWidth, chargerMaxWidth);
        var chargerHeight = Math.Round(fittedChargerWidth * ChargerAspectHeight / ChargerAspectWidth);
        return new HeroIconSize(fittedChargerWidth, chargerHeight);
    }

    private static bool UsesGenericBluetoothHero(string? iconKey)
    {
        if (string.IsNullOrWhiteSpace(iconKey)
            || string.Equals(iconKey, "add-device", StringComparison.OrdinalIgnoreCase)
            || IsGenericAudio(iconKey))
        {
            return false;
        }

        return string.Equals(iconKey, "generic-bluetooth", StringComparison.OrdinalIgnoreCase)
            || !ListingTileIcon.HasDeviceArt(iconKey!);
    }

    private static bool IsGenericAudio(string? iconKey)
    {
        return string.Equals(iconKey, "generic-audio", StringComparison.OrdinalIgnoreCase)
            || string.Equals(iconKey, "generic-audio-mic", StringComparison.OrdinalIgnoreCase)
            || string.Equals(iconKey, "generic-audio-bt", StringComparison.OrdinalIgnoreCase)
            || string.Equals(iconKey, "generic-audio-bt-mic", StringComparison.OrdinalIgnoreCase);
    }

    private static HeroIconSize NativeAspect(double height, double pixelWidth, double pixelHeight)
    {
        var width = Math.Round(height * pixelWidth / pixelHeight);
        return new HeroIconSize(width, height);
    }
}
