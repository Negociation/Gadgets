namespace NokiaGadgets.Domain;

public sealed class LastKnownLocation
{
    public LastKnownLocation(
        string bluetoothAddress,
        double latitude,
        double longitude,
        string placeName,
        DateTime recordedAtUtc)
    {
        BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        Latitude = latitude;
        Longitude = longitude;
        PlaceName = placeName ?? string.Empty;
        RecordedAtUtc = recordedAtUtc.Kind == DateTimeKind.Utc
            ? recordedAtUtc
            : recordedAtUtc.ToUniversalTime();
    }

    public string BluetoothAddress { get; }

    public double Latitude { get; }

    public double Longitude { get; }

    public string PlaceName { get; }

    public DateTime RecordedAtUtc { get; }
}
