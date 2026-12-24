namespace NokiaGadgets.Domain;

public sealed class NfcAccessory
{
    public NfcAccessory(string serialNumber, string productCode, string deviceName, AccessoryKind kind)
    {
        SerialNumber = serialNumber ?? throw new ArgumentNullException(nameof(serialNumber));
        ProductCode = productCode ?? throw new ArgumentNullException(nameof(productCode));
        DeviceName = deviceName ?? throw new ArgumentNullException(nameof(deviceName));
        Kind = kind;
        DeviceId = "NFC:" + SerialNumber.Trim();
    }

    public string SerialNumber { get; }

    public string ProductCode { get; }

    public string DeviceName { get; }

    public AccessoryKind Kind { get; }

    public string DeviceId { get; }

    public ConnectedDevice ToConnectedDevice()
    {
        return ConnectedDevice.Create(DeviceId, DeviceName, isConnected: true);
    }
}
