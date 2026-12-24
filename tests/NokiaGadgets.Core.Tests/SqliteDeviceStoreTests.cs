using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class SqliteDeviceStoreTests : IDisposable
{
    private readonly string _databasePath;

    public SqliteDeviceStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Saves_and_reloads_connected_devices_by_bluetooth_address()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.InitializeAsync();

        await store.SaveAsync(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true)
        });

        var loaded = await store.LoadAsync();

        Assert.Equal(2, loaded.Count);
        Assert.Contains(loaded, item => item.BluetoothAddress == "F0:65:DD:8F:EE:F5" && item.Name == "Nokia BH-121" && item.IsConnected);
        Assert.Contains(loaded, item => item.BluetoothAddress == "AA:AA:AA:AA:AA:01" && item.Name == "Treasure Tag");
    }

    [Fact]
    public async Task Device_database_opens_in_wal_journal_mode()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.InitializeAsync();

        var connection = new SQLite.SQLiteAsyncConnection(_databasePath);
        var mode = await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode;");

        Assert.Equal("wal", mode, ignoreCase: true);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
        }
    }
}
