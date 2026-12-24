namespace NokiaGadgets.Core;

public static class MonitorHeartbeat
{
    public const string FileName = "monitor-alive.txt";

    public static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(8);

    public static bool IsAlive(DateTime? stampedUtc, DateTime utcNow)
    {
        if (stampedUtc is null)
        {
            return false;
        }

        var stamp = stampedUtc.Value.Kind == DateTimeKind.Utc
            ? stampedUtc.Value
            : stampedUtc.Value.ToUniversalTime();
        var age = utcNow.ToUniversalTime() - stamp;
        return age >= TimeSpan.Zero && age <= StaleAfter;
    }
}
