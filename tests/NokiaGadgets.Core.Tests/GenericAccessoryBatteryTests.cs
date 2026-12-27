using System.Text;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;

namespace NokiaGadgets.Core.Tests;

public sealed class GenericAccessoryBatteryTests : IDisposable
{
    private const string Edifier = "60:F4:3A:B4:9A:6F";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-battery-" + Guid.NewGuid().ToString("N"));

    public GenericAccessoryBatteryTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public void Hands_free_session_reads_the_apple_battery_report()
    {
        var session = new HandsFreeBatterySession();

        Assert.Contains("+BRSF: 1024", string.Join("", Send(session, "AT+BRSF=1024\r")));
        Assert.Contains("+CIND:", string.Join("", Send(session, "AT+CIND=?\r")));
        Assert.Contains("+XAPL=iPhone,2", string.Join("", Send(session, "AT+XAPL=000A-1234-0100,1\r")));
        Assert.Empty(Send(session, "AT+IPHONEACCEV=2,2,0,"));
        Send(session, "1,7\r");

        Assert.Equal(80, session.BatteryPercent);
    }

    [Theory]
    [InlineData("AT+BIEV=2,64\r", 64)]
    [InlineData("AT+BIEV=2,0\r", 0)]
    [InlineData("AT+BIEV=2,100\r", 100)]
    public void Hands_free_session_reads_the_standard_battery_indicator(string command, int expected)
    {
        var session = new HandsFreeBatterySession();
        Send(session, command);
        Assert.Equal(expected, session.BatteryPercent);
    }

    [Theory]
    [InlineData("AT+BIEV=2,101\r")]
    [InlineData("AT+BIEV=1,50\r")]
    [InlineData("AT+IPHONEACCEV=1,1,10\r")]
    [InlineData("AT+IPHONEACCEV=2,1,5\r")]
    [InlineData("AT+IPHONEACCEV=1,2,1\r")]
    public void Hands_free_session_ignores_invalid_or_unrelated_reports(string command)
    {
        var session = new HandsFreeBatterySession();
        Send(session, command);
        Assert.Null(session.BatteryPercent);
    }

    [Fact]
    public void Hands_free_session_stops_when_the_headset_starts_a_call()
    {
        var session = new HandsFreeBatterySession();
        Send(session, "ATD123\r");
        Assert.True(session.ShouldStop);
    }

    [Fact]
    public void Jbl_battery_is_read_from_the_device_information_reply()
    {
        var portable = JblAaFrame.Encode(0x12, new byte[] { 0x44, 0x80 | 55 });
        var parsed = JblBattery.Parse("JBL Flip 5", portable);
        Assert.Equal(55, parsed.Percent);
        Assert.True(parsed.IsCharging);

        var headphones = new byte[20];
        headphones[19] = 42;
        Assert.Equal(42, JblBattery.Parse("JBL Tune 710BT", JblAaFrame.Encode(0x12, headphones)).Percent);
        Assert.Null(JblBattery.Parse("JBL Flip 5", null).Percent);
        Assert.True(JblBattery.Supports("JBL Flip 5"));
        Assert.False(JblBattery.Supports("EDIFIER W820BT"));
    }

    [Fact]
    public void Cache_is_shared_and_cleared_when_the_device_disconnects()
    {
        var path = Path.Combine(_folder, "cache.txt");
        var now = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
        var first = new AccessoryBatteryCache(path, () => now);
        var second = new AccessoryBatteryCache(path, () => now);

        first.Store(Edifier, new SharedGattBatterySnapshot(60, false));
        Assert.True(second.TryGet(Edifier, out var cached));
        Assert.Equal(60, cached.Percent);

        second.Observe(new[] { ConnectedDevice.Create(Edifier, "EDIFIER W820BT", false) });
        Assert.False(first.TryGet(Edifier, out _));

        first.Store(Edifier, SharedGattBatterySnapshot.Empty);
        Assert.True(first.TryGet(Edifier, out cached));
        Assert.Null(cached.Percent);
        now = now.AddMinutes(2);
        Assert.False(first.TryGet(Edifier, out _));
    }

    [Fact]
    public async Task Refresh_stores_and_publishes_the_edifier_battery_after_connection()
    {
        var store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"));
        await store.InitializeAsync();
        await store.SaveAsync(new[]
        {
            ConnectedDevice.Create(Edifier, "EDIFIER W820BT", true),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", true, 69),
            ConnectedDevice.Create("94:20:53:33:10:41", "JBL PowerUp", false)
        });
        var catalog = new DeviceCatalogService(new Scanner(), store);
        var reader = new Reader { Result = new SharedGattBatterySnapshot(90, false) };
        var published = new List<ConnectedDevice>();
        var service = CreateService(catalog, reader, published);

        await service.RefreshAsync();
        await service.RefreshAsync();

        Assert.Equal(new[] { Edifier }, reader.Reads);
        Assert.Equal(90, (await catalog.FindAsync(Edifier))!.BatteryPercent);
        Assert.Equal(90, Assert.Single(published).BatteryPercent);
    }

    [Fact]
    public async Task Refresh_discards_battery_when_the_device_disconnects_during_the_read()
    {
        var store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"));
        await store.InitializeAsync();
        await store.SaveAsync(new[] { ConnectedDevice.Create(Edifier, "EDIFIER W820BT", true) });
        var catalog = new DeviceCatalogService(new Scanner(), store);
        var reader = new Reader
        {
            Result = new SharedGattBatterySnapshot(90, false),
            BeforeReturn = () => catalog.ApplyConnectionChangeAsync(ConnectedDevice.Create(Edifier, "EDIFIER W820BT", false))
        };
        var published = new List<ConnectedDevice>();

        await CreateService(catalog, reader, published).RefreshAsync();

        var device = (await catalog.FindAsync(Edifier))!;
        Assert.False(device.IsConnected);
        Assert.Null(device.BatteryPercent);
        Assert.Empty(published);
    }

    [Fact]
    public async Task Refresh_keeps_unknown_battery_and_does_not_repeat_failed_reads_immediately()
    {
        var store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"));
        await store.InitializeAsync();
        await store.SaveAsync(new[] { ConnectedDevice.Create(Edifier, "EDIFIER W820BT", true) });
        var catalog = new DeviceCatalogService(new Scanner(), store);
        var reader = new Reader { Result = SharedGattBatterySnapshot.Empty };
        var service = CreateService(catalog, reader, new List<ConnectedDevice>());

        await service.RefreshAsync();
        await service.RefreshAsync();

        Assert.Single(reader.Reads);
        Assert.Null((await catalog.FindAsync(Edifier))!.BatteryPercent);
    }

    private AccessoryBatteryRefreshService CreateService(
        DeviceCatalogService catalog,
        Reader reader,
        List<ConnectedDevice> published)
    {
        return new AccessoryBatteryRefreshService(
            catalog,
            reader,
            new FileAccessoryNotificationLock(Path.Combine(_folder, "lock")),
            new AccessoryBatteryRefreshOptions
            {
                Cache = new AccessoryBatteryCache(Path.Combine(_folder, "refresh-cache.txt")),
                Changed = published.Add
            });
    }

    private static IReadOnlyList<string> Send(HandsFreeBatterySession session, string text)
    {
        return session.Receive(Encoding.ASCII.GetBytes(text));
    }

    private sealed class Scanner : IBluetoothScanner
    {
        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() =>
            Task.FromResult<IReadOnlyList<ConnectedDevice>>(Array.Empty<ConnectedDevice>());
    }

    private sealed class Reader : IAccessoryDeviceBatteryReader
    {
        public List<string> Reads { get; } = new();
        public SharedGattBatterySnapshot Result { get; set; } = SharedGattBatterySnapshot.Empty;
        public Func<Task>? BeforeReturn { get; set; }

        public Task<int?> ReadBatteryAsync(string bluetoothAddress, bool lowEnergy) =>
            Task.FromResult(Result.Percent);

        public async Task<SharedGattBatterySnapshot> ReadDeviceBatteryAsync(ConnectedDevice device)
        {
            Reads.Add(device.BluetoothAddress);
            if (BeforeReturn != null)
            {
                await BeforeReturn();
            }

            return Result;
        }

        public void ObserveConnections(IReadOnlyList<ConnectedDevice> devices)
        {
        }
    }
}
