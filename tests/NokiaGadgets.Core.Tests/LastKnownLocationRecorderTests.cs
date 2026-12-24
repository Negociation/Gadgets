using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class LastKnownLocationRecorderTests : IDisposable
{
    private readonly string _databasePath;

    public LastKnownLocationRecorderTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-location-recorder-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Connected_device_saves_the_mock_bing_place_as_last_location()
    {
        var store = new SqliteLastKnownLocationStore(_databasePath);
        var recorder = new LastKnownLocationRecorder(
            store,
            new MockLocationFixSource(),
            new MockBingReverseGeocoder());
        var recordedAt = new DateTime(2026, 12, 21, 21, 10, 0, DateTimeKind.Utc);

        await recorder.RecordAsync(
            new[] { ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true) },
            recordedAt);

        var loaded = await store.LoadAsync("F0:65:DD:8F:EE:F5");
        Assert.NotNull(loaded);
        Assert.Equal(MockLocationFixSource.Latitude, loaded!.Latitude);
        Assert.Equal(MockLocationFixSource.Longitude, loaded.Longitude);
        Assert.Equal(MockBingReverseGeocoder.PlaceName, loaded.PlaceName);
        Assert.Equal(recordedAt, loaded.RecordedAtUtc);
    }

    [Fact]
    public async Task Disconnected_device_keeps_the_previous_last_location()
    {
        var store = new SqliteLastKnownLocationStore(_databasePath);
        var previous = new DateTime(2026, 12, 21, 20, 0, 0, DateTimeKind.Utc);
        await store.SaveAsync(new LastKnownLocation(
            "AA:BB:CC:DD:EE:01",
            -23.5505,
            -46.6333,
            "Praca da Se, Sao Paulo",
            previous));
        var recorder = new LastKnownLocationRecorder(
            store,
            new MockLocationFixSource(),
            new MockBingReverseGeocoder());

        await recorder.RecordAsync(
            new[] { ConnectedDevice.Create("AA:BB:CC:DD:EE:01", "EDIFIER W820BT", isConnected: false) },
            new DateTime(2026, 12, 21, 21, 10, 0, DateTimeKind.Utc));

        var loaded = await store.LoadAsync("AA:BB:CC:DD:EE:01");
        Assert.NotNull(loaded);
        Assert.Equal("Praca da Se, Sao Paulo", loaded!.PlaceName);
        Assert.Equal(previous, loaded.RecordedAtUtc);
    }

    [Fact]
    public async Task Mock_bing_geocoder_returns_a_place_name_without_calling_the_network()
    {
        var geocoder = new MockBingReverseGeocoder();
        var place = await geocoder.ResolvePlaceNameAsync(new LocationFix(
            MockLocationFixSource.Latitude,
            MockLocationFixSource.Longitude));

        Assert.Equal(MockBingReverseGeocoder.PlaceName, place);
        Assert.False(string.IsNullOrWhiteSpace(place));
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
