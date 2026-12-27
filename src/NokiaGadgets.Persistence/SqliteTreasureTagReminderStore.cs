using NokiaGadgets.Domain;
using SQLite;
using SQLitePCL;

namespace NokiaGadgets.Persistence;

public sealed class SqliteTreasureTagReminderStore : ITreasureTagReminderStore
{
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _initialized;

    public SqliteTreasureTagReminderStore(string databasePath)
    {
        _databasePath = databasePath ?? throw new ArgumentNullException(nameof(databasePath));
    }

    public async Task InitializeAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
    }

    public async Task SaveAsync(TreasureTagReminderSelection selection)
    {
        if (selection is null)
        {
            throw new ArgumentNullException(nameof(selection));
        }

        await EnsureInitializedAsync().ConfigureAwait(false);
        await Connection().RunInTransactionAsync(db =>
        {
            if (DeletedDeviceGuard.IsDeleted(db, selection.BluetoothAddress))
            {
                return;
            }

            db.InsertOrReplace(new TreasureTagReminderRow
            {
                BluetoothAddress = selection.BluetoothAddress,
                Kind = (int)selection.Kind,
                CustomImageBytes = selection.CustomImageBytes
            });
        }).ConfigureAwait(false);
    }

    public async Task<TreasureTagReminderSelection?> LoadAsync(string bluetoothAddress)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        await EnsureInitializedAsync().ConfigureAwait(false);
        var row = await Connection().FindAsync<TreasureTagReminderRow>(address).ConfigureAwait(false);
        if (row == null)
        {
            return null;
        }

        return ToSelection(row);
    }

    public async Task<IReadOnlyList<TreasureTagReminderSelection>> LoadAllAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var rows = await Connection().Table<TreasureTagReminderRow>().ToListAsync().ConfigureAwait(false);
        return rows.Select(ToSelection).ToList();
    }

    private static TreasureTagReminderSelection ToSelection(TreasureTagReminderRow row)
    {
        var kind = Enum.IsDefined(typeof(TreasureTagReminderIconKind), row.Kind)
            ? (TreasureTagReminderIconKind)row.Kind
            : TreasureTagReminderIconKind.Default;
        return new TreasureTagReminderSelection(row.BluetoothAddress, kind, row.CustomImageBytes);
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
            await _connection.CreateTableAsync<TreasureTagReminderRow>().ConfigureAwait(false);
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
}
