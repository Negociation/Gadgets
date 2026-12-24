namespace NokiaGadgets.Core;

public static class QuietZoneStoreCodec
{
    public static string Encode(IReadOnlyDictionary<string, IReadOnlyList<string>>? zonesByAddress)
    {
        if (zonesByAddress == null || zonesByAddress.Count == 0)
        {
            return string.Empty;
        }

        var lines = new List<string>();
        foreach (var pair in zonesByAddress.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                continue;
            }

            foreach (var ssid in QuietZoneNetworkList.Normalize(pair.Value))
            {
                lines.Add(pair.Key.Trim() + "\t" + ssid);
            }
        }

        return string.Join("\n", lines);
    }

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Decode(string? payload)
    {
        var zones = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var line in payload!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf('\t');
            if (separator <= 0 || separator == line.Length - 1)
            {
                continue;
            }

            var address = line.Substring(0, separator).Trim();
            var ssid = line.Substring(separator + 1).Trim();
            if (address.Length == 0 || ssid.Length == 0)
            {
                continue;
            }

            if (!zones.TryGetValue(address, out var ssids))
            {
                ssids = new List<string>();
                zones[address] = ssids;
            }

            if (!QuietZoneNetworkList.Contains(ssids, ssid))
            {
                ssids.Add(ssid);
            }
        }

        return zones.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<string>)pair.Value,
            StringComparer.OrdinalIgnoreCase);
    }
}
