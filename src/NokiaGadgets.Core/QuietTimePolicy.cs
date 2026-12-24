namespace NokiaGadgets.Core;

public static class QuietTimePolicy
{
    public const string EnabledOptionId = "quiet-time";
    public const string StartOptionId = "quiet-time-start";
    public const string EndOptionId = "quiet-time-end";
    public const string DefaultStart = "22:00";
    public const string DefaultEnd = "07:00";

    public static bool ShouldSilence(bool enabled, DateTime now, TimeSpan start, TimeSpan end)
    {
        return enabled && MyrskyNightMode.IsActive(now, start, end);
    }
}
