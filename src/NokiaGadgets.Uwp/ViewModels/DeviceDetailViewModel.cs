using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Windows.UI.Xaml;

namespace NokiaGadgets.Uwp.ViewModels
{
    public class DeviceDetailViewModel : Observable
    {
        private const byte LinkLossAlertOn = 2;
        private const byte LinkLossAlertOff = 0;
        private const byte MotionDetectionBit = 8;

        private readonly DeviceCatalogService _catalog;
        private readonly IGattAccessoryClient _gatt;
        private ISurfaceHidClient _hid;

        protected IGattAccessoryClient Gatt => _gatt;
        private readonly IBluetoothConnectionController _connections;
        private readonly ILiveTilesService _liveTiles;
        private readonly IAccessoryNotificationService _notifications;
        private readonly IDeviceOptionSettings _settings;
        private readonly ChargerBlinkWriter _blink;
        private readonly INotificationExclusionHistoryStore _exclusionHistory;
        private readonly ILastKnownLocationStore _locations;
        private readonly IDialogService _dialogs;
        private readonly INotificationAppIconLoader _icons;
        private readonly ITreasureTagReminderStore _reminderIcons;
        private readonly TreasureTagReminderChoice _reminderChoice = new TreasureTagReminderChoice();
        private readonly WinRtAudioEndpointReader _media = new WinRtAudioEndpointReader();
        private readonly TreasureTagPlaySoundSession _playSound = new TreasureTagPlaySoundSession();
        private readonly DispatcherTimer _playSoundTimer = new DispatcherTimer();
        private readonly SemaphoreSlim _playSoundWriteGate = new SemaphoreSlim(1, 1);
        private string _exclusionQuery = string.Empty;
        private DevicePageViewModel _page;
        private string _address = string.Empty;
        private string _inlineActionStatus = string.Empty;
        private string _customizeStatus = string.Empty;
        private string _findStatus = string.Empty;
        private string _exclusionStatus = string.Empty;
        private string _lastLocationPlace = string.Empty;
        private double? _lastLocationLatitude;
        private double? _lastLocationLongitude;

        public DeviceDetailViewModel(
            DeviceCatalogService catalog,
            IGattAccessoryClient gatt,
            IBluetoothConnectionController connections,
            ILiveTilesService liveTiles,
            IAccessoryNotificationService notifications,
            IDeviceOptionSettings settings,
            ChargerBlinkWriter blink,
            INotificationExclusionHistoryStore exclusionHistory,
            ILastKnownLocationStore locations,
            IDialogService dialogs,
            INotificationAppIconLoader icons,
            ITreasureTagReminderStore reminderIcons)
        {
            _catalog = catalog;
            _gatt = gatt;
            _connections = connections;
            _liveTiles = liveTiles;
            _notifications = notifications;
            _settings = settings;
            _blink = blink;
            _exclusionHistory = exclusionHistory;
            _locations = locations;
            _dialogs = dialogs;
            _icons = icons;
            _reminderIcons = reminderIcons;
            ExclusionApps = new List<ExclusionAppViewModel>();
            VisibleExclusionApps = new List<ExclusionAppViewModel>();
            CustomizeOptions = new List<CustomizeOptionViewModel>();
            _playSoundTimer.Tick += PlaySoundTimer_Tick;
            ConnectCommand = new RelayCommand(() => { _ = ToggleConnectionAsync(); });
            OverviewPlaySoundCommand = new RelayCommand(() => { _ = TogglePlaySoundAsync(TreasureTagPlaySoundSurface.Overview); });
            FindPlaySoundCommand = new RelayCommand(() => { _ = TogglePlaySoundAsync(TreasureTagPlaySoundSurface.Find); });
        }

        public void StartLiveUpdates()
        {
            AccessoryLiveConnectionHub.Changed -= OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.Changed += OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.ListingChanged -= OnLiveListingChanged;
            AccessoryLiveConnectionHub.ListingChanged += OnLiveListingChanged;
        }

        public void StopLiveUpdates()
        {
            AccessoryLiveConnectionHub.Changed -= OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.ListingChanged -= OnLiveListingChanged;
        }

        public void AttachHid(ISurfaceHidClient hid)
        {
            _hid = hid;
        }

        public ICommand ConnectCommand { get; }

        public ICommand OverviewPlaySoundCommand { get; }

        public ICommand FindPlaySoundCommand { get; }

        public DevicePageViewModel Page
        {
            get => _page;
            private set => Set(ref _page, value);
        }

        public string Address => _address;

        public event EventHandler PlaySoundChanged;

        public event EventHandler LiveConnectionChanged;

        public bool IsConnectionBusy { get; private set; }

        public bool IsOverviewPlaySoundActive =>
            _playSound.Surface == TreasureTagPlaySoundSurface.Overview;

        public bool IsFindPlaySoundActive =>
            _playSound.Surface == TreasureTagPlaySoundSurface.Find;

        public IReadOnlyList<CustomizeOptionViewModel> CustomizeOptions { get; private set; }

        public TreasureTagReminderIconKind ReminderKind => _reminderChoice.Kind;

        public byte[] CustomReminderImage => _reminderChoice.CustomImageBytes;

        public bool ShowsReminderGrid => Page != null && TreasureTagCustomizeChrome.ShowsIconGrid(Page.Profile.Kind);

        public bool ShowsButtonHint => Page != null && TreasureTagCustomizeChrome.ShowsButtonHint(Page.Profile.Kind);

        public bool UsesInclusionList => Page != null && TreasureTagCustomizeChrome.ShowsPlaySound(Page.Profile.Kind);

        public bool IsTagAlertEnabled => UsesInclusionList
            && DeviceNotificationToggle.IsOn(ReadSetting(DeviceNotificationCatalog.TagAlertOptionId, "0"));

        public bool CanEditInclusionApps => !UsesInclusionList
            || TreasureTagInclusionChrome.CanEditApps(IsTagAlertEnabled);

        public IReadOnlyList<ExclusionAppViewModel> ExclusionApps { get; private set; }

        public IReadOnlyList<ExclusionAppViewModel> VisibleExclusionApps { get; private set; }

        public string InlineActionStatus
        {
            get => _inlineActionStatus;
            private set => Set(ref _inlineActionStatus, value);
        }

        public string CustomizeStatus
        {
            get => _customizeStatus;
            private set => Set(ref _customizeStatus, value);
        }

        protected void SetCustomizeStatus(string status)
        {
            CustomizeStatus = status;
        }

        public string FindStatus
        {
            get => _findStatus;
            private set => Set(ref _findStatus, value);
        }

        public string ExclusionStatus
        {
            get => _exclusionStatus;
            private set => Set(ref _exclusionStatus, value);
        }

        public string LastLocationPlace
        {
            get => _lastLocationPlace;
            private set => Set(ref _lastLocationPlace, value);
        }

        public double? LastLocationLatitude
        {
            get => _lastLocationLatitude;
            private set => Set(ref _lastLocationLatitude, value);
        }

        public double? LastLocationLongitude
        {
            get => _lastLocationLongitude;
            private set => Set(ref _lastLocationLongitude, value);
        }

        public bool HasLastLocation => !string.IsNullOrWhiteSpace(LastLocationPlace)
            && LastLocationLatitude.HasValue
            && LastLocationLongitude.HasValue;

        public void Attach(DevicePageViewModel page)
        {
            Page = page;
            _address = page == null ? string.Empty : page.BluetoothAddress;
            ApplyStoredNotifications();
        }

        public string ReadSetting(string optionId, string fallback)
        {
            return _settings.Read(_address, optionId, fallback);
        }

        public void SaveSetting(string optionId, string value)
        {
            _settings.Save(_address, optionId, value);
        }

        public string DisplayNameOrHardware()
        {
            return ReadSetting("accessory-name", Page == null ? string.Empty : Page.DisplayName);
        }

        public void ApplyStoredNotifications()
        {
            if (Page == null)
            {
                return;
            }

            foreach (var option in Page.NotificationOptions)
            {
                if (option.ControlKind == DeviceNotificationControlKind.Choice)
                {
                    var stored = ReadSetting(option.Id, DeviceNotificationCatalog.NoActionChoice);
                    var token = DeviceNotificationChoice.ResolveDisplayedChoice(stored, option.StoredChoices);
                    option.ChoiceValue = UiChoiceMap.ToDisplay(token);
                }
                else                 if (option.ControlKind == DeviceNotificationControlKind.Toggle)
                {
                    option.IsOn = DeviceNotificationToggle.IsOn(ReadSetting(option.Id, DeviceNotificationCatalog.DefaultToggleValue(option.Id)));
                    option.IsEnabled = option.Id != DeviceNotificationCatalog.MuteOptionId
                        || (Page != null && Page.IsConnected);
                }

            if (Page != null)
            {
                Page.ApplyMute(TreasureTagMuteChrome.IsMuted(ReadSetting(DeviceNotificationCatalog.MuteOptionId, "0")));
            }
            }
        }

        public void SaveNotificationChoice(DeviceNotificationOptionViewModel option, string choice, bool isUserChange)
        {
            if (option == null || string.IsNullOrWhiteSpace(choice))
            {
                return;
            }

            option.ChoiceValue = UiChoiceMap.ToDisplay(choice);
            var stored = ReadSetting(option.Id, DeviceNotificationCatalog.NoActionChoice);
            if (!DeviceNotificationChoice.ShouldSaveChoice(choice, stored, isUserChange))
            {
                return;
            }

            SaveSetting(option.Id, choice);
            InlineActionStatus = UiCopy.Get(UiStringKeys.DeviceNotificationSaved);
        }

        public async Task ApplyNotificationToggleAsync(DeviceNotificationOptionViewModel option, bool isUserChange)
        {
            if (option == null)
            {
                return;
            }

            var stored = ReadSetting(option.Id, DeviceNotificationCatalog.DefaultToggleValue(option.Id));
            var next = DeviceNotificationToggle.StoredValue(option.IsOn);
            if (!isUserChange && !DeviceNotificationToggle.ShouldPersist(option.Id, stored, next))
            {
                return;
            }

            if (DeviceNotificationToggle.ShouldPersist(option.Id, stored, next, isUserChange))
            {
                SaveSetting(option.Id, next);
                InlineActionStatus = UiCopy.Get(UiStringKeys.DeviceNotificationSaved);
            }

            if (option.Id == DeviceNotificationCatalog.MuteOptionId)
            {
                await ApplyMuteAsync(option.IsOn);
                return;
            }

            if (option.Id == DeviceNotificationCatalog.TagAlertOptionId && option.IsOn)
            {
                await RequestNotificationAccessAsync();
                return;
            }

            if (option.Id != DeviceNotificationCatalog.LedOptionId)
            {
                return;
            }

            if (option.IsOn)
            {
                await RequestNotificationAccessAsync();
            }

            try
            {
                await _blink.ApplyLedToggleAsync(_address, option.IsOn);
                if (!option.IsOn)
                {
                    WinRtNotificationBlinkState.SetActive(false);
                }
            }
            catch (Exception exception)
            {
                InlineActionStatus = exception.Message;
            }
        }

        private async Task ApplyMuteAsync(bool isMuted)
        {
            if (Page != null)
            {
                Page.ApplyMute(isMuted);
            }

            SaveSetting(
                TreasureTagAlertPolicy.LinkLossOptionId,
                TreasureTagMuteChrome.LinkLossAlertLevel(isMuted) == 0 ? "0" : "1");

            if (Page == null || !Page.IsConnected)
            {
                await RefreshMuteChromeAsync();
                return;
            }

            try
            {
                await _gatt.WriteByteAsync(
                    _address,
                    NokiaUuids.LinkLoss,
                    NokiaUuids.AlertLevel,
                    TreasureTagMuteChrome.LinkLossAlertLevel(isMuted),
                    false);
                SaveSetting(TreasureTagAlertPolicy.LinkLossOptionId, TreasureTagMuteChrome.LinkLossAlertLevel(isMuted) == 0 ? "0" : "1");
                await RefreshMuteChromeAsync();
            }
            catch (Exception exception)
            {
                InlineActionStatus = exception.Message;
            }
        }

        private async Task SyncMuteWithLinkLossAsync(bool isLinkLossActive)
        {
            var isMuted = !isLinkLossActive;
            SaveSetting(DeviceNotificationCatalog.MuteOptionId, TreasureTagAlertPolicy.MuteValueForLinkLoss(isLinkLossActive));
            if (Page != null)
            {
                Page.ApplyMute(isMuted);
            }

            await RefreshMuteChromeAsync();
        }

        private async Task RefreshMuteChromeAsync()
        {
            var stored = await _catalog.LoadStoredDevicesAsync();
            var pinned = await _catalog.LoadPinnedAddressesAsync();
            await _liveTiles.RefreshAsync(stored, pinned);
        }

        public void PersistVisibleNotifications()
        {
            if (Page == null)
            {
                return;
            }

            foreach (var option in Page.NotificationOptions)
            {
                if (option.ControlKind == DeviceNotificationControlKind.Choice)
                {
                    SaveNotificationChoice(option, UiChoiceMap.ToStored(option.ChoiceValue), true);
                    continue;
                }

                if (option.ControlKind != DeviceNotificationControlKind.Toggle)
                {
                    continue;
                }

                var stored = ReadSetting(option.Id, DeviceNotificationCatalog.DefaultToggleValue(option.Id));
                var next = DeviceNotificationToggle.StoredValue(option.IsOn);
                if (DeviceNotificationToggle.ShouldPersist(option.Id, stored, next, isUserChange: true))
                {
                    SaveSetting(option.Id, next);
                }
            }
        }

        public virtual async Task LoadAsync()
        {
            if (Page == null)
            {
                return;
            }

            await Page.InitAsync(_catalog, _media);
            ApplyStoredNotifications();
            FindStatus = NokiaNfcUriParser.IsNfcDeviceId(_address)
                ? UiCopy.Format(UiStringKeys.DeviceSerial, NokiaNfcUriParser.SerialFromDeviceId(_address)) + "."
                : (Page.IsConnected
                    ? UiCopy.Format(UiStringKeys.DeviceAddressConnected, _address)
                    : UiCopy.Format(UiStringKeys.DeviceAddress, _address));
            await LoadLastLocationAsync();
            await LoadCustomizeAsync(DisplayNameOrHardware());
        }

        protected async Task SaveAccessoryBatteryAsync(int? percent, bool isCharging)
        {
            if (!percent.HasValue || string.IsNullOrWhiteSpace(_address))
            {
                return;
            }

            try
            {
                var battery = new SharedGattBatterySnapshot(percent, isCharging);
                ConnectedDevice updated;
                using (await WinRtAccessorySnapshotStore.SharedLock.AcquireAsync())
                {
                    updated = await _catalog.ApplyBatteryAsync(_address, battery);
                }

                if (updated != null)
                {
                    WinRtMonitoringComposition.SharedBatteryCache.Store(_address, battery);
                    AccessoryLiveConnectionHub.Publish(updated);
                }
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("battery", exception);
            }
        }

        public async Task ApplyLiveChangeAsync(ConnectedDevice change)
        {
            if (change == null
                || string.IsNullOrWhiteSpace(_address)
                || !string.Equals(change.BluetoothAddress, _address, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var device = await _catalog.FindAsync(_address);
            if (device != null && Page != null)
            {
                Page.ApplyDevice(device, ReadSetting("accessory-name", device.Name));
            }

            LiveConnectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private async void OnLiveListingChanged(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_address))
                {
                    return;
                }

                var device = await _catalog.FindAsync(_address);
                if (device != null)
                {
                    OnLiveConnectionChanged(sender, device);
                }
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DeviceDetailViewModel.LiveListing", exception);
            }
        }

        private async void OnLiveConnectionChanged(object sender, ConnectedDevice change)
        {
            var dispatcher = Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow == null
                ? null
                : Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow.Dispatcher;
            if (dispatcher != null && !dispatcher.HasThreadAccess)
            {
                await dispatcher.RunAsync(
                    Windows.UI.Core.CoreDispatcherPriority.Normal,
                    () => { _ = ApplyLiveChangeAsync(change); });
                return;
            }

            await ApplyLiveChangeAsync(change);
        }

        public virtual async Task ReloadAsync()
        {
            await WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync();
            if (WinRtBluetoothRadioMonitor.Shared.IsOn)
            {
                await _catalog.RefreshAsync();
            }
            else
            {
                await _catalog.MarkBluetoothDisconnectedAsync();
            }
            var stored = await _catalog.LoadStoredDevicesAsync();
            var pinned = await _catalog.LoadPinnedAddressesAsync();
            await _liveTiles.RefreshAsync(stored, pinned);
            await _notifications.ObserveAsync(stored, AccessoryChangeSources.Details);

            var device = await _catalog.FindAsync(_address);
            if (device != null && Page != null)
            {
                Page.ApplyDevice(device, ReadSetting("accessory-name", device.Name));
            }

            ApplyStoredNotifications();
            var name = device == null ? DisplayNameOrHardware() : device.Name;
            var media = await ReadMediaAsync(name, Page.Profile);
            Page.ApplyMedia(media);
            await LoadCustomizeAsync(DisplayNameOrHardware());
        }

        public async Task RefreshMediaAsync()
        {
            if (Page == null || string.IsNullOrWhiteSpace(_address))
            {
                return;
            }

            var device = await _catalog.FindAsync(_address);
            var name = device == null ? Page.DisplayName : device.Name;
            var media = await ReadMediaAsync(name, Page.Profile);
            Page.ApplyMedia(media);
        }

        public async Task ToggleConnectionAsync()
        {
            if (Page == null || IsConnectionBusy)
            {
                return;
            }

            if (Page.Profile != null && Page.Profile.Kind == AccessoryKind.GenericAudioWired)
            {
                return;
            }

            var action = DeviceUseSection.For(Page.IsConnected).Action;
            IsConnectionBusy = true;
            try
            {
                if (action == DeviceUseAction.Connect)
                {
                    if (!await BluetoothOffPrompt.AllowConnectAsync(_dialogs))
                    {
                        return;
                    }

                    await _connections.ConnectAsync(_address);
                }
                else
                {
                    await _connections.DisconnectAsync(_address);
                }

                await ReloadAsync();
                if (action == DeviceUseAction.Disconnect && Page != null && Page.IsConnected)
                {
                    InlineActionStatus = "O acessório continua conectado.";
                    return;
                }

                InlineActionStatus = action == DeviceUseAction.Connect
                    ? UiCopy.Get(UiStringKeys.DeviceConnectRequested)
                    : UiCopy.Get(UiStringKeys.DeviceDisconnected);
            }
            catch (Exception exception)
            {
                InlineActionStatus = exception.Message;
            }
            finally
            {
                IsConnectionBusy = false;
            }
        }

        public async Task<bool> SetPinnedAsync(bool pinned, string displayName)
        {
            try
            {
                var device = await _catalog.FindAsync(_address)
                    ?? ConnectedDevice.Create(_address, displayName, Page != null && Page.IsConnected, batteryPercent: null);
                if (pinned)
                {
                    var created = await _liveTiles.PinAsync(device);
                    await _catalog.SetPinnedAsync(_address, created);
                    InlineActionStatus = created
                        ? UiCopy.Get(UiStringKeys.DeviceTilePinned)
                        : UiCopy.Get(UiStringKeys.DeviceTileNotPinned);
                    return created;
                }

                await _liveTiles.UnpinAsync(_address);
                await _catalog.SetPinnedAsync(_address, false);
                InlineActionStatus = UiCopy.Get(UiStringKeys.DeviceTileUnpinned);
                return false;
            }
            catch (Exception exception)
            {
                InlineActionStatus = exception.Message;
                return !pinned;
            }
        }

        public async Task<bool> IsPinnedAsync()
        {
            return await _catalog.IsPinnedAsync(_address);
        }

        protected async Task LoadSurfaceIdentityAsync()
        {
            if (Page == null || !SurfaceAccessoryCatalog.ReadsDeviceInformation(Page.Profile.Kind))
            {
                return;
            }

            ApplyCachedSurfaceIdentity();
            var serial = await ReadSurfaceStringAsync(NokiaUuids.SerialNumber);
            var firmware = await ReadSurfaceStringAsync(NokiaUuids.FirmwareRevision);
            var software = await ReadSurfaceStringAsync(NokiaUuids.SoftwareRevision);
            if (!string.IsNullOrWhiteSpace(serial))
            {
                SaveSetting(SurfacePenIdentity.SerialSettingId, serial);
            }

            if (!string.IsNullOrWhiteSpace(firmware))
            {
                SaveSetting(SurfacePenIdentity.FirmwareSettingId, firmware);
            }

            if (!string.IsNullOrWhiteSpace(software))
            {
                SaveSetting(SurfacePenIdentity.SoftwareSettingId, software);
            }

            var identity = SurfacePenIdentity.FromReads(
                Page.Profile.Kind,
                Page.IsConnected,
                serial,
                firmware,
                software,
                ReadSetting(SurfacePenIdentity.SerialSettingId, string.Empty),
                ReadSetting(SurfacePenIdentity.FirmwareSettingId, string.Empty),
                ReadSetting(SurfacePenIdentity.SoftwareSettingId, string.Empty));
            Page.ApplyIdentity(identity.SerialNumber, identity.FirmwareVersion, identity.SoftwareVersion);

            var pnp = await ReadSurfaceBytesAsync(NokiaUuids.DeviceInformation, NokiaUuids.PnpId);
            Page.ApplySurfaceProductId(SurfacePnpId.ProductIdFrom(pnp));
            try
            {
                var health = await _gatt.ReadBytesAsync(_address, NokiaUuids.Battery, NokiaUuids.BatteryHealthStatus);
                Page.ApplyBatteryHealth(SurfaceBatteryHealth.Parse(health));
            }
            catch (Exception)
            {
                Page.ApplyBatteryHealth(SurfaceBatteryHealth.Parse(null));
            }
        }

        protected void ApplyCachedSurfaceIdentity()
        {
            if (Page == null)
            {
                return;
            }

            var cached = SurfacePenIdentity.FromReads(
                Page.Profile.Kind,
                Page.IsConnected,
                serial: null,
                firmware: null,
                software: null,
                ReadSetting(SurfacePenIdentity.SerialSettingId, string.Empty),
                ReadSetting(SurfacePenIdentity.FirmwareSettingId, string.Empty),
                ReadSetting(SurfacePenIdentity.SoftwareSettingId, string.Empty));
            if (!cached.ShowsSerial && !cached.ShowsFirmware && !cached.ShowsSoftware)
            {
                return;
            }

            Page.ApplyIdentity(cached.SerialNumber, cached.FirmwareVersion, cached.SoftwareVersion);
        }

        private async Task<byte[]> ReadSurfaceBytesAsync(Guid serviceUuid, Guid characteristicUuid)
        {
            try
            {
                return await _gatt.ReadBytesAsync(_address, serviceUuid, characteristicUuid);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private async Task<string> ReadSurfaceStringAsync(Guid characteristicUuid)
        {
            try
            {
                return await _gatt.ReadStringAsync(_address, NokiaUuids.DeviceInformation, characteristicUuid);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task LoadCustomizeAsync(string displayName)
        {
            var options = new List<CustomizeOptionViewModel>();
            if (Page == null)
            {
                CustomizeOptions = options;
                OnPropertyChanged(nameof(CustomizeOptions));
                return;
            }

            foreach (var option in Page.Experience.CustomizeOptions)
            {
                var viewModel = new CustomizeOptionViewModel(option);
                viewModel.TextValue = ReadSetting(option.Id, option.Id == "accessory-name" ? displayName : string.Empty);
                if (option.Id == "accessory-name" && string.IsNullOrWhiteSpace(ReadSetting(option.Id, string.Empty)))
                {
                    viewModel.TextValue = displayName;
                }

                viewModel.IsOn = ReadSetting(option.Id, TreasureTagAlertPolicy.DefaultToggleValue(option.Id)) == "1";
                if (option.Id == TreasureTagAlertPolicy.LinkLossOptionId
                    && Page != null
                    && TreasureTagMuteChrome.AppliesTo(Page.Profile.Kind)
                    && TreasureTagMuteChrome.IsMuted(ReadSetting(DeviceNotificationCatalog.MuteOptionId, "0")))
                {
                    viewModel.IsOn = false;
                }
                viewModel.ChoiceValue = UiChoiceMap.ToStored(ReadSetting(option.Id, DefaultChoice(option.Id)));
                if (option.ControlKind == CustomizeControlKind.Time)
                {
                    viewModel.TextValue = ReadSetting(option.Id, DefaultTime(option.Id));
                }

                var sliderDefault = option.Id == SurfacePenPressureCurve.OptionId
                    ? SurfacePenPressureCurve.DefaultLevel.ToString()
                    : option.Id == SurfaceMouseSettings.DpiOptionId
                        ? SurfaceMouse2022Hid.DefaultDpi.ToString()
                        : option.Minimum.ToString();
                var storedSlider = ReadSetting(option.Id, sliderDefault);
                double sliderValue;
                if (double.TryParse(storedSlider, out sliderValue))
                {
                    viewModel.SliderValue = sliderValue;
                }

                if (option.Id == "day-brightness" && option.CharacteristicUuid.HasValue && option.ServiceUuid.HasValue
                    && string.IsNullOrWhiteSpace(ReadSetting(option.Id, string.Empty)))
                {
                    try
                    {
                        var deviceLevel = await _gatt.ReadByteAsync(_address, option.ServiceUuid.Value, option.CharacteristicUuid.Value);
                        if (deviceLevel.HasValue)
                        {
                            viewModel.ChoiceValue = MyrskyBrightness.LabelFor(deviceLevel.Value);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                options.Add(viewModel);
            }

            await ApplySurfaceHidReadsAsync(options);
            CustomizeOptions = options;
            OnPropertyChanged(nameof(CustomizeOptions));
        }

        private async Task ApplySurfaceHidReadsAsync(List<CustomizeOptionViewModel> options)
        {
            if (_hid == null || Page == null)
            {
                return;
            }

            foreach (var viewModel in options)
            {
                try
                {
                    if (viewModel.Option.Id == SurfacePenPressureCurve.OptionId)
                    {
                        var curve = await _hid.ReadPenPressureAsync();
                        if (curve.HasValue)
                        {
                            viewModel.SliderValue = curve.Value;
                        }
                    }
                    else if (viewModel.Option.Id == SurfaceMouseSettings.DpiOptionId)
                    {
                        var dpi = await _hid.ReadMouseDpiAsync();
                        if (dpi.HasValue)
                        {
                            viewModel.SliderValue = dpi.Value;
                        }
                    }
                    else if (viewModel.Option.Id == SurfaceMouseSettings.ReverseWheelOptionId)
                    {
                        var reverse = await _hid.ReadMouseReverseWheelAsync();
                        if (reverse.HasValue)
                        {
                            viewModel.IsOn = reverse.Value;
                        }
                    }
                    else if (viewModel.Option.Id == SurfaceKeyboardSettings.EmojiKeyOptionId)
                    {
                        var emoji = await _hid.ReadKeyboardEmojiAsync();
                        if (emoji.HasValue)
                        {
                            viewModel.ChoiceValue = emoji.Value
                                ? SurfaceKeyboardSettings.EmojiChoice
                                : SurfaceKeyboardSettings.WindowsChoice;
                        }
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        public void SaveCustomizeText(CustomizeOptionViewModel viewModel, string text)
        {
            if (viewModel == null)
            {
                return;
            }

            viewModel.TextValue = text;
            SaveSetting(viewModel.Option.Id, text);
        }

        public async Task<bool> ApplyCustomizeToggleAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return false;
            }

            if (viewModel.Option.Id == SurfaceMouseSettings.ReverseWheelOptionId)
            {
                return await ApplySurfaceHidToggleAsync(viewModel, () => _hid.WriteMouseReverseWheelAsync(viewModel.IsOn));
            }

            if (!viewModel.HasGattCommand)
            {
                SaveSetting(viewModel.Option.Id, viewModel.IsOn ? "1" : "0");
                CustomizeStatus = UiCopy.Get(UiStringKeys.DeviceOptionSavedNoGatt);
                return true;
            }

            try
            {
                var value = await ResolveToggleValueAsync(viewModel);
                await _gatt.WriteByteAsync(
                    _address,
                    viewModel.Option.ServiceUuid.Value,
                    viewModel.Option.CharacteristicUuid.Value,
                    value,
                    false);
                SaveSetting(viewModel.Option.Id, viewModel.IsOn ? "1" : "0");
                if (viewModel.Option.Id == TreasureTagAlertPolicy.LinkLossOptionId)
                {
                    await SyncMuteWithLinkLossAsync(viewModel.IsOn);
                }

                CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceGattSent, viewModel.Title);
                return true;
            }
            catch (Exception exception)
            {
                CustomizeStatus = exception.Message;
                return false;
            }
        }

        public async Task ApplyCustomizeSliderAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return;
            }

            if (viewModel.Option.Id == SurfacePenPressureCurve.OptionId)
            {
                await ApplySurfaceHidSliderAsync(viewModel, () => _hid.WritePenPressureAsync((int)Math.Round(viewModel.SliderValue)));
                return;
            }

            if (viewModel.Option.Id == SurfaceMouseSettings.DpiOptionId)
            {
                viewModel.SliderValue = SurfaceMouse2022Hid.ClampDpi((int)Math.Round(viewModel.SliderValue));
                await ApplySurfaceHidSliderAsync(viewModel, () => _hid.WriteMouseDpiAsync((int)viewModel.SliderValue));
                return;
            }

            if (!viewModel.HasGattCommand)
            {
                SaveSetting(viewModel.Option.Id, ((int)viewModel.SliderValue).ToString());
                return;
            }

            var sliderValue = (int)viewModel.SliderValue;
            try
            {
                await _gatt.WriteByteAsync(
                    _address,
                    viewModel.Option.ServiceUuid.Value,
                    viewModel.Option.CharacteristicUuid.Value,
                    (byte)sliderValue,
                    false);
                SaveSetting(viewModel.Option.Id, sliderValue.ToString());
                CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceGattSent, viewModel.Title);
            }
            catch (Exception exception)
            {
                CustomizeStatus = exception.Message;
            }
        }

        public void SaveCustomizeChoice(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return;
            }

            SaveSetting(viewModel.Option.Id, viewModel.ChoiceValue);
            CustomizeStatus = viewModel.HasGattCommand
                ? UiCopy.Get(UiStringKeys.DeviceOptionUpdated)
                : UiCopy.Get(UiStringKeys.DeviceOptionSavedNoGatt);
        }

        public async Task ApplyCustomizeChoiceAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return;
            }

            if (viewModel.Option.Id == SurfaceKeyboardSettings.EmojiKeyOptionId)
            {
                var emoji = viewModel.ChoiceValue == SurfaceKeyboardSettings.EmojiChoice;
                try
                {
                    if (_hid != null)
                    {
                        await _hid.WriteKeyboardEmojiAsync(emoji);
                    }

                    SaveSetting(viewModel.Option.Id, viewModel.ChoiceValue);
                    CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceGattSent, viewModel.Title);
                }
                catch (Exception exception)
                {
                    SaveSetting(viewModel.Option.Id, viewModel.ChoiceValue);
                    CustomizeStatus = exception.Message;
                }

                return;
            }

            SaveCustomizeChoice(viewModel);
        }

        public async Task ApplyCustomizeActionAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return;
            }

            try
            {
                if (_hid != null && viewModel.Option.Id == SurfaceMouseSettings.ResetOptionId)
                {
                    await _hid.ResetMouseKeyboardAsync();
                }
                else if (_hid != null && viewModel.Option.Id == SurfaceKeyboardSettings.ResetOptionId)
                {
                    await _hid.ResetKeyboardAsync();
                }

                if (viewModel.Option.Id == SurfaceMouseSettings.ResetOptionId)
                {
                    SaveSetting(SurfaceMouseSettings.DpiOptionId, SurfaceMouse2022Hid.DefaultDpi.ToString());
                    SaveSetting(SurfaceMouseSettings.ReverseWheelOptionId, "0");
                    SaveSetting(SurfaceMouseSettings.ButtonAssignmentOptionId, DeviceChoiceIds.Default);
                }

                if (viewModel.Option.Id == SurfaceKeyboardSettings.ResetOptionId)
                {
                    SaveSetting(SurfaceKeyboardSettings.EmojiKeyOptionId, SurfaceKeyboardSettings.EmojiChoice);
                }

                CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceGattSent, viewModel.Title);
            }
            catch (Exception exception)
            {
                CustomizeStatus = exception.Message;
            }
        }

        private async Task<bool> ApplySurfaceHidToggleAsync(CustomizeOptionViewModel viewModel, Func<Task> write)
        {
            try
            {
                if (_hid != null)
                {
                    await write();
                }

                SaveSetting(viewModel.Option.Id, viewModel.IsOn ? "1" : "0");
                CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceGattSent, viewModel.Title);
                return true;
            }
            catch (Exception exception)
            {
                SaveSetting(viewModel.Option.Id, viewModel.IsOn ? "1" : "0");
                CustomizeStatus = exception.Message;
                return true;
            }
        }

        private async Task ApplySurfaceHidSliderAsync(CustomizeOptionViewModel viewModel, Func<Task> write)
        {
            var sliderValue = (int)Math.Round(viewModel.SliderValue);
            try
            {
                if (_hid != null)
                {
                    await write();
                }

                SaveSetting(viewModel.Option.Id, sliderValue.ToString());
                CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceGattSent, viewModel.Title);
            }
            catch (Exception exception)
            {
                SaveSetting(viewModel.Option.Id, sliderValue.ToString());
                CustomizeStatus = exception.Message;
            }
        }

        public async Task<bool> ApplyMyrskyLightingAsync(string optionId, string newValue)
        {
            var dayLabel = optionId == "day-brightness" ? newValue : ReadSetting("day-brightness", DefaultChoice("day-brightness"));
            var nightLabel = optionId == "night-brightness" ? newValue : ReadSetting("night-brightness", DefaultChoice("night-brightness"));
            var start = ParseTime(optionId == "night-start" ? newValue : ReadSetting("night-start", DefaultTime("night-start")), DefaultTime("night-start"));
            var end = ParseTime(optionId == "night-end" ? newValue : ReadSetting("night-end", DefaultTime("night-end")), DefaultTime("night-end"));
            var active = MyrskyNightMode.ResolveActiveLevel(
                DateTime.Now,
                MyrskyBrightness.LevelFromLabel(UiChoiceMap.ToStored(dayLabel)),
                MyrskyBrightness.LevelFromLabel(UiChoiceMap.ToStored(nightLabel)),
                start,
                end);
            try
            {
                await _gatt.WriteByteAsync(
                    _address,
                    NokiaUuids.MyrskyService,
                    NokiaUuids.MyrskyLightIntensity,
                    (byte)active,
                    false);
                SaveSetting(optionId, newValue);
                CustomizeStatus = UiCopy.Format(UiStringKeys.DeviceBrightness, UiChoiceMap.ToDisplay(MyrskyBrightness.LabelFor(active)));
                return true;
            }
            catch (Exception exception)
            {
                CustomizeStatus = exception.Message;
                return false;
            }
        }

        public async Task<string> RunActionAsync(AccessoryAction action)
        {
            if (action == null || !action.CharacteristicUuid.HasValue || !action.ServiceUuid.HasValue || !action.WriteValue.HasValue)
            {
                return UiCopy.Get(UiStringKeys.DeviceNoGattAction);
            }

            try
            {
                await _gatt.WriteByteAsync(
                    _address,
                    action.ServiceUuid.Value,
                    action.CharacteristicUuid.Value,
                    action.WriteValue.Value,
                    action.WriteWithoutResponse);
                return UiCopy.Format(UiStringKeys.DeviceActionSent, UiDeviceCopy.ActionTitleForId(action.Id, action.Title));
            }
            catch (Exception exception)
            {
                return exception.Message;
            }
        }

        public void BeginCustomIconPick()
        {
            _reminderChoice.BeginCustomPick();
            OnPropertyChanged(nameof(ReminderKind));
        }

        public void CancelCustomIconPick()
        {
            _reminderChoice.CancelCustomPick();
            OnPropertyChanged(nameof(ReminderKind));
        }

        public async Task SelectReminderIconAsync(TreasureTagReminderIconKind kind, byte[] customImage = null)
        {
            _reminderChoice.Select(kind, customImage);
            Page?.ApplyReminderOverlay(null);
            await PersistReminderIconAsync();
            await ApplyReminderIconToPageAsync();
            OnPropertyChanged(nameof(ReminderKind));
            CustomizeStatus = UiCopy.Get(UiStringKeys.DeviceOptionSavedNoGatt);
        }

        public Task<string> PlaySoundAsync()
        {
            return TogglePlaySoundAsync(TreasureTagPlaySoundSurface.Overview);
        }

        public async Task<string> TogglePlaySoundAsync(TreasureTagPlaySoundSurface surface)
        {
            var command = _playSound.Request(surface);
            return await ApplyPlaySoundCommandAsync(command, revertStartOnFailure: true);
        }

        public async Task<string> StopPlaySoundIfNeededAsync()
        {
            StopPlaySoundTimer();
            var command = _playSound.StopIfPlaying();
            NotifyPlaySoundChanged();
            if (command.Kind == TreasureTagPlaySoundCommandKind.None)
            {
                return string.Empty;
            }

            return await WriteImmediateAlertAsync(command.WriteLevel.Value);
        }

        private async void PlaySoundTimer_Tick(object sender, object e)
        {
            TreasureTagPlaySoundCommand command;
            if (_playSound.Surface == TreasureTagPlaySoundSurface.Overview)
            {
                StopPlaySoundTimer();
                command = _playSound.OnOverviewTimeout();
            }
            else
            {
                command = _playSound.OnFindLoopTick();
            }

            if (command.Kind == TreasureTagPlaySoundCommandKind.None)
            {
                StopPlaySoundTimer();
                return;
            }

            if (command.Kind == TreasureTagPlaySoundCommandKind.Stop)
            {
                NotifyPlaySoundChanged();
            }

            try
            {
                await WriteImmediateAlertAsync(command.WriteLevel.Value);
            }
            catch (Exception)
            {
            }

            NotifyPlaySoundChanged();
        }

        private async Task<string> ApplyPlaySoundCommandAsync(
            TreasureTagPlaySoundCommand command,
            bool revertStartOnFailure)
        {
            if (command.Kind == TreasureTagPlaySoundCommandKind.Stop
                || command.Kind == TreasureTagPlaySoundCommandKind.None)
            {
                StopPlaySoundTimer();
            }

            if (command.Kind == TreasureTagPlaySoundCommandKind.None || !command.WriteLevel.HasValue)
            {
                NotifyPlaySoundChanged();
                return string.Empty;
            }

            if (TreasureTagPlaySoundChrome.UpdatesTitleBeforeGattResponse)
            {
                NotifyPlaySoundChanged();
            }

            try
            {
                var status = await WriteImmediateAlertAsync(command.WriteLevel.Value);
                if (command.TimerInterval.HasValue
                    && (command.Kind == TreasureTagPlaySoundCommandKind.StartOverview
                        || command.Kind == TreasureTagPlaySoundCommandKind.StartFindLoop))
                {
                    StartPlaySoundTimer(command.TimerInterval.Value);
                }

                NotifyPlaySoundChanged();
                return status;
            }
            catch (Exception exception)
            {
                StopPlaySoundTimer();
                if (revertStartOnFailure)
                {
                    _playSound.StopIfPlaying();
                }

                NotifyPlaySoundChanged();
                return exception.Message;
            }
        }

        private async Task<string> WriteImmediateAlertAsync(byte level)
        {
            await _playSoundWriteGate.WaitAsync();
            try
            {
                await _gatt.WriteByteAsync(
                    _address,
                    NokiaUuids.ImmediateAlert,
                    NokiaUuids.AlertLevel,
                    level,
                    true);
                var actionId = level == TreasureTagPlaySoundChrome.StopLevel ? "stop-alert" : "play-alert";
                return UiCopy.Format(UiStringKeys.DeviceActionSent, UiDeviceCopy.ActionTitleForId(actionId, actionId));
            }
            finally
            {
                _playSoundWriteGate.Release();
            }
        }

        private void StartPlaySoundTimer(TimeSpan interval)
        {
            _playSoundTimer.Stop();
            _playSoundTimer.Interval = interval;
            _playSoundTimer.Start();
        }

        private void StopPlaySoundTimer()
        {
            _playSoundTimer.Stop();
        }

        private void NotifyPlaySoundChanged()
        {
            PlaySoundChanged?.Invoke(this, EventArgs.Empty);
        }

        public async Task LoadExclusionsAsync()
        {
            ExclusionStatus = UiCopy.Get(UiStringKeys.DeviceExclusionRequesting);
            var apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in WinRtNotificationExclusionStore.LoadApps())
            {
                apps[pair.Key] = pair.Value;
            }

            var usedMonitorFallback = false;
            try
            {
                var listener = UserNotificationListener.Current;
                var access = listener.GetAccessStatus();
                if (access != UserNotificationListenerAccessStatus.Allowed)
                {
                    access = await listener.RequestAccessAsync();
                }

                if (access == UserNotificationListenerAccessStatus.Allowed)
                {
                    var notifications = await listener.GetNotificationsAsync(NotificationKinds.Toast);
                    foreach (var notification in notifications)
                    {
                        try
                        {
                            var appId = notification.AppInfo == null ? string.Empty : notification.AppInfo.AppUserModelId;
                            var appName = notification.AppInfo == null || notification.AppInfo.DisplayInfo == null
                                ? string.Empty
                                : notification.AppInfo.DisplayInfo.DisplayName;
                            var remembered = NotificationAppCatalog.Remember(apps, appId, appName);
                            apps.Clear();
                            foreach (var rememberedPair in remembered)
                            {
                                apps[rememberedPair.Key] = rememberedPair.Value;
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }

                    WinRtNotificationExclusionStore.SaveApps(apps);
                    ExclusionStatus = apps.Count == 0
                        ? UiCopy.Get(UiStringKeys.DeviceExclusionEmpty)
                        : string.Empty;
                }
                else
                {
                    usedMonitorFallback = true;
                    ExclusionStatus = apps.Count == 0
                        ? UiCopy.Get(UiStringKeys.DeviceExclusionNoAccess)
                        : UiCopy.Get(UiStringKeys.DeviceExclusionMonitorFallback);
                }
            }
            catch (Exception)
            {
                usedMonitorFallback = true;
                ExclusionStatus = apps.Count == 0
                    ? UiCopy.Get(UiStringKeys.DeviceExclusionNoAccess)
                    : UiCopy.Get(UiStringKeys.DeviceExclusionMonitorFallback);
            }

            if (usedMonitorFallback && apps.Count > 0 && string.IsNullOrWhiteSpace(ExclusionStatus))
            {
                ExclusionStatus = UiCopy.Get(UiStringKeys.DeviceExclusionMonitorFallback);
            }

            var selected = new HashSet<string>(
                UsesInclusionList
                    ? WinRtNotificationInclusionStore.Load(_address)
                    : WinRtNotificationExclusionStore.LoadExclusions(),
                StringComparer.OrdinalIgnoreCase);
            var history = await _exclusionHistory.LoadAllAsync().ConfigureAwait(true);
            ExclusionApps = apps
                .OrderBy(item => NotificationAppCatalog.ResolveDisplayName(item.Key, item.Value), StringComparer.OrdinalIgnoreCase)
                .Select(pair =>
                {
                    NotificationExclusionHistory row;
                    history.TryGetValue(pair.Key, out row);
                    var included = selected.Contains(pair.Key);
                    return new ExclusionAppViewModel(
                        pair.Key,
                        pair.Value,
                        UsesInclusionList
                            ? TreasureTagInclusionChrome.DisplayedAlert(IsTagAlertEnabled, included)
                            : included,
                        row == null ? 0 : row.IgnoredCount,
                        row == null ? null : row.LastBlinkBlockedAtUtc,
                        UsesInclusionList);
                })
                .ToList();
            foreach (var app in ExclusionApps)
            {
                await _icons.LoadAsync(app).ConfigureAwait(true);
            }

            ApplyExclusionFilter(_exclusionQuery);
            OnPropertyChanged(nameof(ExclusionApps));
        }

        public void ApplyExclusionFilter(string query)
        {
            _exclusionQuery = query ?? string.Empty;
            VisibleExclusionApps = ExclusionAppSearch.Filter(
                ExclusionApps,
                _exclusionQuery,
                app => app.DisplayName,
                app => app.AppId);
            OnPropertyChanged(nameof(VisibleExclusionApps));
        }

        public Task OpenExclusionDetailsAsync(ExclusionAppViewModel app)
        {
            return _dialogs.ShowExclusionDetailsAsync(app);
        }

        public async Task SetExclusionAsync(ExclusionAppViewModel app, bool excluded)
        {
            if (app == null)
            {
                return;
            }

            if (UsesInclusionList && !CanEditInclusionApps)
            {
                app.IsExcluded = false;
                return;
            }

            app.IsExcluded = excluded;
            if (UsesInclusionList)
            {
                var inclusions = new HashSet<string>(WinRtNotificationInclusionStore.Load(_address), StringComparer.OrdinalIgnoreCase);
                if (excluded)
                {
                    inclusions.Add(app.AppId);
                }
                else
                {
                    inclusions.Remove(app.AppId);
                }

                WinRtNotificationInclusionStore.Save(_address, inclusions);
                return;
            }

            var current = new HashSet<string>(WinRtNotificationExclusionStore.LoadExclusions(), StringComparer.OrdinalIgnoreCase);
            if (excluded)
            {
                current.Add(app.AppId);
                var blockedAt = DateTime.UtcNow;
                await _exclusionHistory.RecordBlinkBlockedAsync(app.AppId, blockedAt).ConfigureAwait(true);
                app.MarkBlocked(blockedAt);
            }
            else
            {
                current.Remove(app.AppId);
            }

            WinRtNotificationExclusionStore.SaveExclusions(current);
        }

        public static IReadOnlyList<string> ChoicesFor(string optionId, AccessoryKind kind)
        {
            switch (optionId)
            {
                case "day-brightness":
                case "night-brightness":
                    return MyrskyBrightness.Labels;
                case "voice-language":
                    return VoicePromptLanguages.For(kind);
                case "send-double-press":
                case "send-long-press":
                case "menu-double-press":
                case "menu-long-press":
                    return new[]
                    {
                        DeviceChoiceIds.Off,
                        DeviceChoiceIds.Call,
                        DeviceChoiceIds.DialLast,
                        DeviceChoiceIds.VoiceCommand
                    };
                case "reminder-icon":
                    return new[]
                    {
                        DeviceChoiceIds.Keys,
                        DeviceChoiceIds.Bag,
                        DeviceChoiceIds.Wallet,
                        DeviceChoiceIds.Backpack,
                        DeviceChoiceIds.Other
                    };
                case "jbl-noise-control":
                    return new[]
                    {
                        JblChoiceIds.NoiseOff,
                        JblChoiceIds.NoiseCancelling,
                        JblChoiceIds.AmbientAware,
                        JblChoiceIds.TalkThru
                    };
                case "jbl-bass-boost":
                    return new[] { JblChoiceIds.BassOff, JblChoiceIds.Bass1, JblChoiceIds.Bass2 };
                case SurfaceKeyboardSettings.EmojiKeyOptionId:
                    return new[]
                    {
                        SurfaceKeyboardSettings.EmojiChoice,
                        SurfaceKeyboardSettings.WindowsChoice
                    };
                case SurfaceMouseSettings.ButtonAssignmentOptionId:
                    return new[]
                    {
                        DeviceChoiceIds.Default,
                        DeviceChoiceIds.Off
                    };
                case "jbl-light-pattern":
                    return new[]
                    {
                        JblChoiceIds.LightOff,
                        JblChoiceIds.LightRock,
                        JblChoiceIds.LightNeon,
                        JblChoiceIds.LightClub,
                        JblChoiceIds.LightFlow
                    };
                default:
                    return new[] { DeviceChoiceIds.Default };
            }
        }

        public static string DefaultChoice(string optionId)
        {
            if (optionId == "day-brightness" || optionId == "night-brightness")
            {
                return DeviceChoiceIds.Off;
            }

            if (optionId == SurfaceKeyboardSettings.EmojiKeyOptionId)
            {
                return SurfaceKeyboardSettings.EmojiChoice;
            }

            if (optionId == SurfaceMouseSettings.ButtonAssignmentOptionId)
            {
                return DeviceChoiceIds.Default;
            }

            return string.Empty;
        }

        public static string DefaultTime(string optionId)
        {
            if (optionId == "night-end" || optionId == QuietTimePolicy.EndOptionId)
            {
                return QuietTimePolicy.DefaultEnd;
            }

            return QuietTimePolicy.DefaultStart;
        }

        public static bool IsMyrskyBrightness(string optionId)
        {
            return optionId == "day-brightness" || optionId == "night-brightness";
        }

        private async Task<AccessoryMediaStatus> ReadMediaAsync(string name, AccessoryProfile profile)
        {
            try
            {
                return await _media.ReadAsync(name, profile);
            }
            catch (Exception)
            {
                return AccessoryMediaResolver.Resolve(
                    name,
                    profile,
                    Array.Empty<AudioEndpointSnapshot>(),
                    null,
                    null);
            }
        }

        protected async Task LoadReminderIconAsync()
        {
            if (Page == null || !ShowsReminderGrid)
            {
                return;
            }

            await _reminderIcons.InitializeAsync();
            var stored = await _reminderIcons.LoadAsync(_address);
            if (stored == null)
            {
                _reminderChoice.Load(TreasureTagReminderIconKind.Default, null);
            }
            else
            {
                _reminderChoice.Load(stored.Kind, stored.CustomImageBytes);
            }

            await ApplyReminderIconToPageAsync();
            OnPropertyChanged(nameof(ReminderKind));
            OnPropertyChanged(nameof(CustomReminderImage));
            OnPropertyChanged(nameof(ShowsReminderGrid));
            OnPropertyChanged(nameof(ShowsButtonHint));
        }

        private async Task PersistReminderIconAsync()
        {
            if (string.IsNullOrWhiteSpace(_address) || !ShowsReminderGrid)
            {
                return;
            }

            if (_reminderChoice.Kind == TreasureTagReminderIconKind.Custom
                && (_reminderChoice.CustomImageBytes == null || _reminderChoice.CustomImageBytes.Length == 0))
            {
                return;
            }

            var selection = new TreasureTagReminderSelection(
                _address,
                _reminderChoice.Kind,
                _reminderChoice.CustomImageBytes);
            await _reminderIcons.SaveAsync(selection);
            try
            {
                await TreasureTagReminderIconResolver.PersistCustomFileAsync(selection);
            }
            catch (Exception)
            {
            }
            var stored = await _catalog.LoadStoredDevicesAsync();
            var pinned = await _catalog.LoadPinnedAddressesAsync();
            await _liveTiles.RefreshAsync(stored, pinned);
        }

        private async Task ApplyReminderIconToPageAsync()
        {
            if (Page == null || !ShowsReminderGrid)
            {
                return;
            }

            var visual = await TreasureTagReminderIconResolver.ResolveAsync(
                Page.Profile.IconKey,
                _address,
                _reminderIcons);
            Page.ApplyReminderOverlay(visual.OverlayUri);
        }

        protected async Task ClearLatchedChargerBlinkAsync()
        {
            if (Page == null
                || Page.Profile.Kind != AccessoryKind.WirelessCharger
                || !Page.IsConnected
                || !WinRtNotificationBlinkState.ShouldClearLatchedBlink())
            {
                return;
            }

            try
            {
                await _blink.ClearAsync(_address);
            }
            catch (Exception)
            {
            }
        }

        private async Task LoadLastLocationAsync()
        {
            if (string.IsNullOrWhiteSpace(_address))
            {
                ClearLastLocation();
                return;
            }

            try
            {
                var location = await _locations.LoadAsync(_address);
                if (location == null || string.IsNullOrWhiteSpace(location.PlaceName))
                {
                    ClearLastLocation();
                    return;
                }

                LastLocationPlace = location.PlaceName;
                LastLocationLatitude = location.Latitude;
                LastLocationLongitude = location.Longitude;
            }
            catch (Exception)
            {
                ClearLastLocation();
            }
        }

        private void ClearLastLocation()
        {
            LastLocationPlace = string.Empty;
            LastLocationLatitude = null;
            LastLocationLongitude = null;
        }

        private async Task<byte> ResolveToggleValueAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel.Option.Id == "link-loss-alert")
            {
                return viewModel.IsOn ? LinkLossAlertOn : LinkLossAlertOff;
            }

            if (viewModel.Option.Id == "motion-detection")
            {
                var current = await _gatt.ReadByteAsync(
                    _address,
                    viewModel.Option.ServiceUuid.Value,
                    viewModel.Option.CharacteristicUuid.Value) ?? 0;
                var enabled = (current & MotionDetectionBit) == MotionDetectionBit;
                if (enabled != viewModel.IsOn)
                {
                    current ^= MotionDetectionBit;
                }

                return current;
            }

            return (byte)(viewModel.IsOn ? 1 : 0);
        }

        private static async Task RequestNotificationAccessAsync()
        {
            var listener = UserNotificationListener.Current;
            if (listener.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed)
            {
                await listener.RequestAccessAsync();
            }
        }

        private static TimeSpan ParseTime(string value, string fallback)
        {
            TimeSpan parsed;
            if (TimeSpan.TryParse(value, out parsed))
            {
                return parsed;
            }

            return TimeSpan.Parse(fallback);
        }
    }
}
