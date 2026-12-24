using NokiaGadgets.Domain;
using SQLite;
using SQLitePCL;

namespace NokiaGadgets.Persistence;

public sealed class SqliteDeviceStore : IDeviceStore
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

    public async Task SaveAsync(IReadOnlyList<ConnectedDevice> devices)
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        await connection.DeleteAllAsync<DeviceRow>().ConfigureAwait(false);
        foreach (var device in devices)
        {
            await connection.InsertOrReplaceAsync(ToRow(device)).ConfigureAwait(false);
        }
    }

    public async Task UpdateAsync(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        await connection.InsertOrReplaceAsync(ToRow(device)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ConnectedDevice>> LoadAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var rows = await connection.Table<DeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows
            .Select(row => ConnectedDevice.Create(
                row.BluetoothAddress,
                row.Name,
                row.IsConnected,
                row.BatteryPercent,
                row.IsCharging,
                (AudioLink)row.AudioLink,
                row.HasMicrophone))
            .ToList();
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

    public async Task HideAsync(string bluetoothAddress)
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        await connection.InsertOrReplaceAsync(new HiddenDeviceRow
        {
            BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress)
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> LoadHiddenAddressesAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        var rows = await connection.Table<HiddenDeviceRow>().ToListAsync().ConfigureAwait(false);
        return rows.Select(row => row.BluetoothAddress).ToList();
    }

    public async Task SetPinnedAsync(string bluetoothAddress, bool isPinned)
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        await connection.InsertOrReplaceAsync(new PinnedDeviceRow
        {
            BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress),
            IsPinned = isPinned ? 1 : 0
        }).ConfigureAwait(false);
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

    public async Task SetOobeCompletedAsync(string bluetoothAddress, bool completed)
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        await connection.InsertOrReplaceAsync(new DeviceOobeRow
        {
            BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress),
            Completed = completed ? 1 : 0
        }).ConfigureAwait(false);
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

        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
        await connection.InsertOrReplaceAsync(new NfcAccessoryRow
        {
            SerialNumber = accessory.SerialNumber.Trim(),
            ProductCode = accessory.ProductCode.Trim(),
            DeviceName = accessory.DeviceName.Trim(),
            Kind = (int)accessory.Kind,
            UpdatedAtUtc = DateTime.UtcNow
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
