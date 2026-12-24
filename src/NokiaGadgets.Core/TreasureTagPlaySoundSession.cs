namespace NokiaGadgets.Core;

public enum TreasureTagPlaySoundSurface
{
    Overview,
    Find
}

public enum TreasureTagPlaySoundCommandKind
{
    None,
    StartOverview,
    StartFindLoop,
    RepeatFindLoop,
    Stop
}

public readonly struct TreasureTagPlaySoundCommand
{
    public TreasureTagPlaySoundCommand(
        TreasureTagPlaySoundCommandKind kind,
        byte? writeLevel,
        TimeSpan? timerInterval)
    {
        Kind = kind;
        WriteLevel = writeLevel;
        TimerInterval = timerInterval;
    }

    public TreasureTagPlaySoundCommandKind Kind { get; }

    public byte? WriteLevel { get; }

    public TimeSpan? TimerInterval { get; }

    public static TreasureTagPlaySoundCommand None { get; } = new(
        TreasureTagPlaySoundCommandKind.None,
        null,
        null);

    public static TreasureTagPlaySoundCommand StartOverview { get; } = new(
        TreasureTagPlaySoundCommandKind.StartOverview,
        TreasureTagPlaySoundChrome.PlayLevel,
        TreasureTagPlaySoundChrome.OverviewDuration);

    public static TreasureTagPlaySoundCommand StartFindLoop { get; } = new(
        TreasureTagPlaySoundCommandKind.StartFindLoop,
        TreasureTagPlaySoundChrome.PlayLevel,
        TreasureTagPlaySoundChrome.FindLoopInterval);

    public static TreasureTagPlaySoundCommand RepeatFindLoop { get; } = new(
        TreasureTagPlaySoundCommandKind.RepeatFindLoop,
        TreasureTagPlaySoundChrome.PlayLevel,
        TreasureTagPlaySoundChrome.FindLoopInterval);

    public static TreasureTagPlaySoundCommand Stop { get; } = new(
        TreasureTagPlaySoundCommandKind.Stop,
        TreasureTagPlaySoundChrome.StopLevel,
        null);
}

public sealed class TreasureTagPlaySoundSession
{
    private TreasureTagPlaySoundSurface? _surface;

    public bool IsPlaying => _surface.HasValue;

    public TreasureTagPlaySoundSurface? Surface => _surface;

    public TreasureTagPlaySoundCommand Request(TreasureTagPlaySoundSurface surface)
    {
        if (_surface.HasValue)
        {
            _surface = null;
            return TreasureTagPlaySoundCommand.Stop;
        }

        _surface = surface;
        return surface == TreasureTagPlaySoundSurface.Find
            ? TreasureTagPlaySoundCommand.StartFindLoop
            : TreasureTagPlaySoundCommand.StartOverview;
    }

    public TreasureTagPlaySoundCommand OnOverviewTimeout()
    {
        if (_surface != TreasureTagPlaySoundSurface.Overview)
        {
            return TreasureTagPlaySoundCommand.None;
        }

        _surface = null;
        return TreasureTagPlaySoundCommand.Stop;
    }

    public TreasureTagPlaySoundCommand OnFindLoopTick()
    {
        if (_surface != TreasureTagPlaySoundSurface.Find)
        {
            return TreasureTagPlaySoundCommand.None;
        }

        return TreasureTagPlaySoundCommand.RepeatFindLoop;
    }

    public TreasureTagPlaySoundCommand StopIfPlaying()
    {
        if (!_surface.HasValue)
        {
            return TreasureTagPlaySoundCommand.None;
        }

        _surface = null;
        return TreasureTagPlaySoundCommand.Stop;
    }
}
