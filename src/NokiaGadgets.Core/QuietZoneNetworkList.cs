namespace NokiaGadgets.Core;

public static class QuietZoneNetworkList
{
    public static string Encode(IEnumerable<string>? ssids)
    {
        return string.Join("\n", Normalize(ssids));
    }

    public static IReadOnlyList<string> Decode(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Array.Empty<string>();
        }

        return Normalize(payload!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool Contains(IReadOnlyList<string>? markedSsids, string? ssid)
    {
        if (markedSsids == null || string.IsNullOrWhiteSpace(ssid))
        {
            return false;
        }

        foreach (var marked in markedSsids)
        {
            if (string.Equals(marked, ssid!.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static IReadOnlyList<string> Normalize(IEnumerable<string>? ssids)
    {
        if (ssids == null)
        {
            return Array.Empty<string>();
        }

        var unique = new List<string>();
        foreach (var ssid in ssids)
        {
            if (string.IsNullOrWhiteSpace(ssid))
            {
                continue;
            }

            var trimmed = ssid.Trim();
            if (Contains(unique, trimmed))
            {
                continue;
            }

            unique.Add(trimmed);
        }

        return unique;
    }
}
