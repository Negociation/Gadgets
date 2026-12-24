using System.Globalization;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class HandsFreeBattery
{
    public const string PropertyKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";

    private const string HandsFreeToken = "0000111E";
    private const int AddressHexLength = 12;

    public static int? TryReadPercent(object? value)
    {
        if (value is null)
        {
            return null;
        }

        int percent;
        switch (value)
        {
            case byte number:
                percent = number;
                break;
            case sbyte number:
                percent = number;
                break;
            case short number:
                percent = number;
                break;
            case ushort number:
                percent = number;
                break;
            case int number:
                percent = number;
                break;
            case uint number when number <= int.MaxValue:
                percent = (int)number;
                break;
            case long number when number >= int.MinValue && number <= int.MaxValue:
                percent = (int)number;
                break;
            case string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed):
                percent = parsed;
                break;
            default:
                try
                {
                    percent = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    return null;
                }

                break;
        }

        return percent is >= 0 and <= 100 ? percent : null;
    }

    public static string? TryAddressFromDeviceId(string? deviceId)
    {
        if (deviceId is null || string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        if (deviceId.IndexOf(HandsFreeToken, StringComparison.OrdinalIgnoreCase) < 0)
        {
            return null;
        }

        var marker = deviceId.LastIndexOf("_C", StringComparison.OrdinalIgnoreCase);
        if (marker < AddressHexLength)
        {
            return null;
        }

        var candidate = deviceId.Substring(marker - AddressHexLength, AddressHexLength);
        return IsHex(candidate) ? ConnectedDevice.NormalizeAddress(candidate) : null;
    }

    private static bool IsHex(string value)
    {
        foreach (var character in value)
        {
            var isDigit = character >= '0' && character <= '9';
            var isUpper = character >= 'A' && character <= 'F';
            var isLower = character >= 'a' && character <= 'f';
            if (!isDigit && !isUpper && !isLower)
            {
                return false;
            }
        }

        return true;
    }
}
