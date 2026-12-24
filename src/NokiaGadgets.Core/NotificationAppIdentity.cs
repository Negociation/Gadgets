namespace NokiaGadgets.Core;

public static class NotificationAppIdentity
{
    public static string? PackageFamilyName(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return null;
        }

        var trimmed = appId!.Trim();
        var separator = trimmed.IndexOf('!');
        if (separator <= 0)
        {
            return null;
        }

        return trimmed.Substring(0, separator);
    }

    public static bool HasPackageFamilyName(string? appId)
    {
        return !string.IsNullOrWhiteSpace(PackageFamilyName(appId));
    }
}
