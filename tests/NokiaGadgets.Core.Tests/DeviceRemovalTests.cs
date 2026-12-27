using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceRemovalTests : IDisposable
{
    private const string Address = "60:F4:3A:B4:9A:6F";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-remove-" + Guid.NewGuid().ToString("N"));
    private readonly Scanner _scanner = new();
    private readonly DeviceCatalogService _catalog;

    public DeviceRemovalTests()
    {
        Batteries_V2.Init();
        Directory.CreateDirectory(_folder);
        _catalog = new DeviceCatalogService(_scanner, new SqliteDeviceStore(Path.Combine(_folder, "devices.db"), _ => { }));
    }

    [Fact]
    public async Task Removing_a_bluetooth_device_deletes_it_before_closing_its_connection()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        var disconnected = new List<string>();

        var error = await DeviceRemoval.RemoveAsync(_catalog, Address, async address =>
        {
            Assert.True(await _catalog.IsHiddenAsync(address));
            disconnected.Add(address);
        });

        Assert.Null(error);
        Assert.Equal(new[] { Address }, disconnected);
        Assert.True(await _catalog.IsHiddenAsync(Address));

        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", false) };
        await _catalog.RefreshAsync();
        Assert.True(await _catalog.IsHiddenAsync(Address));

        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        Assert.False(await _catalog.IsHiddenAsync(Address));
    }

    [Fact]
    public async Task Confirmed_removal_disconnect_allows_reconnection_without_another_disconnected_scan()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();

        var error = await DeviceRemoval.RemoveAsync(_catalog, Address, _ => Task.CompletedTask);

        Assert.Null(error);
        Assert.True(await _catalog.IsHiddenAsync(Address));

        // Device Hub can still report the previous connection immediately after removal.
        Assert.Empty(await _catalog.RefreshAsync());
        Assert.True(await _catalog.IsHiddenAsync(Address));

        await ElapseRemovalSettlingPeriodAsync();

        // The app was suspended while the user reconnected the device in Bluetooth settings.
        var store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"), _ => { });
        var reopened = new DeviceCatalogService(_scanner, store);
        var tiles = await reopened.RefreshAsync();

        Assert.Single(tiles);
        Assert.False(await reopened.IsHiddenAsync(Address));
        Assert.Contains(Address, await reopened.LoadPendingSetupAsync());
        var history = Assert.Single(await reopened.LoadDeletedDevicesAsync());
        Assert.NotNull(history.RestoredRecordId);
    }

    [Fact]
    public async Task Confirmed_removal_disconnect_keeps_a_still_disconnected_device_removed()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        await DeviceRemoval.RemoveAsync(_catalog, Address, _ => Task.CompletedTask);
        await ElapseRemovalSettlingPeriodAsync();

        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", false) };
        Assert.Empty(await _catalog.RefreshAsync());
        Assert.True(await _catalog.IsHiddenAsync(Address));
    }

    [Fact]
    public async Task Failed_removal_disconnect_keeps_the_device_removed_after_the_settling_period()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        await DeviceRemoval.RemoveAsync(_catalog, Address, _ => throw new InvalidOperationException("still connected"));
        await ElapseRemovalSettlingPeriodAsync();

        Assert.Empty(await _catalog.RefreshAsync());
        Assert.True(await _catalog.IsHiddenAsync(Address));
    }

    [Fact]
    public async Task Device_paired_again_after_observed_unpairing_returns_even_when_disconnected()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        await DeviceRemoval.RemoveAsync(_catalog, Address, _ => Task.CompletedTask);

        _scanner.Devices = Array.Empty<ConnectedDevice>();
        Assert.Empty(await _catalog.RefreshAsync());

        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", false) };
        Assert.Single(await _catalog.RefreshAsync());
        Assert.False(await _catalog.IsHiddenAsync(Address));
    }

    [Fact]
    public async Task Upgrade_restores_connected_device_removed_by_previous_version()
    {
        _scanner.Devices = new[]
        {
            ConnectedDevice.Create(Address, "EDIFIER W820BT", true),
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", true)
        };
        await _catalog.RefreshAsync();
        await _catalog.HideAsync(Address);
        await _catalog.HideAsync("90:59:AF:15:11:BF");

        var database = Path.Combine(_folder, "devices.db");
        var connection = new SQLite.SQLiteAsyncConnection(database);
        await connection.ExecuteAsync("ALTER TABLE deleted_devices DROP COLUMN RemovalDisconnectedAtUtc");
        await connection.ExecuteAsync("ALTER TABLE deleted_devices DROP COLUMN UnpairedAfterDeletion");
        await connection.CloseAsync();

        _scanner.Devices = new[]
        {
            ConnectedDevice.Create(Address, "EDIFIER W820BT", true),
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", false)
        };
        var upgraded = new DeviceCatalogService(_scanner, new SqliteDeviceStore(database, _ => { }));
        var tiles = await upgraded.RefreshAsync();

        Assert.Single(tiles);
        Assert.False(await upgraded.IsHiddenAsync(Address));
        Assert.True(await upgraded.IsHiddenAsync("90:59:AF:15:11:BF"));
    }

    [Fact]
    public void Mobile_listing_refreshes_when_returning_from_bluetooth_settings()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "AGENTS.md")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var app = File.ReadAllText(Path.Combine(root!.FullName, "src", "NokiaGadgets.Uwp", "App.xaml.cs"));
        var page = File.ReadAllText(Path.Combine(root.FullName, "src", "NokiaGadgets.Uwp", "Views", "DevicesPage.xaml.cs"));

        Assert.Contains("ReturnedToForeground", app);
        Assert.Contains("App.ReturnedToForeground += OnReturnedToForeground", page);
        Assert.Contains("App.ReturnedToForeground -= OnReturnedToForeground", page);
        var handler = page.IndexOf("private async void OnReturnedToForeground", StringComparison.Ordinal);
        Assert.True(handler >= 0);
        Assert.Contains("ViewModel.RefreshAsync()", page.Substring(handler, Math.Min(1200, page.Length - handler)));
    }

    private async Task ElapseRemovalSettlingPeriodAsync()
    {
        var connection = new SQLite.SQLiteAsyncConnection(Path.Combine(_folder, "devices.db"));
        var rows = await connection.Table<DeletedDeviceRow>().ToListAsync();
        foreach (var row in rows)
        {
            if (row.RemovalDisconnectedAtUtc.HasValue)
            {
                row.RemovalDisconnectedAtUtc = DateTime.UtcNow - SqliteDeviceStore.RemovalSettlingPeriod - TimeSpan.FromSeconds(1);
                await connection.UpdateAsync(row);
            }
        }

        await connection.CloseAsync();
    }

    [Fact]
    public async Task Failed_disconnection_keeps_the_device_removed_and_reports_the_error()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        var failure = new InvalidOperationException("still connected");

        var error = await DeviceRemoval.RemoveAsync(_catalog, Address, _ => throw failure);

        Assert.Same(failure, error);
        await _catalog.RefreshAsync();
        Assert.True(await _catalog.IsHiddenAsync(Address));
    }

    [Theory]
    [InlineData("NFC:1234")]
    [InlineData("AUDIO:35524175C48927FF")]
    public async Task Removing_non_bluetooth_devices_does_not_disconnect_bluetooth(string address)
    {
        var called = false;

        var error = await DeviceRemoval.RemoveAsync(_catalog, address, _ =>
        {
            called = true;
            return Task.CompletedTask;
        });

        Assert.Null(error);
        Assert.False(called);
        Assert.True(await _catalog.IsHiddenAsync(address));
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

    private sealed class Scanner : IBluetoothScanner
    {
        public IReadOnlyList<ConnectedDevice> Devices { get; set; } = Array.Empty<ConnectedDevice>();

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() => Task.FromResult(Devices);
    }
}
