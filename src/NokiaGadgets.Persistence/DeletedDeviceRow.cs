using SQLite;

namespace NokiaGadgets.Persistence;

[Table("deleted_devices")]
public sealed class DeletedDeviceRow
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string BluetoothAddress { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public bool IsConnected { get; set; }
    public int? BatteryPercent { get; set; }
    public bool IsCharging { get; set; }
    public int AudioLink { get; set; }
    public bool HasMicrophone { get; set; }
    public DateTime DeletedAtUtc { get; set; }
    public DateTime? RestoredAtUtc { get; set; }
    public bool IsDeleted { get; set; }
    public bool WaitingForDisconnect { get; set; }
    public DateTime? RemovalDisconnectedAtUtc { get; set; }
    public bool UnpairedAfterDeletion { get; set; }
    public bool CleanupPending { get; set; }
    public bool SetupPending { get; set; }
    public bool SetupNotificationClaimed { get; set; }
    public string? RestoredRecordId { get; set; }
}

[Table("device_store_lock")]
public sealed class DeviceStoreLockRow
{
    [PrimaryKey]
    public int Id { get; set; }
}
