namespace NokiaGadgets.Core;

public sealed class TileAppearance
{
    public const double ConnectedIconOpacity = 1.0;
    public const double DisconnectedIconOpacity = 0.4;

    public TileAppearance(TileTone tone, TileForeground foreground, bool showsBatterySlot, double iconOpacity)
    {
        Tone = tone;
        Foreground = foreground;
        ShowsBatterySlot = showsBatterySlot;
        IconOpacity = iconOpacity;
    }

    public TileTone Tone { get; }

    public TileForeground Foreground { get; }

    public bool ShowsBatterySlot { get; }

    public double IconOpacity { get; }

    public static TileAppearance For(bool isAddDevice, bool isConnected)
    {
        if (isAddDevice)
        {
            return new TileAppearance(TileTone.SettingsGray, TileForeground.Light, false, ConnectedIconOpacity);
        }

        if (isConnected)
        {
            return new TileAppearance(TileTone.Accent, TileForeground.Light, true, ConnectedIconOpacity);
        }

        return new TileAppearance(TileTone.SettingsGray, TileForeground.Muted, false, DisconnectedIconOpacity);
    }
}
