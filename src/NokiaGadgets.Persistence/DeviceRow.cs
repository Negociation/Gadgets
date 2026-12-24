using SQLite;

namespace NokiaGadgets.Persistence;

[Table("devices")]
public sealed class DeviceRow
{
    [PrimaryKey]
    public string BluetoothAddress { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsConnected { get; set; }

    public int? BatteryPercent { get; set; }

    public bool IsCharging { get; set; }

    public int AudioLink { get; set; }

    public bool HasMicrophone { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

[Table("hidden_devices")]
public sealed class HiddenDeviceRow
{
    [PrimaryKey]
    public string BluetoothAddress { get; set; } = string.Empty;
}

[Table("pinned_devices")]
public sealed class PinnedDeviceRow
{
    [PrimaryKey]
    public string BluetoothAddress { get; set; } = string.Empty;

    public int IsPinned { get; set; }
}

[Table("device_oobe")]
public sealed class DeviceOobeRow
{
    [PrimaryKey]
    public string BluetoothAddress { get; set; } = string.Empty;

    public int Completed { get; set; }
}

[Table("nfc_accessories")]
public sealed class NfcAccessoryRow
{
    [PrimaryKey]
    public string SerialNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public string DeviceName { get; set; } = string.Empty;

    public int Kind { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
