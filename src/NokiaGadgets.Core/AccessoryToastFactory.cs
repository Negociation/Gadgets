using System.Globalization;

namespace NokiaGadgets.Core;

public static class AccessoryToastFactory
{
    public static string Xml(
        string title,
        string body,
        string iconUri,
        string? launchArguments = null,
        bool silent = false,
        string? audioUri = null)
    {
        var launch = string.IsNullOrWhiteSpace(launchArguments)
            ? string.Empty
            : " launch=\"" + Escape(launchArguments) + "\"";
        var image = string.IsNullOrWhiteSpace(iconUri)
            ? string.Empty
            : "<image placement=\"appLogoOverride\" src=\"" + Escape(iconUri) + "\"/>";
        var audio = ToastAudioXml(silent, audioUri);

        return "<toast" + launch + "><visual><binding template=\"ToastGeneric\">" +
               "<text>" + Escape(title) + "</text>" +
               "<text>" + Escape(body) + "</text>" +
               image +
               "</binding></visual>" + audio + "</toast>";
    }

    // Windows drops progress bars from toasts outside the desktop family.
    public static bool SupportsBatteryProgress(string? deviceFamily)
    {
        return string.Equals(deviceFamily, "Windows.Desktop", StringComparison.OrdinalIgnoreCase);
    }

    public static string BatteryProgressXml(
        string title,
        string progressTitle,
        string status,
        string iconUri,
        string launchArguments)
    {
        return "<toast launch=\"" + Escape(launchArguments) + "\"><visual><binding template=\"ToastGeneric\">" +
               "<text>" + Escape(title) + "</text>" +
               "<image placement=\"appLogoOverride\" src=\"" + Escape(iconUri) + "\"/>" +
               "<progress title=\"" + Escape(progressTitle) + "\" value=\"{value}\"" +
               " valueStringOverride=\"{percent}\" status=\"" + Escape(status) + "\"/>" +
               "</binding></visual></toast>";
    }

    public static IReadOnlyDictionary<string, string> BatteryProgressValues(int percent)
    {
        var level = Math.Max(0, Math.Min(100, percent));
        return new Dictionary<string, string>
        {
            ["value"] = (level / 100d).ToString(CultureInfo.InvariantCulture),
            ["percent"] = level + "%"
        };
    }

    public static string LaunchArguments(string bluetoothAddress)
    {
        return "device=" + bluetoothAddress;
    }

    private static string Escape(string? value)
    {
        return (value ?? string.Empty)
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    private static string ToastAudioXml(bool silent, string? audioUri)
    {
        if (!string.IsNullOrWhiteSpace(audioUri))
        {
            return "<audio src=\"" + Escape(audioUri) + "\"/>";
        }

        return silent ? "<audio silent=\"true\"/>" : string.Empty;
    }
}
