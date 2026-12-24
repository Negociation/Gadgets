namespace NokiaGadgets.Core;

public static class DeviceLaunchParser
{
    public static string? TryGetAddress(string? arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments))
        {
            return null;
        }

        var value = arguments.Trim();
        const string prefix = "device=";
        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var address = value.Substring(prefix.Length).Trim();
        return string.IsNullOrWhiteSpace(address) ? null : address;
    }
}
