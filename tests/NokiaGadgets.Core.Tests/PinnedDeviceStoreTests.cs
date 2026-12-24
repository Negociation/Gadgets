using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class PinnedDeviceStoreTests : IDisposable
{
    private readonly string _databasePath;

    public PinnedDeviceStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-pin-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Pin_flag_is_stored_as_tinyint_and_survives_device_refresh()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.InitializeAsync();
        await store.SetPinnedAsync("F0:65:DD:8F:EE:F5", isPinned: true);

        Assert.True(await store.IsPinnedAsync("f065dd8feef5"));
        Assert.Equal(1, await store.ReadPinnedFlagAsync("F0:65:DD:8F:EE:F5"));

        await store.SaveAsync(new[]
        {
            Domain.ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        });

        Assert.True(await store.IsPinnedAsync("F0:65:DD:8F:EE:F5"));

        await store.SetPinnedAsync("F0:65:DD:8F:EE:F5", isPinned: false);

        Assert.False(await store.IsPinnedAsync("F0:65:DD:8F:EE:F5"));
        Assert.Equal(0, await store.ReadPinnedFlagAsync("F0:65:DD:8F:EE:F5"));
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
