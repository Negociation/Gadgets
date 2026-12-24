namespace NokiaGadgets.Core;

public static class NotificationExclusionList
{
    public static string Encode(IEnumerable<string>? appIds)
    {
        if (appIds == null)
        {
            return string.Empty;
        }

        return string.Join(
            "\n",
            appIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<string> Decode(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Array.Empty<string>();
        }

        return payload!
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool Contains(IReadOnlyList<string>? excludedAppIds, string? appId)
    {
        if (excludedAppIds == null || string.IsNullOrWhiteSpace(appId))
        {
            return false;
        }

        return excludedAppIds.Any(id => string.Equals(id, appId!.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
