using SQLite;

namespace NokiaGadgets.Persistence;

internal static class SqliteWal
{
    public static Task EnableAsync(SQLiteAsyncConnection connection)
    {
        return connection.ExecuteScalarAsync<string>("PRAGMA journal_mode=WAL;");
    }
}
