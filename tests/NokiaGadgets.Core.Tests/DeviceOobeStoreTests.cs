using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceOobeStoreTests : IDisposable
{
    private readonly string _databasePath;

    public DeviceOobeStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-oobe-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Oobe_completion_is_stored_per_bluetooth_address()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.InitializeAsync();

        Assert.False(await store.IsOobeCompletedAsync("5C:31:3E:3B:95:9D"));

        await store.SetOobeCompletedAsync("5C:31:3E:3B:95:9D", true);

        Assert.True(await store.IsOobeCompletedAsync("5c313e3b959d"));
        Assert.False(await store.IsOobeCompletedAsync("F0:65:DD:8F:EE:F5"));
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
