namespace NokiaGadgets.Core;

public sealed class DevicePageMediaState
{
    private DevicePageMediaState(bool isReady, AccessoryMediaStatus status)
    {
        IsReady = isReady;
        Status = status;
    }

    public bool IsReady { get; }

    public AccessoryMediaStatus Status { get; }

    public bool ShowsProgress => !IsReady;

    public bool ShowsHeroDetails => IsReady;

    public bool ShowsAudio => IsReady && MediaLinkVisual.IsVisible(Status.Audio);

    public bool ShowsMicrophone => IsReady && MediaLinkVisual.IsVisible(Status.Microphone);

    public bool ShowsInUse => IsReady && Status.IsInUse;

    public double AudioOpacity => MediaLinkVisual.Opacity(Status.Audio);

    public double MicrophoneOpacity => MediaLinkVisual.Opacity(Status.Microphone);

    public static DevicePageMediaState Pending()
    {
        return new DevicePageMediaState(false, AccessoryMediaStatus.None);
    }

    public static DevicePageMediaState Ready(AccessoryMediaStatus status)
    {
        return new DevicePageMediaState(true, status ?? AccessoryMediaStatus.None);
    }
}
