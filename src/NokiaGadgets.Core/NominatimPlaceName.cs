namespace NokiaGadgets.Core;

public static class NominatimPlaceName
{
    public static string FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return string.Empty;
        }

        var road = ReadString(json, "road")?.Trim();
        var city = (ReadString(json, "city")
            ?? ReadString(json, "town")
            ?? ReadString(json, "village")
            ?? ReadString(json, "municipality")
            ?? ReadString(json, "suburb"))?.Trim();
        if (!string.IsNullOrWhiteSpace(road) && !string.IsNullOrWhiteSpace(city))
        {
            return road + ", " + city;
        }

        if (!string.IsNullOrWhiteSpace(road))
        {
            return road!;
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            return city!;
        }

        return (ReadString(json, "display_name") ?? string.Empty).Trim();
    }

    private static string? ReadString(string json, string propertyName)
    {
        var key = "\"" + propertyName + "\"";
        var index = json.IndexOf(key, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        var colon = json.IndexOf(':', index + key.Length);
        if (colon < 0)
        {
            return null;
        }

        var start = json.IndexOf('"', colon + 1);
        if (start < 0)
        {
            return null;
        }

        var end = start + 1;
        while (end < json.Length)
        {
            if (json[end] == '"' && json[end - 1] != '\\')
            {
                break;
            }

            end++;
        }

        if (end >= json.Length)
        {
            return null;
        }

        return json.Substring(start + 1, end - start - 1)
            .Replace("\\\"", "\"")
            .Replace("\\\\", "\\");
    }
}
