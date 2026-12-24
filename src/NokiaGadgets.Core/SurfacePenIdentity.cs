using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class SurfacePenIdentity
{
    public const string SerialSettingId = "surface-serial";
    public const string FirmwareSettingId = "surface-firmware";
    public const string SoftwareSettingId = "surface-software";

    private SurfacePenIdentity(
        string? serialNumber,
        string? firmwareVersion,
        string? softwareVersion)
    {
        SerialNumber = serialNumber;
        FirmwareVersion = firmwareVersion;
        SoftwareVersion = softwareVersion;
        ShowsSerial = !string.IsNullOrWhiteSpace(serialNumber);
        ShowsFirmware = !string.IsNullOrWhiteSpace(firmwareVersion);
        ShowsSoftware = !string.IsNullOrWhiteSpace(softwareVersion);
    }

    public string? SerialNumber { get; }

    public string? FirmwareVersion { get; }

    public string? SoftwareVersion { get; }

    public bool ShowsSerial { get; }

    public bool ShowsFirmware { get; }

    public bool ShowsSoftware { get; }

    public static SurfacePenIdentity FromReads(
        AccessoryKind kind,
        bool isConnected,
        string? serial,
        string? firmware,
        string? software,
        string? cachedSerial = null,
        string? cachedFirmware = null,
        string? cachedSoftware = null)
    {
        _ = isConnected;
        if (!SurfaceAccessoryCatalog.ReadsDeviceInformation(kind))
        {
            return new SurfacePenIdentity(null, null, null);
        }

        return new SurfacePenIdentity(
            FirstPresent(Normalize(serial), Normalize(cachedSerial)),
            FirstPresent(DecodeVersionOrText(firmware), DecodeVersionOrText(cachedFirmware)),
            FirstPresent(DecodeVersionOrText(software), DecodeVersionOrText(cachedSoftware)));
    }

    private static string? DecodeVersionOrText(string? value)
    {
        return GattStringDecoder.DecodeVersion(value) ?? Normalize(value);
    }

    private static string? FirstPresent(string? preferred, string? fallback)
    {
        return preferred ?? fallback;
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
