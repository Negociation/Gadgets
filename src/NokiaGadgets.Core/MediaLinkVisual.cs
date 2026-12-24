namespace NokiaGadgets.Core;

public static class MediaLinkVisual
{
    public const double AvailableOpacity = 0.8;
    public const double ConnectedOpacity = 1.0;

    public static bool IsVisible(MediaLinkState state)
    {
        return state != MediaLinkState.None;
    }

    public static double Opacity(MediaLinkState state)
    {
        return state == MediaLinkState.Available ? AvailableOpacity : ConnectedOpacity;
    }
}
