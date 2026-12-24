using System.Globalization;
using System.Text;

namespace NokiaGadgets.Core;

public static class GattStringDecoder
{
    public static string? Decode(byte[]? payload)
    {
        if (payload is null || payload.Length == 0)
        {
            return null;
        }

        var text = Encoding.UTF8.GetString(payload).Trim('\0', ' ', '\r', '\n', '\t');
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    public static string? DecodeVersion(string? raw)
    {
        var text = string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
        if (text is null)
        {
            return null;
        }

        return Version.TryParse(text, out _) ? text : null;
    }
}
