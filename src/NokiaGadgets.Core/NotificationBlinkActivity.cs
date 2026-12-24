namespace NokiaGadgets.Core;

public static class NotificationBlinkActivity
{
    public static string Encode(bool active)
    {
        return active ? "1" : "0";
    }

    public static bool IsActive(string? payload)
    {
        return string.Equals((payload ?? string.Empty).Trim(), "1", StringComparison.Ordinal);
    }

    public static bool ShouldClearLatchedBlink(string? payload)
    {
        return !IsActive(payload);
    }
}
