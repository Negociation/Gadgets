using NokiaGadgets.Domain;
using SQLite;
using SQLitePCL;

namespace NokiaGadgets.Persistence;

public sealed partial class SqliteDeviceStore : IDeviceStore
{
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _initialized;

    public SqliteDeviceStore(string databasePath)
    {
        _databasePath = databasePath ?? throw new ArgumentNullException(nameof(databasePath));
    }

    public async Task InitializeAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
    }

    public Task SaveAsync(IReadOnlyList<ConnectedDevice> devices)
    {
        if (devices is null)
        {
            throw new ArgumentNullException(nameof(devices));
        }

        return TransactAsync(db =>
        {
            ReplaceDevices(db, devices, null, ScanObservation.None);
            return true;
        });
    }

    public Task UpdateAsync(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        return TransactAsync(db =>
        {
            if (FindDeleted(db, device.BluetoothAddress) != null)
            {
                return false;
            }

            db.InsertOrReplace(ToRow(device));
            return true;
        });
    }

    public async Task<IReadOnlyList<ConnectedDevice>> LoadAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var rows = await connection.Table<DeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows.Select(FromRow).ToList();
    }

    private static ConnectedDevice FromRow(DeviceRow row)
    {
        return ConnectedDevice.Create(
            row.BluetoothAddress,
            row.Name,
            row.IsConnected,
            row.BatteryPercent,
            row.IsCharging,
            (AudioLink)row.AudioLink,
            row.HasMicrophone);
    }

    public async Task<IReadOnlyDictionary<string, DateTime>> LoadUpdatedAtUtcAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var rows = await connection.Table<DeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows.ToDictionary(
            row => row.BluetoothAddress,
            row => DateTime.SpecifyKind(row.UpdatedAtUtc, DateTimeKind.Utc),
            StringComparer.OrdinalIgnoreCase);
    }

    public Task HideAsync(string bluetoothAddress)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        return TransactAsync(db =>
        {
            Archive(db, address, legacy: false);
            return true;
        });
    }

    public async Task<IReadOnlyList<string>> LoadHiddenAddressesAsync()
    {
        var connection = await ConnectionAsync().ConfigureAwait(false);
        var rows = await connection.Table<DeletedDeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows.Where(row => row.IsDeleted).Select(row => row.BluetoothAddress).ToList();
    }

    public Task SetPinnedAsync(string bluetoothAddress, bool isPinned)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        return TransactAsync(db =>
        {
            if (FindDeleted(db, address) != null)
            {
                return false;
            }

            db.InsertOrReplace(new PinnedDeviceRow
            {
                BluetoothAddress = address,
                IsPinned = isPinned ? 1 : 0
            });
            return true;
        });
    }

    public async Task<bool> IsPinnedAsync(string bluetoothAddress)
    {
        return await ReadPinnedFlagAsync(bluetoothAddress).ConfigureAwait(false) == 1;
    }

    public async Task<int> ReadPinnedFlagAsync(string bluetoothAddress)
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        var row = await connection.FindAsync<PinnedDeviceRow>(normalized).ConfigureAwait(false);
        return row?.IsPinned ?? 0;
    }

    public async Task<IReadOnlyList<string>> LoadPinnedAddressesAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var rows = await connection.Table<PinnedDeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows.Where(row => row.IsPinned == 1).Select(row => row.BluetoothAddress).ToList();
    }

    public Task SetOobeCompletedAsync(string bluetoothAddress, bool completed)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        return TransactAsync(db =>
        {
            if (FindDeleted(db, address) != null)
            {
                return false;
            }

            db.InsertOrReplace(new DeviceOobeRow
            {
                BluetoothAddress = address,
                Completed = completed ? 1 : 0
            });
            if (completed)
            {
                db.Execute(
                    "UPDATE deleted_devices SET SetupPending = 0 WHERE BluetoothAddress = ? COLLATE NOCASE",
                    address);
            }

            return true;
        });
    }

    public async Task<bool> IsOobeCompletedAsync(string bluetoothAddress)
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        var row = await connection.FindAsync<DeviceOobeRow>(normalized).ConfigureAwait(false);
        return row?.Completed == 1;
    }

    public async Task SaveNfcAccessoryAsync(NfcAccessory accessory)
    {
        if (accessory is null)
        {
            throw new ArgumentNullException(nameof(accessory));
        }

        await TransactAsync(db =>
        {
            var device = accessory.ToConnectedDevice();
            var deleted = FindDeleted(db, device.BluetoothAddress);
            if (deleted != null)
            {
                Restore(db, deleted, device, writeDevice: false);
            }

            db.InsertOrReplace(new NfcAccessoryRow
            {
                SerialNumber = accessory.SerialNumber.Trim(),
                ProductCode = accessory.ProductCode.Trim(),
                DeviceName = accessory.DeviceName.Trim(),
                Kind = (int)accessory.Kind,
                UpdatedAtUtc = DateTime.UtcNow
            });
            return true;
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<NfcAccessory>> LoadNfcAccessoriesAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var rows = await connection.Table<NfcAccessoryRow>().ToListAsync().ConfigureAwait(false);
        return rows
            .Select(row => new NfcAccessory(row.SerialNumber, row.ProductCode, row.DeviceName, (AccessoryKind)row.Kind))
            .ToList();
    }

    private async Task EnsureInitializedAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

            Batteries_V2.Init();
            _connection = new SQLiteAsyncConnection(_databasePath);
            await SqliteWal.EnableAsync(_connection).ConfigureAwait(false);
            await _connection.CreateTableAsync<DeviceRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<HiddenDeviceRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<PinnedDeviceRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<DeviceOobeRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<NfcAccessoryRow>().ConfigureAwait(false);
            await EnsureChargingColumnAsync(_connection).ConfigureAwait(false);
            await EnsureAudioColumnsAsync(_connection).ConfigureAwait(false);
            await MigrateRemovedBluetoothDevicesAsync(_connection).ConfigureAwait(false);
            await _connection.CreateTableAsync<DeletedDeviceRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<LastKnownLocationRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<TreasureTagReminderRow>().ConfigureAwait(false);
            await _connection.CreateTableAsync<DeviceStoreLockRow>().ConfigureAwait(false);
            await _connection.ExecuteAsync(
                "INSERT OR IGNORE INTO device_store_lock (Id) VALUES (1)").ConfigureAwait(false);
            await _connection.RunInTransactionAsync(db =>
            {
                AcquireWriteLock(db);
                MigrateHiddenDevices(db);
                if (_clearExternalData != null)
                {
                    foreach (var pending in db.Table<DeletedDeviceRow>().ToList()
                                 .Where(row => row.CleanupPending))
                    {
                        CompleteCleanup(db, pending);
                    }
                }
            }).ConfigureAwait(false);
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static DeviceRow ToRow(ConnectedDevice device)
    {
        return new DeviceRow
        {
            BluetoothAddress = device.BluetoothAddress,
            Name = device.Name,
            IsConnected = device.IsConnected,
            BatteryPercent = device.BatteryPercent,
            IsCharging = device.IsCharging,
            AudioLink = (int)device.AudioLink,
            HasMicrophone = device.HasMicrophone,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static async Task EnsureChargingColumnAsync(SQLiteAsyncConnection connection)
    {
        var columns = await connection.GetTableInfoAsync("devices").ConfigureAwait(false);
        if (columns.Any(column => string.Equals(column.Name, "IsCharging", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await connection.ExecuteAsync("ALTER TABLE devices ADD COLUMN IsCharging INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
    }

    private static async Task EnsureAudioColumnsAsync(SQLiteAsyncConnection connection)
    {
        var columns = await connection.GetTableInfoAsync("devices").ConfigureAwait(false);
        if (!columns.Any(column => string.Equals(column.Name, "AudioLink", StringComparison.OrdinalIgnoreCase)))
        {
            await connection.ExecuteAsync("ALTER TABLE devices ADD COLUMN AudioLink INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        }

        if (!columns.Any(column => string.Equals(column.Name, "HasMicrophone", StringComparison.OrdinalIgnoreCase)))
        {
            await connection.ExecuteAsync("ALTER TABLE devices ADD COLUMN HasMicrophone INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        }
    }
}
