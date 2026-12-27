using System.Globalization;
using System.Text;

namespace NokiaGadgets.Core;

public static class GenericGattBattery
{
    public const string UnavailableText = "N/A";
    private const int MaximumPercent = 100;

    public static int? Parse(byte[]? value)
    {
        if (value is null || value.Length == 0)
        {
            return null;
        }

        if (value.Length == 1)
        {
            return value[0] <= MaximumPercent ? value[0] : null;
        }

        var text = Encoding.UTF8.GetString(value).Trim('\0', ' ', '\r', '\n', '\t');
        if (text.EndsWith("%", StringComparison.Ordinal))
        {
            text = text.Substring(0, text.Length - 1);
        }

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var percent)
            && percent <= MaximumPercent)
        {
            return percent;
        }

        return null;
    }
}
