using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class TreasureTagAlertCoordinator
{
    private readonly IDeviceNotificationSettings _settings;
    private readonly IAccessoryToastSink _toasts;
    private readonly ITreasureTagAlertClock _clock;
    private readonly IQuietZoneStore? _quietZones;
    private readonly ICurrentWifiNetwork? _wifi;
    private readonly ITreasureTagAlertDeduplicator? _sharedAlerts;
    private readonly Dictionary<string, DateTimeOffset> _lastHandled = new(StringComparer.OrdinalIgnoreCase);

    public TreasureTagAlertCoordinator(
        IDeviceNotificationSettings settings,
        IAccessoryToastSink toasts,
        ITreasureTagAlertClock? clock = null,
        IQuietZoneStore? quietZones = null,
        ICurrentWifiNetwork? wifi = null,
        ITreasureTagAlertDeduplicator? sharedAlerts = null)
    {
        _sharedAlerts = sharedAlerts;
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _toasts = toasts ?? throw new ArgumentNullException(nameof(toasts));
        _clock = clock ?? new SystemTreasureTagAlertClock();
        _quietZones = quietZones;
        _wifi = wifi;
    }

    public void HandleKeyPress(ConnectedDevice device, byte keyValue)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        var profile = NokiaAccessoryCatalog.Resolve(device);
        if (!TreasureTagAlertPolicy.AppliesToFindPhone(profile.Kind)
            || !TreasureTagAlertPolicy.IsPressed(keyValue)
            || !TryClaim(device.BluetoothAddress, TreasureTagAlertKind.KeyPress))
        {
            return;
        }

        var displayName = DisplayName(device, profile);
        _toasts.Show(
            displayName,
            "Tocando de " + displayName + ".",
            ListingTileIcon.UriForList(profile.IconKey),
            AccessoryToastFactory.LaunchArguments(device.BluetoothAddress),
            silent: false,
            audioUri: TreasureTagAlertSoundCatalog.FindPhoneUri);
    }

    public void HandleDisconnect(ConnectedDevice previous, ConnectedDevice current)
    {
        if (previous is null)
        {
            throw new ArgumentNullException(nameof(previous));
        }

        if (current is null)
        {
            throw new ArgumentNullException(nameof(current));
        }

        var profile = NokiaAccessoryCatalog.Resolve(current);
        if (!previous.IsConnected
            || current.IsConnected
            || !TreasureTagAlertPolicy.AppliesToLostTag(profile.Kind)
            || TreasureTagAlertPolicy.IsMuted(_settings, current.BluetoothAddress, profile.Kind)
            || !TreasureTagAlertPolicy.IsLinkLossAlertActive(_settings, current.BluetoothAddress)
            || IsQuietZoneMuting(current.BluetoothAddress)
            || IsQuietTimeMuting(current.BluetoothAddress)
            || !TryClaim(current.BluetoothAddress, TreasureTagAlertKind.KeyPress, "lost-tag"))
        {
            return;
        }

        var displayName = DisplayName(current, profile);
        _toasts.Show(
            displayName,
            "Você esqueceu " + displayName + "?",
            ListingTileIcon.UriForList(profile.IconKey),
            AccessoryToastFactory.LaunchArguments(current.BluetoothAddress),
            silent: false,
            audioUri: TreasureTagAlertSoundCatalog.LostTagUri);
    }

    public void HandleMotion(ConnectedDevice device, byte alertValue)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        var profile = NokiaAccessoryCatalog.Resolve(device);
        if (!TreasureTagAlertPolicy.AppliesToMotion(profile.Kind)
            || !TreasureTagAlertPolicy.IsPressed(alertValue)
            || TreasureTagAlertPolicy.IsMuted(_settings, device.BluetoothAddress, profile.Kind)
            || IsQuietZoneMuting(device.BluetoothAddress)
            || IsQuietTimeMuting(device.BluetoothAddress)
            || !TryClaim(device.BluetoothAddress, TreasureTagAlertKind.Motion))
        {
            return;
        }

        var displayName = DisplayName(device, profile);
        _toasts.Show(
            displayName,
            displayName + " foi movido. Verifique-o agora.",
            ListingTileIcon.UriForList(profile.IconKey),
            AccessoryToastFactory.LaunchArguments(device.BluetoothAddress),
            silent: false,
            audioUri: TreasureTagAlertSoundCatalog.LostTagUri);
    }

    private bool IsQuietZoneMuting(string bluetoothAddress)
    {
        if (!TreasureTagAlertPolicy.IsQuietZoneActive(_settings, bluetoothAddress))
        {
            return false;
        }

        var marked = _quietZones == null
            ? Array.Empty<string>()
            : _quietZones.Load(bluetoothAddress);
        return QuietZonePolicy.ShouldSilence(true, _wifi?.CurrentSsid, marked);
    }

    private bool IsQuietTimeMuting(string bluetoothAddress)
    {
        var enabled = DeviceNotificationToggle.IsOn(
            _settings.Read(bluetoothAddress, QuietTimePolicy.EnabledOptionId, "0"));
        var start = ParseTime(_settings.Read(bluetoothAddress, QuietTimePolicy.StartOptionId, QuietTimePolicy.DefaultStart), QuietTimePolicy.DefaultStart);
        var end = ParseTime(_settings.Read(bluetoothAddress, QuietTimePolicy.EndOptionId, QuietTimePolicy.DefaultEnd), QuietTimePolicy.DefaultEnd);
        return QuietTimePolicy.ShouldSilence(enabled, _clock.LocalNow, start, end);
    }

    private static TimeSpan ParseTime(string? value, string fallback)
    {
        TimeSpan parsed;
        if (TimeSpan.TryParse(value, out parsed))
        {
            return parsed;
        }

        return TimeSpan.Parse(fallback);
    }

    private bool TryClaim(string bluetoothAddress, TreasureTagAlertKind kind, string? suffix = null)
    {
        if (_sharedAlerts != null && suffix == null)
        {
            return _sharedAlerts.TryClaim(bluetoothAddress, kind, _clock.UtcNow);
        }

        var key = bluetoothAddress + ":" + (suffix ?? kind.ToString());
        var now = _clock.UtcNow;
        if (_lastHandled.TryGetValue(key, out var previous)
            && now - previous < TreasureTagAlertPolicy.DebounceWindow)
        {
            return false;
        }

        _lastHandled[key] = now;
        return true;
    }

    private static string DisplayName(ConnectedDevice device, AccessoryProfile profile)
    {
        return string.IsNullOrWhiteSpace(device.Name) ? profile.DisplayName : device.Name;
    }
}
