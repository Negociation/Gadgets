using NokiaGadgets.Domain;
using SQLite;

namespace NokiaGadgets.Persistence;

public sealed partial class SqliteDeviceStore : IDeviceDeletionStore
{
    private const string NfcPrefix = "NFC:";
    private readonly Action<string>? _clearExternalData;

    public SqliteDeviceStore(string databasePath, Action<string>? clearExternalData)
        : this(databasePath)
    {
        _clearExternalData = clearExternalData;
    }

    public Task<DeviceDeletionToken> CaptureDeletionTokenAsync()
    {
        return TransactAsync(db => new DeviceDeletionToken(
            db.Table<DeletedDeviceRow>().ToList().ToDictionary(row => row.Id, row => !row.IsDeleted)));
    }

    public Task<IReadOnlyList<ConnectedDevice>> SaveScanAsync(
        IReadOnlyList<ConnectedDevice> devices,
        DeviceDeletionToken token)
    {
        if (devices is null)
        {
            throw new ArgumentNullException(nameof(devices));
        }

        if (token is null)
        {
            throw new ArgumentNullException(nameof(token));
        }

        return TransactAsync<IReadOnlyList<ConnectedDevice>>(db =>
            ReplaceDevices(db, devices, token, ScanObservation.Full));
    }

    public Task<IReadOnlyList<ConnectedDevice>> SaveWiredScanAsync(
        IReadOnlyList<ConnectedDevice> devices,
        DeviceDeletionToken token)
    {
        if (devices is null)
        {
            throw new ArgumentNullException(nameof(devices));
        }

        if (token is null)
        {
            throw new ArgumentNullException(nameof(token));
        }

        return TransactAsync<IReadOnlyList<ConnectedDevice>>(db =>
            ReplaceDevices(db, devices, token, ScanObservation.Wired));
    }

    public async Task<bool> NeedsWiredDeletionUpdateAsync(IReadOnlyList<ConnectedDevice> devices)
    {
        var connection = await ConnectionAsync().ConfigureAwait(false);
        var rows = await connection.Table<DeletedDeviceRow>().ToListAsync().ConfigureAwait(false);
        foreach (var deleted in rows.Where(row => row.IsDeleted && IsWired(row)))
        {
            var observed = devices.FirstOrDefault(device => Same(device.BluetoothAddress, deleted.BluetoothAddress));
            var connected = observed?.IsConnected ?? false;
            if (deleted.WaitingForDisconnect != connected)
            {
                return true;
            }
        }

        return false;
    }

    public Task SaveSnapshotAsync(IReadOnlyList<ConnectedDevice> devices, DeviceDeletionToken token)
    {
        if (devices is null)
        {
            throw new ArgumentNullException(nameof(devices));
        }

        return TransactAsync(db =>
        {
            ReplaceDevices(db, devices, token, ScanObservation.None);
            return true;
        });
    }

    public Task<DeletedDeviceObservation> ObserveDeletedDeviceAsync(
        ConnectedDevice device,
        DateTime? occurredAtUtc = null)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        return TransactAsync(db =>
        {
            var deleted = FindDeleted(db, device.BluetoothAddress);
            if (deleted == null)
            {
                return DeletedDeviceObservation.NotDeleted;
            }

            if (occurredAtUtc.HasValue && occurredAtUtc.Value.ToUniversalTime() <= AsUtc(deleted.DeletedAtUtc))
            {
                return DeletedDeviceObservation.StillDeleted;
            }

            return ObserveDeleted(db, deleted, device)
                ? DeletedDeviceObservation.Restored
                : DeletedDeviceObservation.StillDeleted;
        });
    }

    public Task<bool> RestoreManuallyAsync(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        return TransactAsync(db =>
        {
            var deleted = FindDeleted(db, device.BluetoothAddress);
            if (deleted == null)
            {
                return false;
            }

            Restore(db, deleted, device, writeDevice: true);
            return true;
        });
    }

    // Device Hub publishes snapshots every two seconds and can briefly report the previous connection.
    public static readonly TimeSpan RemovalSettlingPeriod = TimeSpan.FromSeconds(5);

    private static async Task MigrateRemovedBluetoothDevicesAsync(SQLiteAsyncConnection connection)
    {
        var columns = await connection.GetTableInfoAsync("deleted_devices").ConfigureAwait(false);
        if (columns.Count == 0
            || columns.Any(column => string.Equals(column.Name, "RemovalDisconnectedAtUtc", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await connection.RunInTransactionAsync(db =>
        {
            var current = db.GetTableInfo("deleted_devices");
            if (current.Any(column => string.Equals(column.Name, "RemovalDisconnectedAtUtc", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            db.Execute("ALTER TABLE deleted_devices ADD COLUMN RemovalDisconnectedAtUtc bigint");
            // Previous versions did not persist the disconnection performed during removal.
            foreach (var row in db.Table<DeletedDeviceRow>().ToList()
                         .Where(row => row.IsDeleted && row.WaitingForDisconnect
                             && ConnectedDevice.IsBluetoothAddress(row.BluetoothAddress)))
            {
                db.Execute("UPDATE deleted_devices SET WaitingForDisconnect = 0 WHERE Id = ?", row.Id);
            }
        }).ConfigureAwait(false);
    }

    public Task RecordRemovalDisconnectAsync(string bluetoothAddress)
    {
        return TransactAsync(db =>
        {
            var deleted = FindDeleted(db, ConnectedDevice.NormalizeAddress(bluetoothAddress));
            if (deleted != null && deleted.WaitingForDisconnect)
            {
                deleted.RemovalDisconnectedAtUtc = DateTime.UtcNow;
                db.Update(deleted);
            }

            return true;
        });
    }

    public Task MarkDeletedBluetoothDevicesDisconnectedAsync()
    {
        return TransactAsync(db =>
        {
            foreach (var deleted in db.Table<DeletedDeviceRow>().ToList()
                         .Where(row => row.IsDeleted && ConnectedDevice.IsBluetoothAddress(row.BluetoothAddress)))
            {
                MarkDisconnected(db, deleted);
            }

            return true;
        });
    }

    public async Task<IReadOnlyList<DeletedDevice>> LoadDeletedDevicesAsync()
    {
        var connection = await ConnectionAsync().ConfigureAwait(false);
        var rows = await connection.Table<DeletedDeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows
            .OrderBy(row => row.Id)
            .Select(row => new DeletedDevice(
                row.Id,
                row.BluetoothAddress,
                row.Name,
                AsUtc(row.DeletedAtUtc),
                row.RestoredAtUtc.HasValue ? AsUtc(row.RestoredAtUtc.Value) : null,
                row.RestoredRecordId))
            .ToList();
    }

    public async Task<IReadOnlyList<string>> LoadPendingSetupAsync()
    {
        var connection = await ConnectionAsync().ConfigureAwait(false);
        var rows = await connection.Table<DeletedDeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows
            .Where(row => !row.IsDeleted && row.SetupPending)
            .OrderBy(row => row.Id)
            .Select(row => row.BluetoothAddress)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Task MarkSetupShownAsync(string bluetoothAddress)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        return TransactAsync(db =>
        {
            db.Execute(
                "UPDATE deleted_devices SET SetupPending = 0 WHERE BluetoothAddress = ? COLLATE NOCASE",
                address);
            return true;
        });
    }

    public Task<IReadOnlyList<string>> ClaimSetupNotificationsAsync()
    {
        return TransactAsync<IReadOnlyList<string>>(db =>
        {
            var claimed = new List<string>();
            foreach (var row in db.Table<DeletedDeviceRow>().ToList()
                         .Where(row => !row.IsDeleted && row.SetupPending && !row.SetupNotificationClaimed))
            {
                var device = db.Find<DeviceRow>(row.BluetoothAddress);
                if (device == null || !device.IsConnected)
                {
                    continue;
                }

                row.SetupNotificationClaimed = true;
                db.Update(row);
                claimed.Add(row.BluetoothAddress);
            }

            return claimed;
        });
    }

    private enum ScanObservation
    {
        None,
        Full,
        Wired
    }

    private IReadOnlyList<ConnectedDevice> ReplaceDevices(
        SQLiteConnection db,
        IReadOnlyList<ConnectedDevice> devices,
        DeviceDeletionToken? token,
        ScanObservation observation)
    {
        var history = db.Table<DeletedDeviceRow>().ToList();
        var incoming = new Dictionary<string, ConnectedDevice>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in devices)
        {
            incoming[device.BluetoothAddress] = device;
        }

        if (observation != ScanObservation.None)
        {
            foreach (var deleted in history.Where(row => row.IsDeleted))
            {
                if (token != null && !token.RestoredByDeletion.ContainsKey(deleted.Id))
                {
                    continue;
                }

                if (IsNfc(deleted.BluetoothAddress))
                {
                    continue;
                }

                if (observation == ScanObservation.Wired && !IsWired(deleted))
                {
                    continue;
                }

                if (incoming.TryGetValue(deleted.BluetoothAddress, out var observed))
                {
                    if (deleted.UnpairedAfterDeletion && !observed.IsConnected)
                    {
                        Restore(db, deleted, observed, writeDevice: true);
                    }
                    else
                    {
                        ObserveDeleted(db, deleted, observed);
                    }
                }
                else
                {
                    // Unpairing or unplugging removes the device from the scan.
                    MarkDisconnected(db, deleted);
                    if (ConnectedDevice.IsBluetoothAddress(deleted.BluetoothAddress)
                        && !deleted.UnpairedAfterDeletion)
                    {
                        deleted.UnpairedAfterDeletion = true;
                        db.Update(deleted);
                    }
                }
            }
        }

        history = db.Table<DeletedDeviceRow>().ToList();
        var hidden = new HashSet<string>(
            history.Where(row => row.IsDeleted).Select(row => row.BluetoothAddress),
            StringComparer.OrdinalIgnoreCase);
        var concurrentlyRestored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (token != null)
        {
            foreach (var row in history.Where(row => !row.IsDeleted))
            {
                if (!token.RestoredByDeletion.TryGetValue(row.Id, out var wasRestored) || !wasRestored)
                {
                    concurrentlyRestored.Add(row.BluetoothAddress);
                }
            }
        }

        var current = db.Table<DeviceRow>().ToList()
            .ToDictionary(row => row.BluetoothAddress, StringComparer.OrdinalIgnoreCase);
        var output = new List<DeviceRow>();
        var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var device in devices)
        {
            if (hidden.Contains(device.BluetoothAddress))
            {
                continue;
            }

            if (concurrentlyRestored.Contains(device.BluetoothAddress))
            {
                if (current.TryGetValue(device.BluetoothAddress, out var restored)
                    && written.Add(device.BluetoothAddress))
                {
                    output.Add(restored);
                }

                continue;
            }

            output.Add(ToRow(device));
            written.Add(device.BluetoothAddress);
        }

        foreach (var address in concurrentlyRestored)
        {
            if (!hidden.Contains(address)
                && !written.Contains(address)
                && current.TryGetValue(address, out var restored))
            {
                output.Add(restored);
            }
        }

        db.DeleteAll<DeviceRow>();
        foreach (var row in output)
        {
            db.InsertOrReplace(row);
        }

        return output.Select(FromRow).ToList();
    }

    private void Archive(SQLiteConnection db, string address, bool legacy)
    {
        var existing = FindDeleted(db, address);
        var device = db.Table<DeviceRow>().ToList()
            .FirstOrDefault(row => Same(row.BluetoothAddress, address));
        var nfc = db.Table<NfcAccessoryRow>().ToList()
            .FirstOrDefault(row => Same(NfcPrefix + row.SerialNumber.Trim(), address));

        foreach (var previous in db.Table<DeletedDeviceRow>().ToList()
                     .Where(row => Same(row.BluetoothAddress, address) && row.SetupPending))
        {
            previous.SetupPending = false;
            db.Update(previous);
        }

        if (existing == null)
        {
            var connected = device?.IsConnected ?? nfc != null;
            existing = new DeletedDeviceRow
            {
                BluetoothAddress = address,
                Name = device?.Name ?? nfc?.DeviceName ?? string.Empty,
                IsConnected = connected,
                BatteryPercent = device?.BatteryPercent,
                IsCharging = device?.IsCharging ?? false,
                AudioLink = device?.AudioLink ?? 0,
                HasMicrophone = device?.HasMicrophone ?? false,
                DeletedAtUtc = DateTime.UtcNow,
                IsDeleted = true,
                // Legacy hidden devices may already have been paired again before this upgrade.
                WaitingForDisconnect = connected && !legacy,
                CleanupPending = true
            };
            db.Insert(existing);
        }

        db.Execute("DELETE FROM devices WHERE BluetoothAddress = ? COLLATE NOCASE", address);
        ClearRelatedData(db, address);
        if (nfc != null)
        {
            db.Delete<NfcAccessoryRow>(nfc.SerialNumber);
        }

        if (!legacy)
        {
            CompleteCleanup(db, existing);
        }
    }

    private static void ClearRelatedData(SQLiteConnection db, string address)
    {
        foreach (var table in new[]
                 {
                     "pinned_devices",
                     "device_oobe",
                     "device_last_locations",
                     "treasure_tag_reminder_icons"
                 })
        {
            db.Execute($"DELETE FROM {table} WHERE BluetoothAddress = ? COLLATE NOCASE", address);
        }
    }

    private void CompleteCleanup(SQLiteConnection db, DeletedDeviceRow row)
    {
        if (!row.CleanupPending || _clearExternalData == null)
        {
            return;
        }

        _clearExternalData(row.BluetoothAddress);
        row.CleanupPending = false;
        db.Update(row);
    }

    private bool ObserveDeleted(SQLiteConnection db, DeletedDeviceRow deleted, ConnectedDevice device)
    {
        if (!device.IsConnected)
        {
            MarkDisconnected(db, deleted);
            return false;
        }

        if (deleted.WaitingForDisconnect)
        {
            if (!deleted.RemovalDisconnectedAtUtc.HasValue
                || DateTime.UtcNow - AsUtc(deleted.RemovalDisconnectedAtUtc.Value) < RemovalSettlingPeriod)
            {
                return false;
            }
        }

        Restore(db, deleted, device, writeDevice: true);
        return true;
    }

    private void Restore(SQLiteConnection db, DeletedDeviceRow deleted, ConnectedDevice device, bool writeDevice)
    {
        CompleteCleanup(db, deleted);
        ClearRelatedData(db, deleted.BluetoothAddress);
        deleted.IsDeleted = false;
        deleted.WaitingForDisconnect = false;
        deleted.UnpairedAfterDeletion = false;
        deleted.RestoredAtUtc = DateTime.UtcNow;
        deleted.RestoredRecordId = Guid.NewGuid().ToString("N");
        deleted.SetupPending = !IsNfc(deleted.BluetoothAddress) && !IsWired(deleted);
        deleted.SetupNotificationClaimed = false;
        db.Update(deleted);
        if (writeDevice)
        {
            // Connection events may omit the audio type that identifies a generic headset.
            if (device.AudioLink == AudioLink.None && deleted.AudioLink == (int)AudioLink.Bluetooth)
            {
                device = device.WithAudio(AudioLink.Bluetooth, deleted.HasMicrophone);
            }

            db.InsertOrReplace(ToRow(device));
        }
    }

    private static void MarkDisconnected(SQLiteConnection db, DeletedDeviceRow deleted)
    {
        if (!deleted.WaitingForDisconnect)
        {
            return;
        }

        deleted.WaitingForDisconnect = false;
        db.Update(deleted);
    }

    private void MigrateHiddenDevices(SQLiteConnection db)
    {
        foreach (var hidden in db.Table<HiddenDeviceRow>().ToList())
        {
            Archive(db, ConnectedDevice.NormalizeAddress(hidden.BluetoothAddress), legacy: true);
            db.Delete<HiddenDeviceRow>(hidden.BluetoothAddress);
        }
    }

    private async Task<T> TransactAsync<T>(Func<SQLiteConnection, T> action)
    {
        var connection = await ConnectionAsync().ConfigureAwait(false);
        T result = default!;
        await connection.RunInTransactionAsync(db =>
        {
            // Acquire the write lock before reading so another process cannot change the deletion state.
            AcquireWriteLock(db);
            result = action(db);
        }).ConfigureAwait(false);
        return result;
    }

    private static void AcquireWriteLock(SQLiteConnection db)
    {
        db.Execute("UPDATE device_store_lock SET Id = Id WHERE Id = 1");
    }

    private async Task<SQLiteAsyncConnection> ConnectionAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        return _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
    }

    private static DeletedDeviceRow? FindDeleted(SQLiteConnection db, string address)
    {
        return db.Table<DeletedDeviceRow>().ToList()
            .FirstOrDefault(row => row.IsDeleted && Same(row.BluetoothAddress, address));
    }

    private static bool IsNfc(string address) =>
        address.StartsWith(NfcPrefix, StringComparison.OrdinalIgnoreCase);

    private static bool IsWired(DeletedDeviceRow row) =>
        row.AudioLink == (int)AudioLink.Wired
        || row.BluetoothAddress.StartsWith("AUDIO:", StringComparison.OrdinalIgnoreCase);

    private static bool Same(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static DateTime AsUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
