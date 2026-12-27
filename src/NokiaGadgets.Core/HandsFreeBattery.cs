using System.Globalization;
using System.Text.RegularExpressions;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class HandsFreeBattery
{
    public const string PropertyKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    public const string BatteryLifeProperty = "System.Devices.BatteryLife";
    public const string ContainerIdProperty = "System.Devices.ContainerId";
    public const string DeviceInstanceIdProperty = "System.Devices.DeviceInstanceId";

    public const string SystemClassSelector =
        "System.Devices.ClassGuid:=\"{4D36E97D-E325-11CE-BFC1-08002BE10318}\"";
    public const string BluetoothClassSelector =
        "System.Devices.ClassGuid:=\"{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}\"";

    // Windows 10 Mobile exposes the Hands-Free unit without a device class.
    public static IReadOnlyList<string> InterfaceSelectors { get; } = new[]
    {
        InterfaceSelector("0000111e-0000-1000-8000-00805f9b34fb"),
        InterfaceSelector("b142fc3e-fa4e-460b-8abc-072b628b3c70"),
        InterfaceSelector("00f40965-e89d-4487-9890-87c3abb211f4"),
        InterfaceSelector("0000110b-0000-1000-8000-00805f9b34fb")
    };

    private const string HandsFreeToken = "0000111E";
    private const int AddressHexLength = 12;

    private static readonly Regex[] BatteryAddressPatterns =
    {
        Pattern(@"BTH(?:ENUM|LE|LEDEVICE)[\\#]DEV_([0-9A-F]{12})(?![0-9A-F])"),
        Pattern(@"BTHENUM[\\#]\{[0-9A-F-]{36}\}[^\\#]*[\\#][^\\#]*&([0-9A-F]{12})_C[0-9A-F]*"),
        Pattern(@"BTHLEDEVICE[\\#].*?_([0-9A-F]{12})[\\#]"),
        Pattern(@"^Bluetooth(?:LE)?#Bluetooth(?:LE)?[0-9A-F:]{17}-([0-9A-F]{2}(?::[0-9A-F]{2}){5})$")
    };

    public static string? TryBatteryAddressFromDeviceId(string? deviceId)
    {
        if (deviceId is null || string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        var handsFree = TryAddressFromDeviceId(deviceId);
        if (handsFree != null)
        {
            return handsFree;
        }

        foreach (var pattern in BatteryAddressPatterns)
        {
            var match = pattern.Match(deviceId);
            if (match.Success)
            {
                return ConnectedDevice.NormalizeAddress(match.Groups[1].Value);
            }
        }

        return null;
    }

    private static Regex Pattern(string expression)
    {
        return new Regex(expression, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string InterfaceSelector(string guid)
    {
        return "System.Devices.InterfaceClassGuid:=\"{" + guid + "}\"";
    }

    public static int? TryReadPercent(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is byte[] bytes)
        {
            return bytes.Length == 1 && bytes[0] <= 100 ? bytes[0] : null;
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
