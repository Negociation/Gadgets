namespace NokiaGadgets.Core;

public sealed class AccessoryMediaStatus
{
    public AccessoryMediaStatus(MediaLinkState audio, MediaLinkState microphone)
    {
        Audio = audio;
        Microphone = microphone;
    }

    public static AccessoryMediaStatus None { get; } = new(MediaLinkState.None, MediaLinkState.None);

    public MediaLinkState Audio { get; }

    public MediaLinkState Microphone { get; }

    public bool IsInUse =>
        Audio == MediaLinkState.ConnectedAndUsed || Microphone == MediaLinkState.ConnectedAndUsed;
}
