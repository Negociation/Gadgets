using SQLite;

namespace NokiaGadgets.Persistence;

[Table("device_last_locations")]
public sealed class LastKnownLocationRow
{
    [PrimaryKey]
    public string BluetoothAddress { get; set; } = string.Empty;

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string PlaceName { get; set; } = string.Empty;

    public DateTime RecordedAtUtc { get; set; }
}
