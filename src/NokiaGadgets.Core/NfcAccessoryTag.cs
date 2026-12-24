using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class NfcAccessoryTag
{
    public NfcAccessoryTag(string productCode, string serialNumber, AccessoryKind kind, string deviceName)
    {
        ProductCode = productCode;
        SerialNumber = serialNumber;
        Kind = kind;
        DeviceName = deviceName;
        DeviceId = NokiaNfcUriParser.DeviceIdFor(serialNumber);
    }

    public string ProductCode { get; }

    public string SerialNumber { get; }

    public AccessoryKind Kind { get; }

    public string DeviceName { get; }

    public string DeviceId { get; }
}
