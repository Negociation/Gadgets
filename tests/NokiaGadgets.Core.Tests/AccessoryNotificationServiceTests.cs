using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryNotificationServiceTests
{
    private const string Bh121Address = "F0:65:DD:8F:EE:F5";

    [Fact]
    public void First_observation_records_the_baseline_without_showing_a_toast()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 21)
        });

        Assert.Empty(toasts.Items);
        Assert.True(store.Load().HasBaseline);
        Assert.Equal(21, store.Load().Devices[Bh121Address].BatteryPercent);
    }

    [Fact]
    public void Low_battery_toast_uses_the_persisted_baseline_after_the_process_restarts()
    {
        var store = new MemorySnapshotStore();
        var firstToasts = new RecordingToastSink();
        CreateService(store, firstToasts, ShowAllNotifications).Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 21)
        });

        var restartedToasts = new RecordingToastSink();
        CreateService(store, restartedToasts, ShowAllNotifications).Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 20)
        });

        var toast = Assert.Single(restartedToasts.Items);
        Assert.Equal("Nokia BH-121", toast.Title);
        Assert.Equal("A bateria de Nokia BH-121 está fraca (20%). Coloque para carregar.", toast.Body);
        Assert.Equal(AccessoryToastFactory.LaunchArguments(Bh121Address), toast.LaunchArguments);
        Assert.Equal(20, store.Load().Devices[Bh121Address].BatteryPercent);
    }

    [Fact]
    public void Draining_battery_raises_one_toast_per_step_with_the_current_level()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        foreach (var percent in new[] { 25, 20, 18, 15, 12, 10, 7, 5, 2 })
        {
            service.ObserveChange(
                ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: percent));
        }

        Assert.Equal(
            new[]
            {
                "A bateria de Nokia BH-121 está fraca (20%). Coloque para carregar.",
                "A bateria de Nokia BH-121 está fraca (15%). Coloque para carregar.",
                "A bateria de Nokia BH-121 está fraca (10%). Coloque para carregar.",
                "A bateria de Nokia BH-121 está fraca (5%). Coloque para carregar."
            },
            toasts.Items.Select(toast => toast.Body));
    }

    [Fact]
    public void Connecting_already_low_asks_to_charge_right_after_the_connect_toast()
    {
        var toasts = new RecordingToastSink();
        var service = CreateService(new MemorySnapshotStore(), toasts, ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: false));
        service.ObserveChange(Bh121(isConnected: true, percent: 12));

        Assert.Equal(
            new[] { "Nokia BH-121 conectado.", LowBody(12) },
            toasts.Items.Select(toast => toast.Body));
    }

    [Fact]
    public void Low_level_that_arrives_after_the_connection_still_asks_to_charge_once()
    {
        var toasts = new RecordingToastSink();
        var service = CreateService(new MemorySnapshotStore(), toasts, ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: false));
        service.ObserveChange(Bh121(isConnected: true));
        service.ObserveChange(Bh121(isConnected: true, percent: 12));
        service.ObserveChange(Bh121(isConnected: true, percent: 11));

        Assert.Equal(
            new[] { "Nokia BH-121 conectado.", LowBody(12) },
            toasts.Items.Select(toast => toast.Body));
    }

    [Fact]
    public void Missing_reading_keeps_the_last_level_of_the_connection()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: true, percent: 16));
        service.ObserveChange(Bh121(isConnected: true));
        service.ObserveChange(Bh121(isConnected: true, percent: 15));
        service.Observe(new[] { Bh121(isConnected: true) });
        service.ObserveChange(Bh121(isConnected: true, percent: 14));

        Assert.Equal(new[] { LowBody(15) }, toasts.Items.Select(toast => toast.Body));
        Assert.Equal(14, store.Load().Devices[Bh121Address].BatteryPercent);
    }

    [Fact]
    public void Reconnecting_while_still_low_asks_to_charge_again()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: true, percent: 12));
        service.ObserveChange(Bh121(isConnected: false));
        Assert.Null(store.Load().Devices[Bh121Address].BatteryPercent);
        service.ObserveChange(Bh121(isConnected: true, percent: 12));

        Assert.Equal(LowBody(12), toasts.Items[^1].Body);
    }

    private static ConnectedDevice Bh121(bool isConnected, int? percent = null)
    {
        return ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected, percent);
    }

    private static string LowBody(int percent)
    {
        return "A bateria de Nokia BH-121 está fraca (" + percent + "%). Coloque para carregar.";
    }

    [Fact]
    public void Low_battery_toast_stays_silent_when_the_device_choice_is_no_action()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, (_, optionId, fallback) =>
            optionId == DeviceNotificationCatalog.BatteryLowOptionId
                ? DeviceNotificationCatalog.NoActionChoice
                : fallback);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 21)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 20)
        });

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Connect_toast_follows_the_device_choice_after_the_baseline()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });

        var toast = Assert.Single(toasts.Items);
        Assert.Equal("Nokia BH-121", toast.Title);
        Assert.Equal("Nokia BH-121 conectado.", toast.Body);
    }

    [Fact]
    public void Disconnect_toast_follows_the_same_device_choice_after_the_baseline()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });

        var toast = Assert.Single(toasts.Items);
        Assert.Equal("Nokia BH-121", toast.Title);
        Assert.Equal("Nokia BH-121 desconectado.", toast.Body);
    }

    [Fact]
    public void Treasure_tag_disconnect_shows_only_the_left_behind_reminder_when_the_alert_is_active()
    {
        const string tagAddress = "AA:AA:AA:AA:AA:01";
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var alerts = new TreasureTagAlertCoordinator(
            new DelegateNotificationSettings((_, optionId, fallback) =>
                optionId == TreasureTagAlertPolicy.LinkLossOptionId ? "1" : fallback),
            toasts);
        var service = new AccessoryNotificationService(
            store,
            new DelegateNotificationSettings(ShowAllNotifications),
            toasts,
            alerts);

        service.Observe(new[]
        {
            ConnectedDevice.Create(tagAddress, "Treasure Tag", isConnected: true, batteryPercent: 81)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(tagAddress, "Treasure Tag", isConnected: false)
        });

        var toast = Assert.Single(toasts.Items);
        Assert.Equal("Treasure Tag", toast.Title);
        Assert.Equal("Você esqueceu Treasure Tag?", toast.Body);
    }

    [Fact]
    public void Treasure_tag_disconnect_stays_quiet_when_the_link_loss_alert_is_inactive()
    {
        const string tagAddress = "AA:AA:AA:AA:AA:01";
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var alerts = new TreasureTagAlertCoordinator(
            new DelegateNotificationSettings((_, optionId, fallback) =>
                optionId == TreasureTagAlertPolicy.LinkLossOptionId ? "0" : fallback),
            toasts);
        var service = new AccessoryNotificationService(
            store,
            new DelegateNotificationSettings(ShowAllNotifications),
            toasts,
            alerts);

        service.Observe(new[]
        {
            ConnectedDevice.Create(tagAddress, "Treasure Tag", isConnected: true, batteryPercent: 81)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(tagAddress, "Treasure Tag", isConnected: false)
        });

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Wireless_charger_does_not_raise_the_accessory_low_battery_toast()
    {
        const string chargerAddress = "5C:31:3E:3B:95:9D";
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.Observe(new[]
        {
            ConnectedDevice.Create(chargerAddress, "Wireless Charger", isConnected: true, batteryPercent: 21)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(chargerAddress, "Wireless Charger", isConnected: true, batteryPercent: 20)
        });

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Snapshot_codec_round_trips_the_persisted_monitor_state()
    {
        var state = new AccessoryMonitorState(
            hasBaseline: true,
            new Dictionary<string, AccessoryDeviceSnapshot>(StringComparer.OrdinalIgnoreCase)
            {
                [Bh121Address] = new AccessoryDeviceSnapshot(isConnected: true, batteryPercent: 20),
                ["5C:31:3E:3B:95:9D"] = new AccessoryDeviceSnapshot(isConnected: false, batteryPercent: null)
            });

        var restored = AccessoryMonitorStateCodec.Decode(AccessoryMonitorStateCodec.Encode(state));

        Assert.True(restored.HasBaseline);
        Assert.True(restored.Devices[Bh121Address].IsConnected);
        Assert.Equal(20, restored.Devices[Bh121Address].BatteryPercent);
        Assert.False(restored.Devices["5C:31:3E:3B:95:9D"].IsConnected);
        Assert.Null(restored.Devices["5C:31:3E:3B:95:9D"].BatteryPercent);
    }

    [Fact]
    public void Notification_setting_key_keeps_the_existing_local_settings_shape()
    {
        Assert.Equal(
            "device:F0:65:DD:8F:EE:F5:notify-on-battery-low",
            DeviceNotificationSettingsKey.For("f065dd8feef5", DeviceNotificationCatalog.BatteryLowOptionId));
    }

    [Fact]
    public void First_change_notice_records_the_baseline_without_showing_a_toast()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.ObserveChange(ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80));

        Assert.Empty(toasts.Items);
        Assert.True(store.Load().HasBaseline);
        Assert.True(store.Load().Devices[Bh121Address].IsConnected);
    }

    [Fact]
    public void Change_notice_connect_toast_follows_the_device_choice()
    {
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.ObserveChange(ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false));
        service.ObserveChange(ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80));

        var toast = Assert.Single(toasts.Items);
        Assert.Equal("Nokia BH-121 conectado.", toast.Body);
    }

    [Fact]
    public void Change_notice_keeps_the_other_stored_devices_in_the_snapshot()
    {
        const string chargerAddress = "5C:31:3E:3B:95:9D";
        var store = new MemorySnapshotStore();
        var toasts = new RecordingToastSink();
        var service = CreateService(store, toasts, ShowAllNotifications);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false),
            ConnectedDevice.Create(chargerAddress, "Wireless Charger", isConnected: true, batteryPercent: 90)
        });
        service.ObserveChange(ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 70));

        Assert.True(store.Load().Devices[chargerAddress].IsConnected);
        Assert.Equal(90, store.Load().Devices[chargerAddress].BatteryPercent);
        Assert.True(store.Load().Devices[Bh121Address].IsConnected);
    }

    [Fact]
    public void Change_notice_codec_round_trips_the_simple_monitor_metadata()
    {
        var encoded = AccessoryChangeNoticeCodec.Encode(
            new AccessoryChangeNotice(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 20));

        var decoded = AccessoryChangeNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Equal(Bh121Address, decoded!.BluetoothAddress);
        Assert.Equal("Nokia BH-121", decoded.Name);
        Assert.True(decoded.IsConnected);
        Assert.Equal(20, decoded.BatteryPercent);
    }

    [Fact]
    public void Monitor_schedule_points_to_the_desktop_extension_and_app_service()
    {
        Assert.Equal("NokiaGadgetsAccessoryMonitor", AccessoryMonitorSchedule.TaskName);
        Assert.Equal("NokiaGadgetsMonitorStartup", AccessoryMonitorSchedule.StartupTaskId);
        Assert.Equal("com.gadgethello.nokiegadgets.monitor", AccessoryMonitorSchedule.AppServiceName);
        Assert.Equal(@"Monitor\NokiaGadgets.Monitor.exe", AccessoryMonitorSchedule.FullTrustExecutable);
        Assert.Equal("accessory-changed", AccessoryMonitorSchedule.ChangeKind);
    }

    [Fact]
    public void Desktop_low_battery_uses_the_progress_toast_instead_of_the_text_toast()
    {
        var (service, toasts, progress) = CreateProgressService(ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: false));
        service.ObserveChange(Bh121(isConnected: true, percent: 12));

        Assert.Equal("Nokia BH-121 conectado.", Assert.Single(toasts.Items).Body);
        Assert.Equal(new[] { "show 12" }, progress.Events);
    }

    [Fact]
    public void Progress_toast_updates_silently_and_pops_again_only_on_the_next_step()
    {
        var (service, _, progress) = CreateProgressService(ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: true, percent: 30));
        service.ObserveChange(Bh121(isConnected: true, percent: 14));
        service.ObserveChange(Bh121(isConnected: true, percent: 14));
        service.ObserveChange(Bh121(isConnected: true, percent: 12));
        service.ObserveChange(Bh121(isConnected: true));
        service.ObserveChange(Bh121(isConnected: true, percent: 10));

        Assert.Equal(new[] { "show 14", "update 12", "show 10" }, progress.Events);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, 40)]
    public void Progress_toast_is_removed_on_disconnect_or_recovery(bool isConnected, int? percent)
    {
        var (service, _, progress) = CreateProgressService(ShowAllNotifications);

        service.ObserveChange(Bh121(isConnected: true, percent: 30));
        service.ObserveChange(Bh121(isConnected: true, percent: 15));
        service.ObserveChange(Bh121(isConnected, percent));

        Assert.Equal(new[] { "show 15", "remove" }, progress.Events);
    }

    [Fact]
    public void Progress_toast_follows_the_low_battery_choice()
    {
        var (service, _, progress) = CreateProgressService((_, _, fallback) => fallback);

        service.ObserveChange(Bh121(isConnected: true, percent: 30));
        service.ObserveChange(Bh121(isConnected: true, percent: 15));
        service.ObserveChange(Bh121(isConnected: true, percent: 14));

        Assert.Empty(progress.Events);
    }

    private static (AccessoryNotificationService, RecordingToastSink, RecordingBatteryProgress) CreateProgressService(
        Func<string, string, string, string> readSetting)
    {
        var toasts = new RecordingToastSink();
        var progress = new RecordingBatteryProgress();
        var service = new AccessoryNotificationService(
            new MemorySnapshotStore(),
            new DelegateNotificationSettings(readSetting),
            toasts,
            batteryProgress: progress);
        service.Observe(Array.Empty<ConnectedDevice>());
        return (service, toasts, progress);
    }

    private sealed class RecordingBatteryProgress : IBatteryProgressToast
    {
        public List<string> Events { get; } = new();

        public void Show(string bluetoothAddress, string title, int percent, string iconUri, string launchArguments)
        {
            Events.Add("show " + percent);
        }

        public void Update(string bluetoothAddress, int percent)
        {
            Events.Add("update " + percent);
        }

        public void Remove(string bluetoothAddress)
        {
            Events.Add("remove");
        }
    }

    private static AccessoryNotificationService CreateService(
        IAccessorySnapshotStore store,
        IAccessoryToastSink toasts,
        Func<string, string, string, string> readSetting)
    {
        return new AccessoryNotificationService(store, new DelegateNotificationSettings(readSetting), toasts);
    }

    private static string ShowAllNotifications(string address, string optionId, string fallback)
    {
        return DeviceNotificationCatalog.ShowNotificationChoice;
    }

    private sealed class MemorySnapshotStore : IAccessorySnapshotStore
    {
        private AccessoryMonitorState _state = AccessoryMonitorState.Empty;

        public AccessoryMonitorState Load()
        {
            return _state;
        }

        public void Save(AccessoryMonitorState state)
        {
            _state = state;
        }
    }

    private sealed class DelegateNotificationSettings : IDeviceNotificationSettings
    {
        private readonly Func<string, string, string, string> _read;

        public DelegateNotificationSettings(Func<string, string, string, string> read)
        {
            _read = read;
        }

        public string Read(string bluetoothAddress, string optionId, string fallback)
        {
            return _read(bluetoothAddress, optionId, fallback);
        }

        public void Save(string bluetoothAddress, string optionId, string value)
        {
        }
    }

    private sealed class RecordingToastSink : IAccessoryToastSink
    {
        public List<RecordedToast> Items { get; } = new();

        public void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            Items.Add(new RecordedToast(title, body, iconUri, launchArguments));
        }
    }

    private sealed record RecordedToast(string Title, string Body, string IconUri, string LaunchArguments);
}
