using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class NokiaNfcUriParser
{
    public const string Scheme = "nokia-accessories";
    public const string FakeDt910Serial = "000000000910";
    public const string FakeDt910Uri = "nokia-accessories:s?p=dt910;sn=000000000910";
    public const string DeviceIdPrefix = "NFC:";

    public static NfcAccessoryTag? Parse(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return null;
        }

        var value = uri!.Trim();
        var schemeSeparator = value.IndexOf(':');
        if (schemeSeparator <= 0)
        {
            return null;
        }

        var scheme = value.Substring(0, schemeSeparator);
        if (!IsNokiaScheme(scheme))
        {
            return null;
        }

        var payload = value.Substring(schemeSeparator + 1);
        var queryStart = payload.IndexOf('?');
        var query = queryStart >= 0 ? payload.Substring(queryStart + 1) : payload;
        var product = ReadField(query, "p");
        var serial = ReadField(query, "sn");
        if (string.IsNullOrWhiteSpace(product) || string.IsNullOrWhiteSpace(serial))
        {
            return null;
        }

        var kind = KindFromProduct(product!);
        if (kind == AccessoryKind.Unknown)
        {
            return null;
        }

        var profile = NokiaAccessoryCatalog.All.First(item => item.Kind == kind);
        return new NfcAccessoryTag(product!.Trim().ToLowerInvariant(), serial!.Trim(), kind, profile.DisplayName);
    }

    public static string DeviceIdFor(string serialNumber)
    {
        return DeviceIdPrefix + serialNumber.Trim();
    }

    public static bool IsNfcDeviceId(string? deviceId)
    {
        return !string.IsNullOrWhiteSpace(deviceId)
            && deviceId!.StartsWith(DeviceIdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public static string? SerialFromDeviceId(string? deviceId)
    {
        if (!IsNfcDeviceId(deviceId))
        {
            return null;
        }

        return deviceId!.Substring(DeviceIdPrefix.Length);
    }

    private static bool IsNokiaScheme(string scheme)
    {
        return scheme.Equals(Scheme, StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("nokia-acessories", StringComparison.OrdinalIgnoreCase);
    }

    private static AccessoryKind KindFromProduct(string product)
    {
        switch (product.Trim().ToLowerInvariant())
        {
            case "dt910":
                return AccessoryKind.Dt910;
            case "cr200":
                return AccessoryKind.Cr200;
            default:
                return AccessoryKind.Unknown;
        }
    }

    private static string? ReadField(string query, string key)
    {
        var parts = query.Split(new[] { ';', '&' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var separator = part.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var name = part.Substring(0, separator).Trim();
            if (name.Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(part.Substring(separator + 1).Trim());
            }
        }

        return null;
    }
}
