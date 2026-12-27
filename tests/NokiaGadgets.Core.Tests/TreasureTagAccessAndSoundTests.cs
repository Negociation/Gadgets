using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagAccessAndSoundTests : IDisposable
{
    private const string Address = "90:59:AF:15:11:BF";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "nokia-tag-access-" + Guid.NewGuid().ToString("N"));

    public TreasureTagAccessAndSoundTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task Requests_device_access_before_registering_background_triggers()
    {
        var transport = new Transport();
        var errors = new List<Exception>();

        await CreateSync(transport, errors).SynchronizeAsync();

        Assert.Empty(errors);
        Assert.Equal(new[] { "access", "prepare", "register", "connection" }, transport.Calls);
    }

    [Fact]
    public async Task Denied_device_access_does_not_register_background_triggers()
    {
        var transport = new Transport { Access = TreasureTagAccess.Denied };
        var errors = new List<Exception>();

        await CreateSync(transport, errors).SynchronizeAsync();

        Assert.Equal(new[] { "access" }, transport.Calls);
        Assert.IsType<UnauthorizedAccessException>(Assert.Single(errors));
    }

    [Fact]
    public async Task Unavailable_foreground_consent_still_attempts_existing_registration()
    {
        var transport = new Transport { Access = TreasureTagAccess.Unavailable };
        var errors = new List<Exception>();

        await CreateSync(transport, errors).SynchronizeAsync();

        Assert.Empty(errors);
        Assert.Contains("register", transport.Calls);
    }

    [Theory]
    [InlineData("prepare")]
    [InlineData("register")]
    public async Task Gatt_failure_does_not_prevent_connection_trigger_registration(string failure)
    {
        var transport = new Transport { Failure = failure };
        var errors = new List<Exception>();

        await CreateSync(transport, errors).SynchronizeAsync();

        Assert.Contains("connection", transport.Calls);
        Assert.IsType<UnauthorizedAccessException>(Assert.Single(errors));
    }

    [Fact]
    public async Task Deleted_tag_does_not_get_a_connection_trigger_after_gatt_failure()
    {
        var transport = new Transport { Failure = "register" };
        var devices = new List<ConnectedDevice> { Tag() };
        transport.OnRegister = devices.Clear;
        var errors = new List<Exception>();

        await CreateSync(transport, errors, devices).SynchronizeAsync();

        Assert.DoesNotContain("connection", transport.Calls);
    }

    [Fact]
    public async Task Returning_to_foreground_retries_registration_without_waiting()
    {
        var transport = new Transport { Failure = "register" };
        var errors = new List<Exception>();
        var sync = CreateSync(transport, errors);
        await sync.SynchronizeAsync();

        transport.Failure = null;
        await sync.SynchronizeForegroundAsync();

        Assert.Equal(2, transport.Calls.Count(call => call == "register"));
        Assert.Single(errors);
    }

    [Fact]
    public void Foreground_key_press_plays_the_original_sound_once_with_a_silent_toast()
    {
        var toasts = new Toasts();
        var player = new Player();
        var coordinator = new TreasureTagAlertCoordinator(new Settings(), new TreasureTagSoundToastSink(toasts, player));

        coordinator.HandleKeyPress(Tag(), 1);
        coordinator.HandleKeyPress(Tag(), 1);

        Assert.Equal(new[] { TreasureTagAlertSoundCatalog.FindPhoneUri }, player.Played);
        var toast = Assert.Single(toasts.Items);
        Assert.True(toast.Silent);
        Assert.Null(toast.AudioUri);
        Assert.Contains("<audio silent=\"true\"/>", AccessoryToastFactory.Xml(
            "Treasure Tag", "Alert", "", silent: toast.Silent, audioUri: toast.AudioUri));
    }

    [Fact]
    public void Left_behind_and_motion_alerts_play_the_original_ringback()
    {
        var toasts = new Toasts();
        var player = new Player();
        var coordinator = new TreasureTagAlertCoordinator(new Settings(), new TreasureTagSoundToastSink(toasts, player));
        var plus = ConnectedDevice.Create(Address, "Treasure Tag Plus", true);

        coordinator.HandleMotion(plus, 1);
        coordinator.HandleDisconnect(plus, plus.WithConnection(false));

        Assert.Equal(
            new[] { TreasureTagAlertSoundCatalog.LostTagUri, TreasureTagAlertSoundCatalog.LostTagUri },
            player.Played);
        Assert.All(toasts.Items, toast => Assert.True(toast.Silent));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Unavailable_direct_playback_keeps_the_toast_sound(bool throws)
    {
        var toasts = new Toasts();
        var player = new Player { Available = false, Throws = throws };
        var errors = new List<Exception>();
        var coordinator = new TreasureTagAlertCoordinator(
            new Settings(),
            new TreasureTagSoundToastSink(toasts, player, errors.Add));

        coordinator.HandleKeyPress(Tag(), 1);

        var toast = Assert.Single(toasts.Items);
        Assert.False(toast.Silent);
        Assert.Equal(TreasureTagAlertSoundCatalog.FindPhoneUri, toast.AudioUri);
        Assert.Equal(throws ? 1 : 0, errors.Count);
    }

    [Fact]
    public void Silent_and_unrelated_toasts_do_not_start_direct_playback()
    {
        var toasts = new Toasts();
        var player = new Player();
        var sink = new TreasureTagSoundToastSink(toasts, player);

        sink.Show("Tag", "Silent", "", "", silent: true, audioUri: TreasureTagAlertSoundCatalog.FindPhoneUri);
        sink.Show("Other", "Default", "", "");

        Assert.Empty(player.Played);
        Assert.Equal(2, toasts.Items.Count);
        Assert.True(toasts.Items[0].Silent);
        Assert.Null(toasts.Items[0].AudioUri);
    }

    [Fact]
    public void Audio_failure_does_not_hide_the_notification_and_toast_failure_does_not_stop_audio()
    {
        var player = new Player();
        var sink = new TreasureTagSoundToastSink(new FailingToasts(), player);

        Assert.Throws<InvalidOperationException>(() =>
            sink.Show("Tag", "Alert", "", "", audioUri: TreasureTagAlertSoundCatalog.FindPhoneUri));
        Assert.Single(player.Played);
    }

    [Fact]
    public void Asynchronous_playback_failure_shows_the_notification_again_with_toast_sound()
    {
        var toasts = new Toasts();
        var player = new DeferredPlayer();
        var sink = new TreasureTagSoundToastSink(toasts, player);

        sink.Show("Tag", "Alert", "", "", audioUri: TreasureTagAlertSoundCatalog.FindPhoneUri);
        player.Failed!();

        Assert.Equal(2, toasts.Items.Count);
        Assert.True(toasts.Items[0].Silent);
        Assert.False(toasts.Items[1].Silent);
        Assert.Equal(TreasureTagAlertSoundCatalog.FindPhoneUri, toasts.Items[1].AudioUri);
    }

    private sealed class DeferredPlayer : ITreasureTagAlertSoundPlayer, ITreasureTagAlertSoundFailureNotifier
    {
        public Action? Failed { get; private set; }

        public bool TryPlay(string audioUri) => true;

        public bool TryPlay(string audioUri, Action onFailure)
        {
            Failed = onFailure;
            return true;
        }
    }

    private TreasureTagBackgroundSynchronizer CreateSync(
        Transport transport,
        List<Exception> errors,
        List<ConnectedDevice>? devices = null)
    {
        devices ??= new List<ConnectedDevice> { Tag() };
        return new TreasureTagBackgroundSynchronizer(
            transport,
            _folder,
            () => true,
            () => Task.FromResult<IReadOnlyList<ConnectedDevice>>(devices.ToList()),
            new SystemTreasureTagAlertClock(),
            errors.Add);
    }

    private static ConnectedDevice Tag() => ConnectedDevice.Create(Address, "Nokia Treasure Tag", true);

    private sealed class Transport :
        ITreasureTagConnectionTransport,
        ITreasureTagBackgroundConnection,
        ITreasureTagConnectionRegistration,
        ITreasureTagAccessConnection
    {
        private readonly List<string> _tasks = new();
        public List<string> Calls { get; } = new();
        public TreasureTagAccess Access { get; set; } = TreasureTagAccess.Allowed;
        public string? Failure { get; set; }
        public Action? OnRegister { get; set; }

        public IReadOnlyList<string> GetRegisteredTaskNames() => _tasks.ToList();
        public void Unregister(string taskName) => _tasks.Remove(taskName);
        public Task<ITreasureTagBackgroundConnection?> OpenAsync(ConnectedDevice device) =>
            Task.FromResult<ITreasureTagBackgroundConnection?>(this);

        public Task<TreasureTagAccess> RequestAccessAsync()
        {
            Calls.Add("access");
            return Task.FromResult(Access);
        }

        public Task<bool> PrepareAsync(TreasureTagBackgroundTrigger trigger)
        {
            Calls.Add("prepare");
            if (Failure == "prepare")
            {
                throw new UnauthorizedAccessException();
            }

            return Task.FromResult(true);
        }

        public void Register(TreasureTagBackgroundTrigger trigger)
        {
            Calls.Add("register");
            OnRegister?.Invoke();
            if (Failure == "register")
            {
                throw new UnauthorizedAccessException();
            }

            _tasks.Add(trigger.TaskName);
        }

        public Task RegisterConnectionAsync(string taskName)
        {
            Calls.Add("connection");
            _tasks.Add(taskName);
            return Task.CompletedTask;
        }

        public void UnregisterConnection(string taskName) => _tasks.Remove(taskName);
        public void Dispose() { }
    }

    private sealed class Settings : IDeviceNotificationSettings
    {
        public string Read(string bluetoothAddress, string optionId, string fallback) => fallback;
        public void Save(string bluetoothAddress, string optionId, string value) { }
    }

    private sealed class Player : ITreasureTagAlertSoundPlayer
    {
        public bool Available { get; set; } = true;
        public bool Throws { get; set; }
        public List<string> Played { get; } = new();

        public bool TryPlay(string audioUri)
        {
            if (Throws)
            {
                throw new InvalidOperationException("audio failed");
            }

            if (!Available)
            {
                return false;
            }

            Played.Add(audioUri);
            return true;
        }
    }

    private sealed record Toast(bool Silent, string? AudioUri);

    private sealed class Toasts : IAccessoryToastSink
    {
        public List<Toast> Items { get; } = new();

        public void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            Items.Add(new Toast(silent, audioUri));
        }
    }

    private sealed class FailingToasts : IAccessoryToastSink
    {
        public void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            throw new InvalidOperationException("toast failed");
        }
    }
}
