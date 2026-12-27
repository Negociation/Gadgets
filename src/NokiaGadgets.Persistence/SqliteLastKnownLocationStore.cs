using NokiaGadgets.Domain;
using SQLite;
using SQLitePCL;

namespace NokiaGadgets.Persistence;

public sealed class SqliteLastKnownLocationStore : ILastKnownLocationStore
{
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _initialized;

    public SqliteLastKnownLocationStore(string databasePath)
    {
        _databasePath = databasePath ?? throw new ArgumentNullException(nameof(databasePath));
    }

    public async Task InitializeAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
    }

    public async Task SaveAsync(LastKnownLocation location)
    {
        if (location is null)
        {
            throw new ArgumentNullException(nameof(location));
        }

        await EnsureInitializedAsync().ConfigureAwait(false);
        await Connection().RunInTransactionAsync(db =>
        {
            if (DeletedDeviceGuard.IsDeleted(db, location.BluetoothAddress))
            {
                return;
            }

            db.InsertOrReplace(new LastKnownLocationRow
            {
                BluetoothAddress = location.BluetoothAddress,
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                PlaceName = location.PlaceName,
                RecordedAtUtc = location.RecordedAtUtc
            });
        }).ConfigureAwait(false);
    }

    public async Task<LastKnownLocation?> LoadAsync(string bluetoothAddress)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        await EnsureInitializedAsync().ConfigureAwait(false);
        var row = await Connection().FindAsync<LastKnownLocationRow>(address).ConfigureAwait(false);
        return row == null ? null : ToLocation(row);
    }

    public async Task<IReadOnlyDictionary<string, LastKnownLocation>> LoadAllAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var rows = await Connection().Table<LastKnownLocationRow>().ToListAsync().ConfigureAwait(false);
        return rows.ToDictionary(
            row => row.BluetoothAddress,
            ToLocation,
            StringComparer.OrdinalIgnoreCase);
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
            await _connection.CreateTableAsync<LastKnownLocationRow>().ConfigureAwait(false);
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private SQLiteAsyncConnection Connection()
    {
        return _connection ?? throw new InvalidOperationException("SQLite is not initialized.");
    }

    private static LastKnownLocation ToLocation(LastKnownLocationRow row)
    {
        return new LastKnownLocation(
            row.BluetoothAddress,
            row.Latitude,
            row.Longitude,
            row.PlaceName,
            DateTime.SpecifyKind(row.RecordedAtUtc, DateTimeKind.Utc));
    }
}
