using NokiaGadgets.Domain;
using SQLite;
using SQLitePCL;

namespace NokiaGadgets.Persistence;

public sealed class SqliteNotificationExclusionHistoryStore : INotificationExclusionHistoryStore
{
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _initialized;

    public SqliteNotificationExclusionHistoryStore(string databasePath)
    {
        _databasePath = databasePath ?? throw new ArgumentNullException(nameof(databasePath));
    }

    public async Task InitializeAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
    }

    public async Task RecordBlinkBlockedAsync(string appId, DateTime blockedAtUtc)
    {
        var id = Normalize(appId);
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = Connection();
        var row = await connection.FindAsync<NotificationExclusionHistoryRow>(id).ConfigureAwait(false)
            ?? new NotificationExclusionHistoryRow { AppId = id };
        row.LastBlinkBlockedAtUtc = blockedAtUtc.Kind == DateTimeKind.Utc
            ? blockedAtUtc
            : blockedAtUtc.ToUniversalTime();
        await connection.InsertOrReplaceAsync(row).ConfigureAwait(false);
    }

    public async Task IncrementIgnoredAsync(string appId)
    {
        var id = Normalize(appId);
        await EnsureInitializedAsync().ConfigureAwait(false);
        var connection = Connection();
        var row = await connection.FindAsync<NotificationExclusionHistoryRow>(id).ConfigureAwait(false)
            ?? new NotificationExclusionHistoryRow { AppId = id };
        row.IgnoredCount += 1;
        await connection.InsertOrReplaceAsync(row).ConfigureAwait(false);
    }

    public async Task<NotificationExclusionHistory> LoadAsync(string appId)
    {
        var id = Normalize(appId);
        await EnsureInitializedAsync().ConfigureAwait(false);
        var row = await Connection().FindAsync<NotificationExclusionHistoryRow>(id).ConfigureAwait(false);
        return ToHistory(row, id);
    }

    public async Task<IReadOnlyDictionary<string, NotificationExclusionHistory>> LoadAllAsync()
    {
        await EnsureInitializedAsync().ConfigureAwait(false);
        var rows = await Connection().Table<NotificationExclusionHistoryRow>().ToListAsync().ConfigureAwait(false);
        return rows.ToDictionary(
            row => row.AppId,
            row => ToHistory(row, row.AppId),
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
            await _connection.CreateTableAsync<NotificationExclusionHistoryRow>().ConfigureAwait(false);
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

    private static string Normalize(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new ArgumentException("App id is required.", nameof(appId));
        }

        return appId.Trim();
    }

    private static NotificationExclusionHistory ToHistory(NotificationExclusionHistoryRow? row, string appId)
    {
        if (row == null)
        {
            return new NotificationExclusionHistory(appId, null, 0);
        }

        return new NotificationExclusionHistory(row.AppId, row.LastBlinkBlockedAtUtc, row.IgnoredCount);
    }
}
