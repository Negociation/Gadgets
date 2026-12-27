namespace NokiaGadgets.Domain;

public sealed class DeletedDevice
{
    public DeletedDevice(int id, string bluetoothAddress, string name, DateTime deletedAtUtc, DateTime? restoredAtUtc, string? restoredRecordId)
    {
        Id = id;
        BluetoothAddress = bluetoothAddress;
        Name = name;
        DeletedAtUtc = deletedAtUtc;
        RestoredAtUtc = restoredAtUtc;
        RestoredRecordId = restoredRecordId;
    }

    public int Id { get; }
    public string BluetoothAddress { get; }
    public string Name { get; }
    public DateTime DeletedAtUtc { get; }
    public DateTime? RestoredAtUtc { get; }
    public string? RestoredRecordId { get; }
    public bool IsDeleted => RestoredAtUtc == null;
}

public sealed class DeviceDeletionToken
{
    public DeviceDeletionToken(IReadOnlyDictionary<int, bool> restoredByDeletion)
    {
        RestoredByDeletion = restoredByDeletion ?? throw new ArgumentNullException(nameof(restoredByDeletion));
    }

    public IReadOnlyDictionary<int, bool> RestoredByDeletion { get; }
}

public enum DeletedDeviceObservation
{
    NotDeleted,
    StillDeleted,
    Restored
}

public interface IDeviceDeletionStore
{
    Task<DeviceDeletionToken> CaptureDeletionTokenAsync();

    Task<IReadOnlyList<ConnectedDevice>> SaveScanAsync(IReadOnlyList<ConnectedDevice> devices, DeviceDeletionToken token);

    Task SaveSnapshotAsync(IReadOnlyList<ConnectedDevice> devices, DeviceDeletionToken token);

    Task<DeletedDeviceObservation> ObserveDeletedDeviceAsync(ConnectedDevice device, DateTime? occurredAtUtc = null);

    Task<bool> RestoreManuallyAsync(ConnectedDevice device);

    Task RecordRemovalDisconnectAsync(string bluetoothAddress);

    Task MarkDeletedBluetoothDevicesDisconnectedAsync();

    Task<IReadOnlyList<DeletedDevice>> LoadDeletedDevicesAsync();

    Task<IReadOnlyList<string>> LoadPendingSetupAsync();

    Task MarkSetupShownAsync(string bluetoothAddress);

    Task<IReadOnlyList<string>> ClaimSetupNotificationsAsync();
}
