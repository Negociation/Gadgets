using System.Xml.Linq;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagBackgroundNotificationTests : IDisposable
{
    private const string TagAddress = "90:59:AF:15:11:BF";
    private const string OtherAddress = "78:A5:04:72:92:D1";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "nokia-treasure-" + Guid.NewGuid().ToString("N"));

    public TreasureTagBackgroundNotificationTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task Creators_update_obtains_gatt_session_from_service_without_bluetooth_device_id()
    {
        var deviceCalls = 0;
        var session = await GattSessionCompatibility.OpenAsync(
            supportsBluetoothDeviceId: false,
            openFromDevice: () =>
            {
                deviceCalls++;
                throw new InvalidCastException();
            },
            openFromService: () => "service-session",
            onOptionalFailure: exception => throw exception);

        Assert.Equal("service-session", session);
        Assert.Equal(0, deviceCalls);
    }

    [Fact]
    public void Older_mobile_battery_lookup_skips_unsupported_device_id()
    {
        var reader = File.ReadAllText(Path.Combine(
            FindRoot(), "src", "NokiaGadgets.Uwp.Runtime", "Services", "WinRtSharedGattBatteryReader.cs"));
        var start = reader.IndexOf("private static async Task<GattDeviceService> FindCachedBatteryServiceAsync", StringComparison.Ordinal);
        var end = reader.IndexOf("private static async Task<byte?> ReadCharacteristicByteAsync", start, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        var lookup = reader.Substring(start, end - start);

        var guard = lookup.IndexOf("BluetoothApiCompatibility.BluetoothDeviceIdContractVersion", StringComparison.Ordinal);
        var access = lookup.IndexOf("device.BluetoothDeviceId", StringComparison.Ordinal);
        Assert.True(guard >= 0 && guard < access);
        Assert.Contains("when (BluetoothApiCompatibility.IsMissingInterface(exception))", lookup);
        Assert.True(BluetoothApiCompatibility.IsMissingInterface(new InvalidCastException()));
        Assert.False(BluetoothApiCompatibility.IsMissingInterface(new UnauthorizedAccessException()));
    }

    [Fact]
    public async Task Newer_windows_obtains_gatt_session_from_device()
    {
        var session = await GattSessionCompatibility.OpenAsync(
            supportsBluetoothDeviceId: true,
            openFromDevice: () => Task.FromResult<string?>("device-session"),
            openFromService: () => "service-session",
            onOptionalFailure: exception => throw exception);

        Assert.Equal("device-session", session);
    }

    [Fact]
    public async Task Missing_device_interface_falls_back_to_service_session()
    {
        var failures = new List<Exception>();
        var session = await GattSessionCompatibility.OpenAsync(
            supportsBluetoothDeviceId: true,
            openFromDevice: () => throw new InvalidCastException(),
            openFromService: () => "service-session",
            onOptionalFailure: failures.Add);

        Assert.Equal("service-session", session);
        Assert.IsType<InvalidCastException>(Assert.Single(failures));
    }

    [Fact]
    public async Task Unavailable_optional_session_does_not_prevent_gatt_operation()
    {
        var failures = new List<Exception>();
        var session = await GattSessionCompatibility.OpenAsync<string>(
            supportsBluetoothDeviceId: false,
            openFromDevice: () => throw new InvalidCastException(),
            openFromService: () => throw new InvalidCastException("missing session"),
            onOptionalFailure: failures.Add);

        Assert.Null(session);
        Assert.Single(failures);
    }

    [Fact]
    public async Task Unrelated_gatt_session_errors_are_propagated()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            GattSessionCompatibility.OpenAsync<string>(
                supportsBluetoothDeviceId: true,
                openFromDevice: () => throw new UnauthorizedAccessException(),
                openFromService: () => "service-session",
                onOptionalFailure: _ => { }));
    }

    [Theory]
    [InlineData(MonitoringPlatform.MobileLegacy, true, true)]
    [InlineData(MonitoringPlatform.MobileModern, true, true)]
    [InlineData(MonitoringPlatform.MobileLegacy, false, false)]
    [InlineData(MonitoringPlatform.MobileModern, false, false)]
    [InlineData(MonitoringPlatform.Desktop, true, false)]
    [InlineData(MonitoringPlatform.Desktop, false, false)]
    public void Background_triggers_are_mobile_only_and_respect_background_setting(
        MonitoringPlatform platform, bool backgroundEnabled, bool expected)
    {
        Assert.Equal(expected, TreasureTagBackgroundPolicy.IsEnabled(platform, backgroundEnabled));
    }

    [Fact]
    public async Task Registers_key_press_and_motion_once_for_supported_tags()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        fixture.Devices.Add(ConnectedDevice.Create(OtherAddress, "Treasure Tag Plus", true));
        fixture.Devices.Add(ConnectedDevice.Create("AA:BB:CC:DD:EE:02", "Nokia Treasure Tag Mini", true));
        fixture.Devices.Add(ConnectedDevice.Create("AA:BB:CC:DD:EE:03", "Edifier W820BT", true));
        fixture.Transport.Tasks.Add("AccessoryMonitorTask");

        await fixture.Sync.SynchronizeAsync();
        await fixture.Sync.SynchronizeAsync();

        var expected = new[]
        {
            "AccessoryMonitorTask",
            TreasureTagBackgroundTrigger.NameFor(TagAddress, TreasureTagAlertKind.KeyPress),
            TreasureTagBackgroundTrigger.NameFor(OtherAddress, TreasureTagAlertKind.KeyPress),
            TreasureTagBackgroundTrigger.NameFor(OtherAddress, TreasureTagAlertKind.Motion)
        };
        Assert.Equal(expected.OrderBy(x => x), fixture.Transport.Tasks.OrderBy(x => x));
        Assert.Equal(3, fixture.Transport.Registrations);
    }

    [Fact]
    public async Task Deleted_tag_is_unregistered_and_restored_tag_is_registered_again()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();
        Assert.Single(fixture.Transport.Tasks);

        fixture.Devices.Clear();
        await fixture.Sync.SynchronizeAsync();
        Assert.Empty(fixture.Transport.Tasks);

        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();
        Assert.Single(fixture.Transport.Tasks);
    }

    [Fact]
    public async Task Manual_disconnect_unregisters_until_user_connects_again()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();

        BluetoothManualDisconnectStore.Add(_folder, TagAddress);
        await fixture.Sync.SynchronizeAsync();
        Assert.Empty(fixture.Transport.Tasks);

        BluetoothManualDisconnectStore.Remove(_folder, TagAddress);
        await fixture.Sync.SynchronizeAsync();
        Assert.Single(fixture.Transport.Tasks);
    }

    [Fact]
    public async Task Reconnection_restores_button_notifications_without_registering_duplicate_triggers()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();
        Assert.Equal(1, fixture.Transport.Preparations);

        fixture.Devices[0] = Tag().WithConnection(false);
        await fixture.Sync.SynchronizeAsync();
        Assert.Equal(1, fixture.Transport.Preparations);

        fixture.Devices[0] = Tag();
        await fixture.Sync.SynchronizeAsync();
        await fixture.Sync.SynchronizeAsync();

        Assert.Equal(2, fixture.Transport.Preparations);
        Assert.Equal(1, fixture.Transport.Registrations);

        await fixture.Sync.RestoreAfterConnectionAsync(TagAddress);
        Assert.Equal(3, fixture.Transport.Preparations);
        Assert.Equal(1, fixture.Transport.Registrations);
    }

    [Fact]
    public async Task Failed_reconnection_setup_is_retried()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();

        fixture.Transport.Fail = true;
        await fixture.Sync.RestoreAfterConnectionAsync(TagAddress);
        Assert.Single(fixture.Errors);

        fixture.Transport.Fail = false;
        fixture.Clock.Advance(TreasureTagBackgroundSynchronizer.RetryInterval);
        await fixture.Sync.SynchronizeAsync();
        Assert.Equal(2, fixture.Transport.Preparations);
    }

    [Fact]
    public async Task Reconnection_does_not_restore_manually_disconnected_or_deleted_tags()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();

        BluetoothManualDisconnectStore.Add(_folder, TagAddress);
        await fixture.Sync.RestoreAfterConnectionAsync(TagAddress);
        Assert.Equal(1, fixture.Transport.Preparations);

        BluetoothManualDisconnectStore.Remove(_folder, TagAddress);
        fixture.Devices.Clear();
        await fixture.Sync.RestoreAfterConnectionAsync(TagAddress);
        Assert.Equal(1, fixture.Transport.Preparations);
    }

    [Fact]
    public async Task Temporary_radio_disconnection_keeps_existing_background_trigger()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        await fixture.Sync.SynchronizeAsync();

        fixture.Devices[0] = Tag().WithConnection(false);
        await fixture.Sync.SynchronizeAsync();

        Assert.Single(fixture.Transport.Tasks);
    }

    [Fact]
    public async Task Disabling_background_execution_removes_only_treasure_tag_triggers()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        fixture.Transport.Tasks.Add("OtherTask");
        await fixture.Sync.SynchronizeAsync();

        fixture.Enabled = false;
        await fixture.Sync.SynchronizeAsync();

        Assert.Equal(new[] { "OtherTask" }, fixture.Transport.Tasks);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Deletion_during_registration_does_not_leave_a_trigger(bool afterRegistration)
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        if (afterRegistration)
        {
            fixture.Transport.AfterRegister = () => fixture.Devices.Clear();
        }
        else
        {
            fixture.Transport.AfterPrepare = () => fixture.Devices.Clear();
        }

        await fixture.Sync.SynchronizeAsync();

        Assert.Empty(fixture.Transport.Tasks);
        Assert.Equal(afterRegistration ? 1 : 0, fixture.Transport.Registrations);
    }

    [Fact]
    public async Task Failed_registration_is_logged_and_retried_later()
    {
        var fixture = new SyncFixture(_folder);
        fixture.Devices.Add(Tag());
        fixture.Transport.Fail = true;

        await fixture.Sync.SynchronizeAsync();
        await fixture.Sync.SynchronizeAsync();
        Assert.Single(fixture.Errors);
        Assert.Empty(fixture.Transport.Tasks);

        fixture.Transport.Fail = false;
        fixture.Clock.Advance(TreasureTagBackgroundSynchronizer.RetryInterval);
        await fixture.Sync.SynchronizeAsync();
        Assert.Single(fixture.Transport.Tasks);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Foreground_and_background_deliver_one_notification_per_press(bool foregroundFirst)
    {
        var clock = new Clock();
        var toasts = new Toasts();
        var foreground = Coordinator(toasts, clock, TreasureTagAlertSource.Foreground);
        var background = Coordinator(toasts, clock, TreasureTagAlertSource.Background);

        var first = foregroundFirst ? foreground : background;
        var second = foregroundFirst ? background : foreground;
        first.HandleKeyPress(Tag(), 1);
        clock.Advance(TimeSpan.FromSeconds(4));
        second.HandleKeyPress(Tag(), 1);

        Assert.Single(toasts.Bodies);

        clock.Advance(TimeSpan.FromSeconds(20));
        background.HandleKeyPress(Tag(), 1);
        Assert.Equal(2, toasts.Bodies.Count);
    }

    [Fact]
    public void Separate_tags_and_motion_alerts_are_deduplicated_independently()
    {
        var clock = new Clock();
        var toasts = new Toasts();
        var foreground = Coordinator(toasts, clock, TreasureTagAlertSource.Foreground);
        var background = Coordinator(toasts, clock, TreasureTagAlertSource.Background);
        var plus = ConnectedDevice.Create(OtherAddress, "Treasure Tag Plus", true);

        foreground.HandleKeyPress(Tag(), 1);
        background.HandleKeyPress(plus, 1);
        foreground.HandleMotion(plus, 1);
        background.HandleMotion(plus, 1);
        background.HandleKeyPress(Tag(), 1);

        Assert.Equal(3, toasts.Bodies.Count);
    }

    [Fact]
    public async Task Background_handler_notifies_only_for_eligible_stored_tags()
    {
        var clock = new Clock();
        var toasts = new Toasts();
        var devices = new List<ConnectedDevice> { Tag() };
        var enabled = true;
        var unregistered = new List<string>();
        var handler = new TreasureTagBackgroundAlertHandler(
            Coordinator(toasts, clock, TreasureTagAlertSource.Background),
            _folder,
            () => enabled,
            () => Task.FromResult<IReadOnlyList<ConnectedDevice>>(devices),
            unregistered.Add);
        var name = TreasureTagBackgroundTrigger.NameFor(TagAddress, TreasureTagAlertKind.KeyPress);

        await handler.HandleAsync(name, new byte[] { 0 });
        await handler.HandleAsync(name, Array.Empty<byte>());
        Assert.Empty(toasts.Bodies);

        await handler.HandleAsync(name, new byte[] { 1 });
        Assert.Single(toasts.Bodies);

        clock.Advance(TimeSpan.FromSeconds(30));
        enabled = false;
        await handler.HandleAsync(name, new byte[] { 1 });
        Assert.Single(toasts.Bodies);

        enabled = true;
        BluetoothManualDisconnectStore.Add(_folder, TagAddress);
        await handler.HandleAsync(name, new byte[] { 1 });
        Assert.Single(toasts.Bodies);

        BluetoothManualDisconnectStore.Remove(_folder, TagAddress);
        devices.Clear();
        await handler.HandleAsync(name, new byte[] { 1 });
        Assert.Single(toasts.Bodies);
        Assert.Contains(name, unregistered);
    }

    [Fact]
    public void Deleting_device_clears_its_shared_alert_history()
    {
        var clock = new Clock();
        var toasts = new Toasts();
        var foreground = Coordinator(toasts, clock, TreasureTagAlertSource.Foreground);
        foreground.HandleKeyPress(Tag(), 1);
        foreground.HandleKeyPress(ConnectedDevice.Create(OtherAddress, "Treasure Tag", true), 1);

        new DeletedDeviceDataCleaner(_folder, () => new Dictionary<string, object>()).Clear(TagAddress);

        Assert.False(File.Exists(FileTreasureTagAlertDeduplicator.PathFor(_folder, TagAddress)));
        Assert.True(File.Exists(FileTreasureTagAlertDeduplicator.PathFor(_folder, OtherAddress)));
    }

    [Fact]
    public void Mobile_package_declares_and_includes_treasure_tag_background_task()
    {
        var root = FindRoot();
        var manifest = XDocument.Load(Path.Combine(root, "src", "NokiaGadgets.Uwp", "Package.appxmanifest"));
        var extension = manifest.Descendants().SingleOrDefault(element =>
            element.Name.LocalName == "Extension"
            && (string?)element.Attribute("EntryPoint") == "NokiaGadgets.Background.TreasureTagGattTask");

        Assert.NotNull(extension);
        Assert.Contains(extension!.Descendants(), element =>
            element.Name.LocalName == "Task" && (string?)element.Attribute("Type") == "bluetooth");

        var project = File.ReadAllText(Path.Combine(root, "src", "NokiaGadgets.Background", "NokiaGadgets.Background.csproj"));
        Assert.Contains("Compile Include=\"TreasureTagGattTask.cs\"", project);

        var connectionExtension = manifest.Descendants().SingleOrDefault(element =>
            element.Name.LocalName == "Extension"
            && (string?)element.Attribute("EntryPoint") == TreasureTagBackgroundTrigger.ConnectionTaskEntryPoint);
        Assert.NotNull(connectionExtension);
        Assert.Contains(connectionExtension!.Descendants(), element =>
            element.Name.LocalName == "Task" && (string?)element.Attribute("Type") == "deviceConnectionChange");
        Assert.Contains("Compile Include=\"TreasureTagConnectionTask.cs\"", project);
    }

    [Fact]
    public void Connection_task_name_identifies_its_device_and_is_removed_with_that_device()
    {
        var name = TreasureTagBackgroundTrigger.ConnectionNameFor(TagAddress);
        Assert.StartsWith(TreasureTagBackgroundTrigger.DevicePrefix(TagAddress), name);
        Assert.True(TreasureTagBackgroundTrigger.IsTreasureTagTask(name));
        Assert.Equal(ConnectedDevice.NormalizeAddress(TagAddress), TreasureTagBackgroundTrigger.ParseConnectionAddress(name));
        Assert.Null(TreasureTagBackgroundTrigger.Parse(name));
        Assert.Null(TreasureTagBackgroundTrigger.ParseConnectionAddress(
            TreasureTagBackgroundTrigger.NameFor(TagAddress, TreasureTagAlertKind.KeyPress)));
    }

    private TreasureTagAlertCoordinator Coordinator(Toasts toasts, Clock clock, TreasureTagAlertSource source)
    {
        return new TreasureTagAlertCoordinator(
            new Settings(),
            toasts,
            clock,
            sharedAlerts: new FileTreasureTagAlertDeduplicator(_folder, source));
    }

    private static ConnectedDevice Tag() => ConnectedDevice.Create(TagAddress, "Nokia Treasure Tag", true);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "NokiaGadgets.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException();
    }

    private sealed class SyncFixture
    {
        public SyncFixture(string folder)
        {
            Sync = new TreasureTagBackgroundSynchronizer(
                Transport,
                folder,
                () => Enabled,
                () => Task.FromResult<IReadOnlyList<ConnectedDevice>>(Devices.ToList()),
                Clock,
                Errors.Add);
        }

        public bool Enabled { get; set; } = true;
        public List<ConnectedDevice> Devices { get; } = new();
        public Transport Transport { get; } = new();
        public Clock Clock { get; } = new();
        public List<Exception> Errors { get; } = new();
        public TreasureTagBackgroundSynchronizer Sync { get; }
    }

    private sealed class Transport : ITreasureTagBackgroundTransport, ITreasureTagBackgroundConnection
    {
        public List<string> Tasks { get; } = new();
        public int Registrations { get; private set; }
        public int Preparations { get; private set; }
        public bool Fail { get; set; }
        public Action? AfterPrepare { get; set; }
        public Action? AfterRegister { get; set; }

        public IReadOnlyList<string> GetRegisteredTaskNames() => Tasks.ToList();

        public void Unregister(string taskName) => Tasks.RemoveAll(name => name == taskName);

        public Task<ITreasureTagBackgroundConnection?> OpenAsync(ConnectedDevice device)
        {
            if (Fail)
            {
                throw new InvalidOperationException("registration failed");
            }

            return Task.FromResult<ITreasureTagBackgroundConnection?>(this);
        }

        public Task<bool> PrepareAsync(TreasureTagBackgroundTrigger trigger)
        {
            Preparations++;
            AfterPrepare?.Invoke();
            return Task.FromResult(true);
        }

        public void Register(TreasureTagBackgroundTrigger trigger)
        {
            Tasks.Add(trigger.TaskName);
            Registrations++;
            AfterRegister?.Invoke();
        }

        public void Dispose()
        {
        }
    }

    private sealed class Clock : ITreasureTagAlertClock
    {
        public DateTimeOffset UtcNow { get; private set; } = new(2026, 12, 26, 22, 0, 0, TimeSpan.Zero);
        public DateTime LocalNow => UtcNow.DateTime;
        public void Advance(TimeSpan duration) => UtcNow += duration;
    }

    private sealed class Settings : IDeviceNotificationSettings
    {
        public string Read(string bluetoothAddress, string optionId, string fallback) => fallback;
        public void Save(string bluetoothAddress, string optionId, string value) { }
    }

    private sealed class Toasts : IAccessoryToastSink
    {
        public List<string> Bodies { get; } = new();

        public void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            Bodies.Add(body);
        }
    }
}
