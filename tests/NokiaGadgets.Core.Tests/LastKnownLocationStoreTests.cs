using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class LastKnownLocationStoreTests : IDisposable
{
    private readonly string _databasePath;

    public LastKnownLocationStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-locations-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Last_location_survives_reload_and_a_later_device_list_save()
    {
        var devices = new SqliteDeviceStore(_databasePath);
        var locations = new SqliteLastKnownLocationStore(_databasePath);
        var recordedAt = new DateTime(2026, 12, 21, 21, 0, 0, DateTimeKind.Utc);

        await devices.SaveAsync(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        });
        await locations.SaveAsync(new LastKnownLocation(
            "F0:65:DD:8F:EE:F5",
            -23.5614,
            -46.6559,
            "Av. Paulista, Sao Paulo",
            recordedAt));

        await devices.SaveAsync(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: false)
        });

        var reloaded = new SqliteLastKnownLocationStore(_databasePath);
        var loaded = await reloaded.LoadAsync("f065dd8feef5");

        Assert.NotNull(loaded);
        Assert.Equal("F0:65:DD:8F:EE:F5", loaded!.BluetoothAddress);
        Assert.Equal(-23.5614, loaded.Latitude);
        Assert.Equal(-46.6559, loaded.Longitude);
        Assert.Equal("Av. Paulista, Sao Paulo", loaded.PlaceName);
        Assert.Equal(recordedAt, loaded.RecordedAtUtc);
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
