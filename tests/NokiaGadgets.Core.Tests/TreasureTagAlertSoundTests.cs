using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagAlertSoundTests
{
    private const string TagAddress = "AA:BB:CC:DD:EE:01";
    private const string MiniAddress = "AA:BB:CC:DD:EE:02";
    private const string ValoraAddress = "AA:BB:CC:DD:EE:03";

    [Fact]
    public void Catalog_points_to_the_packaged_device_hub_alert_files()
    {
        Assert.Equal("Precious Phone.wav", TreasureTagAlertSoundCatalog.FindPhoneFileName);
        Assert.Equal("ringback.wav", TreasureTagAlertSoundCatalog.LostTagFileName);
        Assert.Equal(
            "ms-appx:///Assets/TreasureTag/Alerts/Precious%20Phone.wav",
            TreasureTagAlertSoundCatalog.FindPhoneUri);
        Assert.Equal(
            "ms-appx:///Assets/TreasureTag/Alerts/ringback.wav",
            TreasureTagAlertSoundCatalog.LostTagUri);
    }

    [Fact]
    public void Packaged_alert_wav_files_are_present_in_the_uwp_assets()
    {
        var alerts = Path.Combine(FindUwpRoot(), "Assets", "TreasureTag", "Alerts");
        Assert.True(File.Exists(Path.Combine(alerts, TreasureTagAlertSoundCatalog.FindPhoneFileName)));
        Assert.True(File.Exists(Path.Combine(alerts, TreasureTagAlertSoundCatalog.LostTagFileName)));
    }

    [Fact]
    public void Packaged_find_phone_wav_is_pcm_so_the_closed_app_toast_can_play_it()
    {
        var path = Path.Combine(
            FindUwpRoot(),
            "Assets",
            "TreasureTag",
            "Alerts",
            TreasureTagAlertSoundCatalog.FindPhoneFileName);
        var header = File.ReadAllBytes(path);

        Assert.Equal((ushort)1, BitConverter.ToUInt16(header, 20));
        Assert.Equal((ushort)16, BitConverter.ToUInt16(header, 34));
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag, true)]
    [InlineData(AccessoryKind.Valora, true)]
    [InlineData(AccessoryKind.TreasureTagMini, false)]
    [InlineData(AccessoryKind.Bh121, false)]
    public void Key_press_find_phone_applies_to_tag_and_valora(AccessoryKind kind, bool expected)
    {
        Assert.Equal(expected, TreasureTagAlertPolicy.AppliesToFindPhone(kind));
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag, true)]
    [InlineData(AccessoryKind.TreasureTagMini, true)]
    [InlineData(AccessoryKind.Valora, true)]
    [InlineData(AccessoryKind.WirelessCharger, false)]
    public void Left_behind_alert_applies_to_every_treasure_tag(AccessoryKind kind, bool expected)
    {
        Assert.Equal(expected, TreasureTagAlertPolicy.AppliesToLostTag(kind));
    }

    [Theory]
    [InlineData((byte)0, false)]
    [InlineData((byte)1, true)]
    [InlineData((byte)2, true)]
    public void Key_press_is_active_when_the_characteristic_value_is_not_zero(byte value, bool expected)
    {
        Assert.Equal(expected, TreasureTagAlertPolicy.IsPressed(value));
    }

    [Fact]
    public void Key_press_shows_a_ringing_toast_with_the_precious_phone_sound()
    {
        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts);

        coordinator.HandleKeyPress(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            keyValue: 1);

        var toast = Assert.Single(toasts.Items);
        Assert.Equal("Treasure Tag", toast.Title);
        Assert.Equal("Tocando de Treasure Tag.", toast.Body);
        Assert.False(toast.Silent);
        Assert.Equal(TreasureTagAlertSoundCatalog.FindPhoneUri, toast.AudioUri);
        Assert.Equal(AccessoryToastFactory.LaunchArguments(TagAddress), toast.LaunchArguments);
    }

    [Fact]
    public void Key_press_is_ignored_for_treasure_tag_mini()
    {
        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts);

        coordinator.HandleKeyPress(
            ConnectedDevice.Create(MiniAddress, "Nokia Treasure Tag Mini", isConnected: true),
            keyValue: 1);

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Disconnect_shows_the_left_behind_toast_with_the_ringback_sound()
    {
        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts);

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: false));

        var toast = Assert.Single(toasts.Items);
        Assert.Equal("Você esqueceu Treasure Tag?", toast.Body);
        Assert.False(toast.Silent);
        Assert.Equal(TreasureTagAlertSoundCatalog.LostTagUri, toast.AudioUri);
    }

    [Fact]
    public void Link_loss_alert_defaults_to_active_until_the_user_turns_it_off()
    {
        Assert.Equal("1", TreasureTagAlertPolicy.LinkLossActiveDefault);
        Assert.Equal("1", TreasureTagAlertPolicy.DefaultToggleValue(TreasureTagAlertPolicy.LinkLossOptionId));
        Assert.Equal("0", TreasureTagAlertPolicy.DefaultToggleValue("quiet-zone"));
        Assert.True(TreasureTagAlertPolicy.IsLinkLossAlertActive(
            new DelegateNotificationSettings((_, _, fallback) => fallback),
            TagAddress));
        Assert.False(TreasureTagAlertPolicy.IsLinkLossAlertActive(
            new DelegateNotificationSettings((_, optionId, fallback) =>
                optionId == TreasureTagAlertPolicy.LinkLossOptionId ? "0" : fallback),
            TagAddress));
    }

    [Fact]
    public void Disconnect_skips_the_left_behind_reminder_when_the_link_loss_alert_is_inactive()
    {
        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts, linkLossActive: false);

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: false));

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Quiet_zone_defaults_to_inactive_and_silences_the_left_behind_reminder_on_a_marked_network()
    {
        Assert.Equal("quiet-zone", TreasureTagAlertPolicy.QuietZoneOptionId);
        Assert.False(TreasureTagAlertPolicy.IsQuietZoneActive(
            new DelegateNotificationSettings((_, _, fallback) => fallback),
            TagAddress));
        Assert.True(TreasureTagAlertPolicy.IsQuietZoneActive(
            new DelegateNotificationSettings((_, optionId, fallback) =>
                optionId == TreasureTagAlertPolicy.QuietZoneOptionId ? "1" : fallback),
            TagAddress));

        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts, quietZoneActive: true, currentSsid: "Casa", markedSsids: new[] { "Casa" });

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: false));

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Quiet_zone_toggle_alone_does_not_silence_the_left_behind_reminder()
    {
        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts, quietZoneActive: true, currentSsid: "Cafe", markedSsids: new[] { "Casa" });

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: false));

        Assert.Single(toasts.Items);
    }

    [Fact]
    public void Quiet_time_silences_the_left_behind_reminder_inside_the_scheduled_window()
    {
        var toasts = new RecordingToastSink();
        var clock = new FakeClock { LocalNow = new DateTime(2026, 12, 24, 23, 0, 0) };
        var coordinator = CreateCoordinator(toasts, quietTimeActive: true, clock: clock);

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: false));

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Quiet_time_outside_the_window_keeps_the_left_behind_reminder()
    {
        var toasts = new RecordingToastSink();
        var clock = new FakeClock { LocalNow = new DateTime(2026, 12, 24, 12, 0, 0) };
        var coordinator = CreateCoordinator(toasts, quietTimeActive: true, clock: clock);

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true),
            ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: false));

        Assert.Single(toasts.Items);
    }

    [Fact]
    public void Connection_loss_alert_and_mute_stay_inverse_of_each_other()
    {
        Assert.Equal("0", TreasureTagAlertPolicy.MuteValueForLinkLoss(isLinkLossActive: true));
        Assert.Equal("1", TreasureTagAlertPolicy.MuteValueForLinkLoss(isLinkLossActive: false));
        Assert.True(TreasureTagAlertPolicy.IsLinkLossAlertActive(
            new DelegateNotificationSettings((_, optionId, fallback) =>
                optionId == DeviceNotificationCatalog.MuteOptionId ? "0" : fallback),
            TagAddress,
            AccessoryKind.TreasureTag));
        Assert.False(TreasureTagAlertPolicy.IsLinkLossAlertActive(
            new DelegateNotificationSettings((_, optionId, fallback) =>
            {
                if (optionId == DeviceNotificationCatalog.MuteOptionId)
                {
                    return "1";
                }

                return optionId == TreasureTagAlertPolicy.LinkLossOptionId ? "1" : fallback;
            }),
            TagAddress,
            AccessoryKind.TreasureTag));
    }

    [Fact]
    public void Muted_tag_skips_the_left_behind_ringback()
    {
        var toasts = new RecordingToastSink();
        var coordinator = CreateCoordinator(toasts, muted: true);

        coordinator.HandleDisconnect(
            ConnectedDevice.Create(ValoraAddress, "Treasure Tag Plus", isConnected: true),
            ConnectedDevice.Create(ValoraAddress, "Treasure Tag Plus", isConnected: false));

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Duplicate_key_press_within_the_debounce_window_plays_once()
    {
        var toasts = new RecordingToastSink();
        var clock = new FakeClock();
        var coordinator = CreateCoordinator(toasts, clock: clock);
        var tag = ConnectedDevice.Create(TagAddress, "Treasure Tag", isConnected: true);

        coordinator.HandleKeyPress(tag, keyValue: 1);
        coordinator.HandleKeyPress(tag, keyValue: 1);
        clock.Advance(TimeSpan.FromSeconds(3));
        coordinator.HandleKeyPress(tag, keyValue: 1);

        Assert.Equal(2, toasts.Items.Count);
        Assert.All(toasts.Items, toast => Assert.Equal(TreasureTagAlertSoundCatalog.FindPhoneUri, toast.AudioUri));
    }

    [Fact]
    public void Alert_notice_codec_round_trips_the_key_press_payload()
    {
        var encoded = TreasureTagAlertNoticeCodec.Encode(
            new TreasureTagAlertNotice(TagAddress, "Treasure Tag", TreasureTagAlertKind.KeyPress, 1));

        var decoded = TreasureTagAlertNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Equal(TagAddress, decoded!.BluetoothAddress);
        Assert.Equal("Treasure Tag", decoded.Name);
        Assert.Equal(TreasureTagAlertKind.KeyPress, decoded.Kind);
        Assert.Equal((byte)1, decoded.Value);
        Assert.Equal("treasure-tag-alert", AccessoryMonitorSchedule.TreasureTagAlertKind);
    }

    [Fact]
    public void Silent_toast_xml_mutes_the_default_windows_sound()
    {
        var xml = AccessoryToastFactory.Xml(
            "Treasure Tag",
            "Tocando de Treasure Tag.",
            ListingTileIcon.UriForList("treasure-tag"),
            AccessoryToastFactory.LaunchArguments(TagAddress),
            silent: true);

        Assert.Contains("<audio silent=\"true\"/>", xml);
    }

    private static TreasureTagAlertCoordinator CreateCoordinator(
        RecordingToastSink toasts,
        bool muted = false,
        bool linkLossActive = true,
        bool quietZoneActive = false,
        bool quietTimeActive = false,
        FakeClock? clock = null,
        string? currentSsid = null,
        IReadOnlyList<string>? markedSsids = null)
    {
        return new TreasureTagAlertCoordinator(
            new DelegateNotificationSettings((_, optionId, fallback) =>
            {
                if (optionId == DeviceNotificationCatalog.MuteOptionId && muted)
                {
                    return "1";
                }

                if (optionId == TreasureTagAlertPolicy.LinkLossOptionId)
                {
                    return linkLossActive ? "1" : "0";
                }

                if (optionId == TreasureTagAlertPolicy.QuietZoneOptionId && quietZoneActive)
                {
                    return "1";
                }

                if (optionId == QuietTimePolicy.EnabledOptionId && quietTimeActive)
                {
                    return "1";
                }

                if (optionId == QuietTimePolicy.StartOptionId)
                {
                    return QuietTimePolicy.DefaultStart;
                }

                if (optionId == QuietTimePolicy.EndOptionId)
                {
                    return QuietTimePolicy.DefaultEnd;
                }

                return fallback;
            }),
            toasts,
            clock ?? new FakeClock(),
            new MemoryQuietZoneStore(TagAddress, markedSsids),
            new FixedWifiNetwork(currentSsid));
    }

    private static string FindUwpRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp");
    }

    private sealed class FakeClock : ITreasureTagAlertClock
    {
        public DateTimeOffset UtcNow { get; private set; } = new(2026, 12, 22, 0, 0, 0, TimeSpan.Zero);

        public DateTime LocalNow { get; set; } = new(2026, 12, 24, 12, 0, 0);

        public void Advance(TimeSpan delta)
        {
            UtcNow += delta;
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
            Items.Add(new RecordedToast(title, body, iconUri, launchArguments, silent, audioUri));
        }
    }

    private sealed record RecordedToast(
        string Title,
        string Body,
        string IconUri,
        string LaunchArguments,
        bool Silent,
        string? AudioUri);

    private sealed class MemoryQuietZoneStore : IQuietZoneStore
    {
        private readonly Dictionary<string, IReadOnlyList<string>> _zones = new(StringComparer.OrdinalIgnoreCase);

        public MemoryQuietZoneStore(string bluetoothAddress, IReadOnlyList<string>? ssids)
        {
            _zones[bluetoothAddress] = ssids ?? Array.Empty<string>();
        }

        public IReadOnlyList<string> Load(string bluetoothAddress)
        {
            return _zones.TryGetValue(bluetoothAddress, out var ssids) ? ssids : Array.Empty<string>();
        }

        public void Save(string bluetoothAddress, IEnumerable<string> ssids)
        {
            _zones[bluetoothAddress] = QuietZoneNetworkList.Normalize(ssids);
        }
    }

    private sealed class FixedWifiNetwork : ICurrentWifiNetwork
    {
        public FixedWifiNetwork(string? currentSsid)
        {
            CurrentSsid = currentSsid;
        }

        public string? CurrentSsid { get; }
    }
}
