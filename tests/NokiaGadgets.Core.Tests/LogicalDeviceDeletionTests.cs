using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class LogicalDeviceDeletionTests : IDisposable
{
    private const string Address = "60:F4:3A:B4:9A:6F";
    private const string Other = "F0:65:DD:8F:EE:F5";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-delete-" + Guid.NewGuid().ToString("N"));
    private readonly Scanner _scanner = new();
    private readonly List<string> _cleared = new();
    private readonly SqliteDeviceStore _store;
    private readonly DeviceCatalogService _catalog;

    public LogicalDeviceDeletionTests()
    {
        Batteries_V2.Init();
        Directory.CreateDirectory(_folder);
        _store = new SqliteDeviceStore(Database, _cleared.Add);
        _catalog = new DeviceCatalogService(_scanner, _store);
    }

    private string Database => Path.Combine(_folder, "devices.db");

    [Fact]
    public async Task Deleting_connected_device_archives_it_and_resets_its_data()
    {
        var locations = new SqliteLastKnownLocationStore(Database);
        var reminders = new SqliteTreasureTagReminderStore(Database);
        _scanner.Devices = new[] { Device(true, 70), ConnectedDevice.Create(Other, "Nokia BH-121", true) };
        await _catalog.RefreshAsync();
        await _catalog.SetPinnedAsync(Address, true);
        await _catalog.SetPinnedAsync(Other, true);
        await _catalog.SetOobeCompletedAsync(Address, true);
        await locations.SaveAsync(new LastKnownLocation(Address, 1, 2, "Casa", DateTime.UtcNow));
        await reminders.SaveAsync(new TreasureTagReminderSelection(Address, TreasureTagReminderIconKind.Default, null));

        await _catalog.HideAsync(Address);

        Assert.Null(await _catalog.FindAsync(Address));
        Assert.True(await _catalog.IsHiddenAsync(Address));
        Assert.False(await _catalog.IsPinnedAsync(Address));
        Assert.True(await _catalog.IsPinnedAsync(Other));
        Assert.False(await _catalog.IsOobeCompletedAsync(Address));
        Assert.Null(await locations.LoadAsync(Address));
        Assert.Null(await reminders.LoadAsync(Address));
        Assert.Equal(new[] { Address }, _cleared);
        var history = Assert.Single(await _store.LoadDeletedDevicesAsync());
        Assert.Equal(Address, history.BluetoothAddress);
        Assert.Equal("EDIFIER W820BT", history.Name);
        Assert.True(history.IsDeleted);
    }

    [Fact]
    public async Task Connected_deleted_device_returns_only_after_disconnecting_and_reconnecting()
    {
        _scanner.Devices = new[] { Device(true, 70) };
        await _catalog.RefreshAsync();
        await _catalog.SetOobeCompletedAsync(Address, true);
        await _catalog.HideAsync(Address);

        Assert.Empty(await _catalog.RefreshAsync());
        await _store.UpdateAsync(Device(true, 60));
        await _store.SaveAsync(new[] { Device(true, 60) });
        Assert.Null(await _catalog.FindAsync(Address));

        _scanner.Devices = new[] { Device(false) };
        Assert.Empty(await _catalog.RefreshAsync());
        Assert.Empty(await _catalog.LoadPendingSetupAsync());

        _scanner.Devices = new[] { Device(true) };
        var reopened = new DeviceCatalogService(_scanner, new SqliteDeviceStore(Database, _cleared.Add));
        var tiles = await reopened.RefreshAsync();

        Assert.Single(tiles);
        var restored = await reopened.FindAsync(Address);
        Assert.NotNull(restored);
        Assert.True(restored!.IsConnected);
        Assert.Null(restored.BatteryPercent);
        Assert.False(await reopened.IsOobeCompletedAsync(Address));
        Assert.Equal(new[] { Address }, await reopened.LoadPendingSetupAsync());

        await reopened.MarkSetupShownAsync(Address);
        Assert.Empty(await reopened.LoadPendingSetupAsync());

        await reopened.HideAsync(Address);
        var history = await _store.LoadDeletedDevicesAsync();
        Assert.Equal(2, history.Count);
        Assert.NotEqual(history[0].Id, history[1].Id);
    }

    [Fact]
    public async Task Unpaired_device_that_is_paired_again_returns_as_new()
    {
        _scanner.Devices = new[] { Device(true) };
        await _catalog.RefreshAsync();
        await _catalog.HideAsync(Address);

        _scanner.Devices = Array.Empty<ConnectedDevice>();
        await _catalog.RefreshAsync();
        Assert.True(await _catalog.IsHiddenAsync(Address));

        _scanner.Devices = new[] { Device(true) };
        await _catalog.RefreshAsync();

        Assert.False(await _catalog.IsHiddenAsync(Address));
        Assert.Contains(Address, await _catalog.LoadPendingSetupAsync());
    }

    [Fact]
    public async Task Scan_started_before_deletion_does_not_change_the_deleted_device()
    {
        _scanner.Devices = new[] { Device(true) };
        await _catalog.RefreshAsync();
        _scanner.DuringScan = async () =>
        {
            _scanner.DuringScan = null;
            await _catalog.HideAsync(Address);
        };
        _scanner.Devices = new[] { Device(false) };

        await _catalog.RefreshAsync();
        _scanner.Devices = new[] { Device(true) };
        await _catalog.RefreshAsync();

        Assert.True(await _catalog.IsHiddenAsync(Address));
        Assert.Null(await _catalog.FindAsync(Address));
    }

    [Fact]
    public async Task Stale_scan_preserves_a_device_restored_by_another_process()
    {
        _scanner.Devices = new[] { Device(false) };
        await _catalog.RefreshAsync();
        await _catalog.HideAsync(Address);
        var other = new SqliteDeviceStore(Database, _cleared.Add);
        _scanner.DuringScan = async () =>
        {
            _scanner.DuringScan = null;
            await other.ObserveDeletedDeviceAsync(Device(true));
        };

        await _catalog.RefreshAsync();

        var restored = await _catalog.FindAsync(Address);
        Assert.NotNull(restored);
        Assert.True(restored!.IsConnected);
    }

    [Fact]
    public async Task Previously_hidden_devices_migrate_and_return_with_new_setup()
    {
        var connection = new SQLite.SQLiteAsyncConnection(Database);
        await connection.CreateTableAsync<DeviceRow>();
        await connection.CreateTableAsync<HiddenDeviceRow>();
        await connection.CreateTableAsync<DeviceOobeRow>();
        await connection.InsertAsync(new DeviceRow { BluetoothAddress = Address, Name = "EDIFIER W820BT", IsConnected = true });
        await connection.InsertAsync(new HiddenDeviceRow { BluetoothAddress = Address });
        await connection.InsertAsync(new DeviceOobeRow { BluetoothAddress = Address, Completed = 1 });

        Assert.Empty(await _catalog.LoadListingAsync());
        Assert.Single(await _store.LoadDeletedDevicesAsync());
        Assert.Contains(Address, _cleared);

        _scanner.Devices = new[] { Device(true) };
        Assert.Single(await _catalog.RefreshAsync());
        Assert.False(await _catalog.IsOobeCompletedAsync(Address));
        Assert.Contains(Address, await _catalog.LoadPendingSetupAsync());
    }

    [Fact]
    public async Task Manual_pairing_restores_deleted_device()
    {
        _scanner.Devices = new[] { Device(true) };
        await _catalog.RefreshAsync();
        await _catalog.HideAsync(Address);

        await _catalog.AddManuallyAsync(Device(false));

        Assert.False(await _catalog.IsHiddenAsync(Address));
        Assert.NotNull(await _catalog.FindAsync(Address));
        Assert.Contains(Address, await _catalog.LoadPendingSetupAsync());
    }

    [Fact]
    public async Task Nfc_and_wired_devices_return_only_on_new_contact_or_connection()
    {
        var nfc = new NfcAccessory("123", "dt910", "Nokia DT-910", AccessoryKind.Dt910);
        var wired = ConnectedDevice.Create("AUDIO:HEADSET", "Headset", true, audioLink: AudioLink.Wired);
        await _store.SaveNfcAccessoryAsync(nfc);
        _scanner.Devices = new[] { wired };
        await _catalog.RefreshAsync();

        await _catalog.HideAsync(nfc.DeviceId);
        await _catalog.HideAsync(wired.BluetoothAddress);
        Assert.Empty(await _store.LoadNfcAccessoriesAsync());
        Assert.Empty(await _catalog.RefreshAsync());

        await _store.SaveNfcAccessoryAsync(nfc);
        _scanner.Devices = new[] { wired.WithConnection(false) };
        await _catalog.RefreshAsync();
        _scanner.Devices = new[] { wired };
        await _catalog.RefreshAsync();

        Assert.NotNull(await _catalog.FindAsync(nfc.DeviceId));
        Assert.NotNull(await _catalog.FindAsync(wired.BluetoothAddress));
    }

    [Fact]
    public async Task Failed_save_rolls_back_and_keeps_previous_devices()
    {
        await _store.SaveAsync(new[] { Device(true) });
        var connection = new SQLite.SQLiteAsyncConnection(Database);
        await connection.ExecuteAsync(
            "CREATE TRIGGER fail_insert BEFORE INSERT ON devices WHEN NEW.Name = 'fail' BEGIN SELECT RAISE(ABORT, 'fail'); END;");

        await Assert.ThrowsAnyAsync<Exception>(() => _store.SaveAsync(new[]
        {
            ConnectedDevice.Create(Other, "fail", true)
        }));

        Assert.Equal(Address, Assert.Single(await _store.LoadAsync()).BluetoothAddress);
    }

    [Fact]
    public async Task Queued_events_restore_deleted_device_and_ignore_events_before_deletion()
    {
        var eventsFolder = Path.Combine(_folder, "events");
        Directory.CreateDirectory(eventsFolder);
        var queue = new DeviceHubEventQueue(new[] { eventsFolder }, Path.Combine(_folder, "cursor.txt"));
        _scanner.Devices = new[] { Device(true) };
        await _catalog.RefreshAsync();
        await _catalog.HideAsync(Address);

        var coordinator = new AccessoryChangeCoordinator(
            _catalog,
            new AccessoryNotificationService(new Snapshots(), new Settings(), new Toasts()),
            new FileAccessoryNotificationLock(Path.Combine(_folder, "lock")),
            new AccessoryChangeCoordinatorOptions { Events = queue, AddUnknownDevices = true });

        var before = DateTimeOffset.UtcNow.AddMinutes(-1);
        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        WriteEvent(eventsFolder, 1, "disconnected", before);
        WriteEvent(eventsFolder, 2, "connected", before);
        await coordinator.ProcessEventsAsync(AccessoryChangeSources.OemTrigger);
        Assert.True(await _catalog.IsHiddenAsync(Address));

        WriteEvent(eventsFolder, 3, "disconnected", after);
        await coordinator.ProcessEventsAsync(AccessoryChangeSources.OemTrigger);
        Assert.True(await _catalog.IsHiddenAsync(Address));

        WriteEvent(eventsFolder, 4, "connected", after.AddSeconds(1));
        await coordinator.ProcessEventsAsync(AccessoryChangeSources.OemTrigger);

        Assert.False(await _catalog.IsHiddenAsync(Address));
        Assert.True((await _catalog.FindAsync(Address))!.IsConnected);
        Assert.Contains(Address, await _catalog.LoadPendingSetupAsync());
    }

    private static ConnectedDevice Device(bool connected, int? battery = null) =>
        ConnectedDevice.Create(Address, "EDIFIER W820BT", connected, battery);

    private static void WriteEvent(string folder, int sequence, string kind, DateTimeOffset time)
    {
        var state = kind == "connected" ? "BDS_CONNECTED" : "BDS_PAIRED";
        File.WriteAllText(
            Path.Combine(folder, sequence.ToString("X8") + ".evt"),
            $"seq|{sequence}\nevent|{kind}\ntime|{time.UtcDateTime.ToFileTimeUtc():X}\nbtaddress|60F43AB49A6F\n"
            + $"name|EDIFIER W820BT\nstate|{state}\nchargingstatus|0\nend|1\n");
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
        public Func<Task>? DuringScan { get; set; }

        public async Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            var result = Devices;
            if (DuringScan != null)
            {
                await DuringScan();
            }

            return result;
        }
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
