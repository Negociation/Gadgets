using SQLite;

namespace NokiaGadgets.Persistence;

internal static class DeletedDeviceGuard
{
    public static bool IsDeleted(SQLiteConnection db, string address)
    {
        var exists = db.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'deleted_devices'");
        if (exists == 0)
        {
            return false;
        }

        return db.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM deleted_devices WHERE IsDeleted = 1 AND BluetoothAddress = ? COLLATE NOCASE",
            address) > 0;
    }
}
