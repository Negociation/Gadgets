namespace NokiaGadgets.Core;

public static class TreasureTagPlaySoundChrome
{
    public static readonly TimeSpan OverviewDuration = TimeSpan.FromSeconds(3);

    public static readonly TimeSpan FindLoopInterval = TimeSpan.FromSeconds(3);

    public const bool FindLoopsUntilStopped = true;

    public const byte PlayLevel = 1;

    public const byte StopLevel = 0;

    public const string Glyph = "\uEC4F";

    public const bool UpdatesTitleBeforeGattResponse = true;

    public static string ButtonTitleKey(bool isPlaying)
    {
        return isPlaying ? UiStringKeys.DevicePlayingSound : UiStringKeys.DevicePlaySound;
    }
}
