namespace NokiaGadgets.Core;

public static class DeviceNotificationSettingsCodec
{
    public static string Encode(IReadOnlyDictionary<string, string>? values)
    {
        if (values == null || values.Count == 0)
        {
            return string.Empty;
        }

        var lines = new List<string>();
        foreach (var pair in values.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null)
            {
                continue;
            }

            lines.Add(pair.Key + "=" + pair.Value);
        }

        return string.Join("\n", lines);
    }

    public static IReadOnlyDictionary<string, string> Decode(string? payload)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return values;
        }

        foreach (var rawLine in payload!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            values[line.Substring(0, separator)] = line.Substring(separator + 1);
        }

        return values;
    }
}
