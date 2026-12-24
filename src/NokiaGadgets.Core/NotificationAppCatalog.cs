namespace NokiaGadgets.Core;

public static class NotificationAppCatalog
{
    public const string OwnLogoUri = "ms-appx:///Assets/SmallLogo.png";

    public static bool UsesOwnLogo(string? appId)
    {
        return ChargerNotificationPolicy.IsOwnApp(appId);
    }

    public static string Encode(IReadOnlyDictionary<string, string>? apps)
    {
        if (apps == null || apps.Count == 0)
        {
            return string.Empty;
        }

        var lines = new List<string>();
        foreach (var pair in apps.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                continue;
            }

            lines.Add(pair.Key.Trim() + "=" + (pair.Value ?? string.Empty).Trim());
        }

        return string.Join("\n", lines);
    }

    public static IReadOnlyDictionary<string, string> Decode(string? payload)
    {
        var apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return apps;
        }

        foreach (var rawLine in payload!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            apps[line.Substring(0, separator).Trim()] = line.Substring(separator + 1).Trim();
        }

        return apps;
    }

    public static IReadOnlyDictionary<string, string> Remember(
        IReadOnlyDictionary<string, string>? current,
        string? appId,
        string? displayName)
    {
        var apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (current != null)
        {
            foreach (var pair in current)
            {
                apps[pair.Key] = pair.Value;
            }
        }

        if (string.IsNullOrWhiteSpace(appId))
        {
            return apps;
        }

        var id = appId!.Trim();
        var resolved = ResolveDisplayName(id, displayName);
        if (!apps.TryGetValue(id, out var existing) || string.IsNullOrWhiteSpace(existing) || existing == id)
        {
            apps[id] = resolved;
        }
        else if (!string.IsNullOrWhiteSpace(displayName) && displayName!.Trim() != id)
        {
            apps[id] = displayName.Trim();
        }

        return apps;
    }

    public static string ResolveDisplayName(string? appId, string? displayName)
    {
        if (!string.IsNullOrWhiteSpace(displayName) && displayName!.Trim() != appId)
        {
            return displayName.Trim();
        }

        return string.IsNullOrWhiteSpace(appId) ? string.Empty : appId!.Trim();
    }
}
