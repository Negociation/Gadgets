namespace NokiaGadgets.Core;

public interface ITreasureTagAlertClock
{
    DateTimeOffset UtcNow { get; }

    DateTime LocalNow { get; }
}

public sealed class SystemTreasureTagAlertClock : ITreasureTagAlertClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateTime LocalNow => DateTime.Now;
}
