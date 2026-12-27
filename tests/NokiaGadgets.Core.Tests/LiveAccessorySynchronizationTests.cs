using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;

namespace NokiaGadgets.Core.Tests;

public sealed class LiveAccessorySynchronizationTests : IAsyncLifetime
{
    private const string Address = "F0:65:DD:8F:EE:F5";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-live-" + Guid.NewGuid().ToString("N"));
    private SqliteDeviceStore _store = null!;
    private DeviceCatalogService _catalog = null!;
    private AccessoryChangeCoordinator _coordinator = null!;
    private readonly List<ConnectedDevice> _changes = new();

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_folder);
        _store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"));
        _catalog = new DeviceCatalogService(new Scanner(), _store);
        await _store.SaveAsync(new[] { ConnectedDevice.Create(Address, "Nokia BH-121", false) });
        _coordinator = new AccessoryChangeCoordinator(
            _catalog,
            new AccessoryNotificationService(new Snapshots(), new Settings(), new Toasts()),
            new FileAccessoryNotificationLock(Path.Combine(_folder, "notifications.lock")),
            new AccessoryChangeCoordinatorOptions
            {
                NotificationsEnabled = () => false,
                Changed = _changes.Add
            });
    }

    public Task DisposeAsync()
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

        return Task.CompletedTask;
    }

    [Fact]
    public async Task Current_snapshot_updates_connection_without_a_queued_event()
    {
        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, true, 80, false));

        var device = (await _catalog.FindAsync(Address))!;
        Assert.True(device.IsConnected);
        Assert.Equal(80, device.BatteryPercent);
        Assert.Single(_changes);

        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, true, 80, false));
        Assert.Single(_changes);

        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, false, null, false));
        device = (await _catalog.FindAsync(Address))!;
        Assert.False(device.IsConnected);
        Assert.Null(device.BatteryPercent);
    }

    [Fact]
    public async Task Battery_changes_update_connected_device_and_preserve_zero()
    {
        await _store.UpdateAsync(ConnectedDevice.Create(Address, "Edifier W820BT", true, 80));

        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, true, 0, true));

        var device = (await _catalog.FindAsync(Address))!;
        Assert.Equal(0, device.BatteryPercent);
        Assert.True(device.IsCharging);

        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, true, null, null));
        device = (await _catalog.FindAsync(Address))!;
        Assert.Equal(0, device.BatteryPercent);

        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, true, 40, false));
        device = (await _catalog.FindAsync(Address))!;
        Assert.Equal(40, device.BatteryPercent);
        Assert.False(device.IsCharging);
    }

    [Fact]
    public async Task Stale_snapshot_does_not_restore_deleted_device()
    {
        await _store.HideAsync(Address);

        await SynchronizeAsync(new AccessoryLiveSnapshot(Address, true, 50, false));

        Assert.True(await _catalog.IsHiddenAsync(Address));
        Assert.Empty(await _catalog.LoadListingAsync());
        Assert.Empty(_changes);
    }

    [Fact]
    public void Listing_tracker_detects_changes_written_by_background_tasks()
    {
        var tracker = new LiveListingTracker();
        var disconnected = DeviceTileFactory.Create(new[] { ConnectedDevice.Create(Address, "Nokia BH-121", false) });
        var connected = DeviceTileFactory.Create(new[] { ConnectedDevice.Create(Address, "Nokia BH-121", true, 0) });

        Assert.False(tracker.Observe(disconnected));
        Assert.False(tracker.Observe(disconnected));
        Assert.True(tracker.Observe(connected));
        Assert.False(tracker.Observe(connected));
        Assert.True(tracker.Observe(Array.Empty<DeviceTile>()));
    }

    private Task SynchronizeAsync(params AccessoryLiveSnapshot[] snapshots)
    {
        return _coordinator.SynchronizeLiveAsync(
            () => Task.FromResult<IReadOnlyList<AccessoryLiveSnapshot>>(snapshots),
            AccessoryChangeSources.Foreground);
    }

    private sealed class Scanner : IBluetoothScanner
    {
        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() =>
            Task.FromResult<IReadOnlyList<ConnectedDevice>>(Array.Empty<ConnectedDevice>());
    }

    private sealed class Snapshots : IAccessorySnapshotStore
    {
        private AccessoryMonitorState _state = AccessoryMonitorState.Empty;
        public AccessoryMonitorState Load() => _state;
        public void Save(AccessoryMonitorState state) => _state = state;
    }

    private sealed class Settings : IDeviceNotificationSettings
    {
        public string Read(string bluetoothAddress, string optionId, string fallback) => fallback;
        public void Save(string bluetoothAddress, string optionId, string value) { }
    }

    private sealed class Toasts : IAccessoryToastSink
    {
        public void Show(string title, string body, string iconUri, string launchArguments, bool silent = false, string? audioUri = null) { }
    }
}
