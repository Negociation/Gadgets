using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryLiveConnectionTests : IDisposable
{
    private const string Bh121Address = "F0:65:DD:8F:EE:F5";
    private readonly string _databasePath;

    public AccessoryLiveConnectionTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-live-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task A_disconnect_notice_marks_the_stored_accessory_disconnected_without_scanning()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();
        scanner.ScanCount = 0;

        var updated = await catalog.ApplyConnectionChangeAsync(
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false));
        var stored = await catalog.FindAsync(Bh121Address);
        var tiles = await catalog.LoadListingAsync();

        Assert.True(updated);
        Assert.Equal(0, scanner.ScanCount);
        Assert.NotNull(stored);
        Assert.False(stored!.IsConnected);
        Assert.Null(stored.BatteryPercent);
        Assert.False(Assert.Single(tiles).IsConnected);
    }

    [Fact]
    public async Task A_connect_notice_updates_connection_and_battery_without_scanning()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();
        scanner.ScanCount = 0;

        var updated = await catalog.ApplyConnectionChangeAsync(
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 64));
        var stored = await catalog.FindAsync(Bh121Address);

        Assert.True(updated);
        Assert.Equal(0, scanner.ScanCount);
        Assert.NotNull(stored);
        Assert.True(stored!.IsConnected);
        Assert.Equal(64, stored.BatteryPercent);
    }

    [Fact]
    public async Task A_notice_for_an_unknown_address_does_not_change_the_listing()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();

        var updated = await catalog.ApplyConnectionChangeAsync(
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", isConnected: false));
        var stored = await catalog.FindAsync(Bh121Address);

        Assert.False(updated);
        Assert.NotNull(stored);
        Assert.True(stored!.IsConnected);
        Assert.Equal(80, stored.BatteryPercent);
    }

    [Fact]
    public async Task A_live_connect_during_refresh_is_not_overwritten_by_the_stale_scan()
    {
        var scanner = new DelayedBluetoothScanner(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await store.InitializeAsync();
        await store.SaveAsync(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });

        var refresh = catalog.RefreshAsync();
        await scanner.ScanStarted.Task;
        await catalog.ApplyConnectionChangeAsync(
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 64));
        scanner.FinishScan.SetResult(true);
        var tiles = await refresh;
        var stored = await catalog.FindAsync(Bh121Address);

        Assert.NotNull(stored);
        Assert.True(stored!.IsConnected);
        Assert.Equal(64, stored.BatteryPercent);
        Assert.True(Assert.Single(tiles).IsConnected);
    }

    [Fact]
    public void The_monitor_stays_alive_while_the_app_ui_is_open()
    {
        Assert.True(MonitorKeepAlivePolicy.ShouldKeepRunning(
            backgroundEnabled: false,
            autoWizardEnabled: false,
            uiOpen: true));
        Assert.False(MonitorKeepAlivePolicy.ShouldKeepRunning(
            backgroundEnabled: false,
            autoWizardEnabled: false,
            uiOpen: false));
    }

    [Fact]
    public void An_open_app_ui_still_launches_the_monitor_when_background_access_is_denied()
    {
        Assert.True(MonitorKeepAlivePolicy.ShouldLaunchDesktopMonitor(
            backgroundEnabled: true,
            backgroundAllowed: false,
            autoWizardEnabled: false,
            uiOpen: true));
        Assert.False(MonitorKeepAlivePolicy.ShouldLaunchDesktopMonitor(
            backgroundEnabled: true,
            backgroundAllowed: false,
            autoWizardEnabled: false,
            uiOpen: false));
        Assert.True(MonitorKeepAlivePolicy.ShouldLaunchDesktopMonitor(
            backgroundEnabled: false,
            backgroundAllowed: false,
            autoWizardEnabled: false,
            uiOpen: true));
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

    private sealed class CountingBluetoothScanner : IBluetoothScanner
    {
        private readonly IReadOnlyList<ConnectedDevice> _devices;

        public CountingBluetoothScanner(IReadOnlyList<ConnectedDevice> devices) => _devices = devices;

        public int ScanCount { get; set; }

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            ScanCount++;
            return Task.FromResult(_devices);
        }
    }

    private sealed class DelayedBluetoothScanner : IBluetoothScanner
    {
        private readonly IReadOnlyList<ConnectedDevice> _devices;

        public DelayedBluetoothScanner(IReadOnlyList<ConnectedDevice> devices) => _devices = devices;

        public TaskCompletionSource<bool> ScanStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> FinishScan { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            ScanStarted.SetResult(true);
            await FinishScan.Task.ConfigureAwait(false);
            return _devices;
        }
    }
}
