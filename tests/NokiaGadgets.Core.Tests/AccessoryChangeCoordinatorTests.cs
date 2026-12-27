using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryChangeCoordinatorTests : IAsyncLifetime
{
    private const string Address = "F0:65:DD:8F:EE:F5";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-coordinator-" + Guid.NewGuid().ToString("N"));
    private readonly Snapshots _snapshots = new();
    private readonly Toasts _toasts = new();
    private SqliteDeviceStore _store = null!;
    private DeviceCatalogService _catalog = null!;

    private string LocalEvents => Path.Combine(_folder, "local");
    private string MailboxEvents => Path.Combine(_folder, "mailbox");

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(LocalEvents);
        Directory.CreateDirectory(MailboxEvents);
        _store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"));
        _catalog = new DeviceCatalogService(new Scanner(), _store);
        await _store.SaveAsync(new[] { ConnectedDevice.Create(Address, "Nokia BH-121", false) });
        Notifications().Observe(new[] { ConnectedDevice.Create(Address, "Nokia BH-121", false) });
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
    public async Task Closed_app_processes_connection_and_rapid_disconnection_in_order()
    {
        WriteEvent(MailboxEvents, 1, "connected");
        WriteEvent(MailboxEvents, 2, "disconnected");
        WriteEvent(LocalEvents, 3, "connected");
        WriteEvent(MailboxEvents, 3, "connected");
        WriteEvent(LocalEvents, 4, "disconnected");

        var processed = await Create().ProcessEventsAsync(AccessoryChangeSources.OemTrigger);

        Assert.Equal(4, processed);
        Assert.Equal(
            new[]
            {
                "Nokia BH-121 conectado.",
                "Nokia BH-121 desconectado.",
                "Nokia BH-121 conectado.",
                "Nokia BH-121 desconectado."
            },
            _toasts.Bodies);
        Assert.False((await _catalog.FindAsync(Address))!.IsConnected);
        Assert.Equal(0, await Create().ProcessEventsAsync(AccessoryChangeSources.Timer));
    }

    [Fact]
    public async Task List_details_resume_and_background_emit_each_event_once()
    {
        WriteEvent(LocalEvents, 1, "connected");
        var stale = new[] { ConnectedDevice.Create(Address, "Nokia BH-121", false) };

        await Task.WhenAll(
            Create().ObserveSnapshotAsync(stale, AccessoryChangeSources.List),
            Create().ObserveSnapshotAsync(stale, AccessoryChangeSources.Details),
            Create().ProcessEventsAsync(AccessoryChangeSources.Foreground),
            Create().ProcessEventsAsync(AccessoryChangeSources.OemTrigger),
            Create().ObserveSnapshotAsync(stale, AccessoryChangeSources.Timer));

        Assert.Equal(new[] { "Nokia BH-121 conectado." }, _toasts.Bodies);

        WriteEvent(LocalEvents, 2, "disconnected");
        await Create().ProcessEventsAsync(AccessoryChangeSources.OemTrigger);
        await Create().ObserveSnapshotAsync(stale, AccessoryChangeSources.List);
        Assert.Equal(new[] { "Nokia BH-121 conectado.", "Nokia BH-121 desconectado." }, _toasts.Bodies);
    }

    [Fact]
    public async Task Incomplete_event_is_retried_before_later_events()
    {
        File.WriteAllText(Path.Combine(LocalEvents, "00000001.evt"), "seq|1\nevent|connected\n");
        WriteEvent(LocalEvents, 2, "disconnected");

        Assert.Equal(0, await Create().ProcessEventsAsync(AccessoryChangeSources.Foreground));

        WriteEvent(MailboxEvents, 1, "connected");
        Assert.Equal(2, await Create().ProcessEventsAsync(AccessoryChangeSources.Foreground));
        Assert.Equal(2, _toasts.Bodies.Count);
    }

    [Fact]
    public async Task First_queued_connection_notifies_without_a_previous_baseline()
    {
        _snapshots.State = AccessoryMonitorState.Empty;
        WriteEvent(LocalEvents, 1, "connected");

        await Create().ProcessEventsAsync(AccessoryChangeSources.OemTrigger);

        Assert.Equal(new[] { "Nokia BH-121 conectado." }, _toasts.Bodies);
    }

    [Fact]
    public async Task New_connected_mobile_device_is_added_and_hidden_device_is_ignored()
    {
        const string other = "AA:BB:CC:DD:EE:01";
        WriteEvent(LocalEvents, 1, "connected", other);
        await Create().ProcessEventsAsync(AccessoryChangeSources.OemTrigger);
        Assert.True((await _catalog.FindAsync(other))!.IsConnected);

        await _store.HideAsync(Address);
        WriteEvent(LocalEvents, 2, "connected");
        await Create().ProcessEventsAsync(AccessoryChangeSources.OemTrigger);
        Assert.Single(_toasts.Bodies);
    }

    [Fact]
    public async Task Desktop_change_updates_catalog_and_respects_disabled_notifications()
    {
        var desktop = Create(mobile: false, enabled: false);
        var applied = await desktop.DispatchAsync(
            new AccessoryChangeNotice(Address, "Nokia BH-121", true, 50),
            AccessoryChangeSources.DesktopMonitor);

        Assert.True(applied);
        Assert.True((await _catalog.FindAsync(Address))!.IsConnected);
        Assert.Empty(_toasts.Bodies);

        await Create(mobile: false).DispatchAsync(
            new AccessoryChangeNotice(Address, "Nokia BH-121", false, null),
            AccessoryChangeSources.DesktopMonitor);
        await Create(mobile: false).DispatchAsync(
            new AccessoryChangeNotice(Address, "Nokia BH-121", true, 50),
            AccessoryChangeSources.DesktopMonitor);
        Assert.Equal(new[] { "Nokia BH-121 conectado." }, _toasts.Bodies);
    }

    [Fact]
    public void Modern_mobile_uses_device_hub_disconnection()
    {
        var scanned = ConnectedDevice.Create(Address, "Edifier W820BT", true, 60);
        var file = DeviceHubDeviceFile.TryParse("btaddress|" + Address + "\nstate|BDS_PAIRED\n")!;

        var merged = DeviceHubBatteryMerge.ApplyAuthoritative(new[] { scanned }, new[] { file });

        Assert.False(merged[0].IsConnected);
        Assert.Null(merged[0].BatteryPercent);
    }

    [Fact]
    public void Connection_toasts_share_a_tag_per_device()
    {
        var connected = AccessoryToastIdentity.Create(AccessoryToastFactory.LaunchArguments(Address), "Nokia BH-121 conectado.");
        var disconnected = AccessoryToastIdentity.Create(AccessoryToastFactory.LaunchArguments(Address), "Nokia BH-121 desconectado.");
        var other = AccessoryToastIdentity.Create(AccessoryToastFactory.LaunchArguments("AA:BB:CC:DD:EE:01"), "Outro conectado.");

        Assert.NotNull(connected);
        Assert.Equal(connected!.Tag, disconnected!.Tag);
        Assert.NotEqual(connected.Tag, other!.Tag);
        Assert.True(connected.Tag.Length <= 16);
        Assert.Equal("accessory-connection", connected.Group);
    }

    private AccessoryChangeCoordinator Create(bool mobile = true, bool enabled = true)
    {
        var options = new AccessoryChangeCoordinatorOptions
        {
            NotificationsEnabled = () => enabled,
            Events = mobile
                ? new DeviceHubEventQueue(
                    new[] { LocalEvents, MailboxEvents },
                    Path.Combine(_folder, "cursor.txt"))
                : null,
            AddUnknownDevices = mobile
        };
        return new AccessoryChangeCoordinator(
            _catalog,
            Notifications(),
            new FileAccessoryNotificationLock(Path.Combine(_folder, "notifications.lock")),
            options);
    }

    private AccessoryNotificationService Notifications() => new(_snapshots, new Settings(), _toasts);

    private static void WriteEvent(string folder, int sequence, string kind, string address = Address)
    {
        var connected = kind != "disconnected";
        File.WriteAllText(
            Path.Combine(folder, sequence.ToString("X8") + ".evt"),
            $"seq|{sequence}\nevent|{kind}\ntime|01DC000000000000\nbtaddress|{address.Replace(":", "")}\n"
            + $"name|Nokia BH-121\nstate|{(connected ? "BDS_CONNECTED" : "BDS_PAIRED")}\nchargingstatus|0\nend|1\n");
    }

    private sealed class Scanner : IBluetoothScanner
    {
        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() =>
            Task.FromResult<IReadOnlyList<ConnectedDevice>>(Array.Empty<ConnectedDevice>());
    }

    private sealed class Snapshots : IAccessorySnapshotStore
    {
        public AccessoryMonitorState State { get; set; } = AccessoryMonitorState.Empty;
        public AccessoryMonitorState Load() => State;
        public void Save(AccessoryMonitorState state) => State = state;
    }

    private sealed class Settings : IDeviceNotificationSettings
    {
        public string Read(string bluetoothAddress, string optionId, string fallback) =>
            optionId == DeviceNotificationCatalog.ConnectOptionId
                ? DeviceNotificationCatalog.ShowNotificationChoice
                : fallback;

        public void Save(string bluetoothAddress, string optionId, string value)
        {
        }
    }

    private sealed class Toasts : IAccessoryToastSink
    {
        private readonly List<string> _bodies = new();

        public List<string> Bodies
        {
            get
            {
                lock (_bodies)
                {
                    return _bodies.ToList();
                }
            }
        }

        public void Show(string title, string body, string iconUri, string launchArguments, bool silent = false, string? audioUri = null)
        {
            lock (_bodies)
            {
                _bodies.Add(body);
            }
        }
    }
}
