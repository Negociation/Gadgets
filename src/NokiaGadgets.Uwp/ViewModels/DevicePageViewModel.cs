using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media.Imaging;

namespace NokiaGadgets.Uwp.ViewModels
{
    public class DevicePageViewModel : INotifyPropertyChanged
    {
        private DevicePageMediaState _media = DevicePageMediaState.Pending();

        public DevicePageViewModel(
            DevicePageModel model,
            AccessoryProfile profile,
            AccessoryExperience experience,
            string displayName)
        {
            HardwareName = model.DisplayName;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? model.DisplayName : displayName;
            ApplyModel(model, profile, experience);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public string BluetoothAddress { get; private set; }

        public string HardwareName { get; private set; }

        public string DisplayName { get; private set; }

        public BitmapImage IconSource { get; private set; }

        public BitmapImage ListIconSource { get; private set; }

        public BitmapImage OverlayIconSource { get; private set; }

        public Visibility OverlayVisibility { get; private set; }

        public bool IsConnected { get; private set; }

        public Visibility ConnectionVisibility { get; private set; }

        public string ConnectionText { get; private set; }

        public Visibility BatteryVisibility { get; private set; }

        public string BatteryGlyph { get; private set; }

        public string BatteryText { get; private set; }

        public Visibility BluetoothVisibility { get; private set; }

        public Visibility MuteVisibility { get; private set; }

        public string MuteGlyph { get; private set; }

        public Visibility CompactIconVisibility { get; private set; }

        public Visibility AudioVisibility => _media.ShowsAudio ? Visibility.Visible : Visibility.Collapsed;

        public double AudioOpacity => _media.AudioOpacity;

        public Visibility MicrophoneVisibility => _media.ShowsMicrophone ? Visibility.Visible : Visibility.Collapsed;

        public double MicrophoneOpacity => _media.MicrophoneOpacity;

        public Visibility InUseVisibility => _media.ShowsInUse ? Visibility.Visible : Visibility.Collapsed;

        public string InUseText => _media.ShowsInUse ? UiCopy.Get(UiStringKeys.DeviceInUse) : string.Empty;

        public Visibility ProgressVisibility => _media.ShowsProgress ? Visibility.Visible : Visibility.Collapsed;

        public Visibility HeroDetailsVisibility => _media.ShowsHeroDetails ? Visibility.Visible : Visibility.Collapsed;

        public string TransportText { get; private set; }

        public string ProfileText { get; private set; }

        public string TransportLine => TransportText + " · " + ProfileText;

        public string? SerialNumber { get; private set; }

        public string SerialText { get; private set; }

        public Visibility SerialVisibility { get; private set; }

        public string FirmwareText { get; private set; }

        public Visibility FirmwareVisibility { get; private set; }

        public string SoftwareText { get; private set; }

        public Visibility SoftwareVisibility { get; private set; }

        public IReadOnlyList<DeviceOptionViewModel> Options { get; private set; }

        public IReadOnlyList<DeviceNotificationOptionViewModel> NotificationOptions { get; private set; }

        public IReadOnlyList<object> OverviewItems { get; private set; }

        public AccessoryProfile Profile { get; private set; }

        public AccessoryExperience Experience { get; private set; }

        public ushort? ProductId { get; private set; }

        public string BatteryHealthText { get; private set; } = string.Empty;

        public Visibility BatteryHealthVisibility { get; private set; } = Visibility.Collapsed;

        public void ApplySurfaceProductId(ushort? productId)
        {
            ProductId = productId;
            if (Profile != null)
            {
                Experience = AccessoryPivotCatalog.For(Profile.Kind, productId);
            }
        }

        public void ApplyBatteryHealth(SurfaceBatteryHealth health)
        {
            if (!IsConnected || health == null || !health.HasValue)
            {
                BatteryHealthText = string.Empty;
                BatteryHealthVisibility = Visibility.Collapsed;
                return;
            }

            BatteryHealthText = health.CycleCount.HasValue
                ? UiCopy.Format(UiStringKeys.DeviceBatteryHealthCycles, health.CycleCount.Value)
                : UiCopy.Get(UiStringKeys.DeviceBatteryHealth);
            BatteryHealthVisibility = Visibility.Visible;
        }

        public async System.Threading.Tasks.Task InitAsync(
            DeviceCatalogService catalog,
            WinRtAudioEndpointReader mediaReader)
        {
            var device = await catalog.FindAsync(BluetoothAddress);
            if (device != null)
            {
                ApplyDevice(device, DisplayName);
            }

            AccessoryMediaStatus media;
            try
            {
                media = await mediaReader.ReadAsync(HardwareName, Profile);
            }
            catch (System.Exception)
            {
                media = AccessoryMediaResolver.Resolve(
                    HardwareName,
                    Profile,
                    System.Array.Empty<AudioEndpointSnapshot>(),
                    null,
                    null);
            }

            ApplyMedia(media);
        }

        public void ApplyMedia(AccessoryMediaStatus media)
        {
            _media = DevicePageMediaState.Ready(media);
            RaiseMedia();
        }

        public virtual void ApplyMute(bool isMuted)
        {
            var showsMute = Profile != null && TreasureTagMuteChrome.AppliesTo(Profile.Kind) && IsConnected;
            MuteVisibility = showsMute ? Visibility.Visible : Visibility.Collapsed;
            MuteGlyph = TreasureTagMuteChrome.GlyphFor(isMuted);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteGlyph)));
        }

        public virtual void ApplyReminderOverlay(string overlayUri)
        {
            if (string.IsNullOrWhiteSpace(overlayUri))
            {
                OverlayIconSource = null;
                OverlayVisibility = Visibility.Collapsed;
            }
            else
            {
                OverlayIconSource = new BitmapImage(new System.Uri(overlayUri));
                OverlayVisibility = Visibility.Visible;
            }

            RaiseHero();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OverlayIconSource)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OverlayVisibility)));
        }

        public void ApplyDevice(ConnectedDevice device, string displayName)
        {
            HardwareName = device.Name;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? device.Name : displayName;
            var model = DevicePageFactory.Create(
                device.BluetoothAddress,
                device.Name,
                device.IsConnected,
                device.BatteryPercent,
                device.IsCharging,
                audioLink: device.AudioLink,
                hasMicrophone: device.HasMicrophone);
            var profile = NokiaAccessoryCatalog.Resolve(device);
            ApplyModel(model, profile, AccessoryPivotCatalog.For(profile.Kind, ProductId));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
        }

        private void ApplyModel(DevicePageModel model, AccessoryProfile profile, AccessoryExperience experience)
        {
            BluetoothAddress = model.BluetoothAddress;
            var appliesReminder = TreasureTagComposedIcon.AppliesTo(model.IconKey);
            var heroUri = appliesReminder
                ? TreasureTagComposedIcon.BaseUriForHero(model.IconKey)
                : ListingTileIcon.UriForHero(model.IconKey);
            IconSource = new BitmapImage(new System.Uri(heroUri));
            ListIconSource = new BitmapImage(new System.Uri(
                appliesReminder
                    ? TreasureTagComposedIcon.BaseUriForListing(model.IconKey)
                    : ListingTileIcon.UriForCompactBar(model.IconKey)));
            if (appliesReminder)
            {
                OverlayIconSource = new BitmapImage(new System.Uri(
                    TreasureTagComposedIcon.OverlayUri(TreasureTagReminderIconKind.Default)));
                OverlayVisibility = Visibility.Visible;
            }
            else
            {
                OverlayIconSource = null;
                OverlayVisibility = Visibility.Collapsed;
            }
            IsConnected = model.IsConnected;
            ConnectionVisibility = model.ShowsConnectionStatus ? Visibility.Visible : Visibility.Collapsed;
            ConnectionText = model.IsConnected ? UiCopy.Get(UiStringKeys.StatusConnected) : string.Empty;
            var badge = BatteryBadge.ForDevice(
                ConnectedDevice.Create(
                    model.BluetoothAddress,
                    model.DisplayName,
                    model.IsConnected,
                    model.BatteryPercent,
                    model.IsCharging),
                profile);
            BatteryText = badge.Text;
            BatteryGlyph = badge.Glyph;
            BatteryVisibility = badge.IsVisible ? Visibility.Visible : Visibility.Collapsed;
            if (!IsConnected)
            {
                BatteryHealthText = string.Empty;
                BatteryHealthVisibility = Visibility.Collapsed;
            }
            BluetoothVisibility = profile.Transport == AccessoryTransport.Nfc
                || profile.Transport == AccessoryTransport.Wired
                || profile.Kind == AccessoryKind.GenericAudioWired
                ? Visibility.Collapsed
                : Visibility.Visible;
            CompactIconVisibility = DeviceCompactBarChrome.ShowsIcon(model.IconKey)
                ? Visibility.Visible
                : Visibility.Collapsed;
            TransportText = UiDeviceCopy.Transport(profile.Transport);
            ProfileText = profile.DisplayName;
            Profile = profile;
            ApplyMute(false);
            ApplyIdentity(model.SerialNumber, model.FirmwareVersion, model.SoftwareVersion);
            Options = model.Options.Select(option => new DeviceOptionViewModel(
                option,
                model.IsConnected,
                profile.Kind,
                experience.FindActions.Count > 0,
                experience.CustomizeOptions.Count > 0)).ToList();
            NotificationOptions = model.NotificationOptions
                .Select(option => new DeviceNotificationOptionViewModel(option))
                .ToList();
            OverviewItems = DeviceOverviewComposer.Compose(model.Options, model.ExtraSections, model.NotificationOptions)
                .Select(CreateOverviewItem)
                .ToList();
            Profile = profile;
            Experience = experience;
            RaiseHero();
        }

        private void RaiseMedia()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AudioOpacity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MicrophoneVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MicrophoneOpacity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InUseVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InUseText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ProgressVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HeroDetailsVisibility)));
        }

        private void RaiseHero()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconSource)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ConnectionVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryGlyph)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BluetoothVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteGlyph)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CompactIconVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TransportLine)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SerialVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SerialText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FirmwareVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FirmwareText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SoftwareVisibility)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SoftwareText)));
        }

        public virtual void ApplyIdentity(string serialNumber, string firmwareVersion, string softwareVersion)
        {
            SerialNumber = serialNumber;
            SerialVisibility = string.IsNullOrWhiteSpace(serialNumber) ? Visibility.Collapsed : Visibility.Visible;
            SerialText = string.IsNullOrWhiteSpace(serialNumber)
                ? string.Empty
                : UiCopy.Format(UiStringKeys.DeviceSerial, serialNumber);
            FirmwareVisibility = string.IsNullOrWhiteSpace(firmwareVersion) ? Visibility.Collapsed : Visibility.Visible;
            FirmwareText = string.IsNullOrWhiteSpace(firmwareVersion)
                ? string.Empty
                : UiCopy.Format(UiStringKeys.DeviceFirmware, firmwareVersion);
            SoftwareVisibility = string.IsNullOrWhiteSpace(softwareVersion) ? Visibility.Collapsed : Visibility.Visible;
            SoftwareText = string.IsNullOrWhiteSpace(softwareVersion)
                ? string.Empty
                : UiCopy.Format(UiStringKeys.DeviceSoftware, softwareVersion);
            RaiseHero();
        }

        private object CreateOverviewItem(DeviceOverviewItem item)
        {
            if (item.ExtraSection != null)
            {
                if (item.ExtraSection.Kind == DeviceExtraSectionKind.WindowsSettingsLaunch)
                {
                    return new SettingsLaunchSectionViewModel(item.ExtraSection);
                }

                return new ChargingSectionViewModel(item.ExtraSection);
            }

            if (!string.IsNullOrWhiteSpace(item.CategoryTitle))
            {
                return new CategoryHeaderViewModel(ResolveCategoryTitle(item.CategoryTitle));
            }

            if (item.IsRelatedSupport)
            {
                return new RelatedSupportSectionViewModel();
            }

            if (item.NotificationOption != null)
            {
                return NotificationOptions.First(option => option.Id == item.NotificationOption.Id);
            }

            return Options.First(option => option.Id == item.Option.Id);
        }

        private static string ResolveCategoryTitle(string categoryTitle)
        {
            if (string.Equals(categoryTitle, DeviceNotificationCatalog.CategoryTitle, StringComparison.Ordinal)
                || string.Equals(categoryTitle, UiStringKeys.NotificationsCategoryTitle, StringComparison.Ordinal))
            {
                return LocalizedStrings.Get(UiStringKeys.NotificationsCategoryTitle);
            }

            if (string.Equals(categoryTitle, DeviceRelatedSupportCatalog.CategoryTitleKey, StringComparison.Ordinal))
            {
                return LocalizedStrings.Get(DeviceRelatedSupportCatalog.CategoryTitleKey);
            }

            return categoryTitle;
        }

    }

    public sealed class DeviceOptionViewModel : INotifyPropertyChanged
    {
        private string _description;
        private string _actionTitle;
        private bool _isConnected;
        private bool _isPinned;
        private bool _connectEnabled = true;

        public DeviceOptionViewModel(
            DeviceOption option,
            bool isConnected,
            AccessoryKind kind,
            bool hasFindActions,
            bool hasCustomizeOptions)
        {
            Id = option.Id;
            Title = UiDeviceCopy.OptionTitle(option.Id, option.Title);
            _description = UiDeviceCopy.OptionDescription(option, kind, isConnected, hasFindActions, hasCustomizeOptions);
            if (option.ActionKind == DeviceOptionActionKind.InlineConnect)
            {
                _actionTitle = UiDeviceCopy.ActionTitle(isConnected, isBusy: false);
                ActionGlyph = DeviceActionChrome.ConnectGlyph;
            }
            else if (option.ActionKind == DeviceOptionActionKind.InlinePlayAlert)
            {
                _actionTitle = UiCopy.Get(TreasureTagPlaySoundChrome.ButtonTitleKey(isPlaying: false));
                ActionGlyph = TreasureTagPlaySoundChrome.Glyph;
            }
            else
            {
                _actionTitle = option.ActionTitle ?? string.Empty;
                ActionGlyph = string.Empty;
            }

            ActionKind = option.ActionKind;
            ChevronVisibility = option.ShowsChevron ? Visibility.Visible : Visibility.Collapsed;
            ConnectVisibility = option.ActionKind == DeviceOptionActionKind.InlineConnect ? Visibility.Visible : Visibility.Collapsed;
            PinVisibility = option.ActionKind == DeviceOptionActionKind.InlinePin ? Visibility.Visible : Visibility.Collapsed;
            PlayVisibility = option.ActionKind == DeviceOptionActionKind.InlinePlayAlert ? Visibility.Visible : Visibility.Collapsed;
            _isConnected = isConnected;
        }

        public void RefreshPlaySoundTitle(bool isPlaying)
        {
            if (ActionKind != DeviceOptionActionKind.InlinePlayAlert)
            {
                return;
            }

            ActionTitle = UiCopy.Get(TreasureTagPlaySoundChrome.ButtonTitleKey(isPlaying));
        }

        public void RefreshConnectTitle(bool isConnected, bool isBusy)
        {
            if (ActionKind != DeviceOptionActionKind.InlineConnect)
            {
                return;
            }

            ActionTitle = UiDeviceCopy.ActionTitle(isConnected, isBusy);
            ConnectEnabled = !isBusy;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public string Id { get; }

        public string Title { get; }

        public string Description
        {
            get => _description;
            set => SetField(ref _description, value);
        }

        public string ActionTitle
        {
            get => _actionTitle;
            set => SetField(ref _actionTitle, value);
        }

        public string ActionGlyph { get; }

        public DeviceOptionActionKind ActionKind { get; }

        public Visibility ChevronVisibility { get; }

        public Visibility ConnectVisibility { get; }

        public Visibility PinVisibility { get; }

        public Visibility PlayVisibility { get; }

        public bool PlayEnabled => _isConnected;

        public bool ConnectEnabled
        {
            get => _connectEnabled;
            set => SetField(ref _connectEnabled, value);
        }

        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                SetField(ref _isConnected, value);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PlayEnabled)));
            }
        }

        public bool IsPinned
        {
            get => _isPinned;
            set => SetField(ref _isPinned, value);
        }

        private void SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public sealed class ChargingSectionViewModel
    {
        public ChargingSectionViewModel(DeviceExtraSection section)
        {
            Id = section.Id;
            PercentText = section.PercentText;
            BatteryPercentValue = section.BatteryPercent ?? 0;
            StatusText = UiDeviceCopy.ChargingStatus(section.BatteryPercent ?? 0, section.IsCharging);
            StatusGlyph = section.StatusGlyph;
            DurationText = UiDurationCopy.Localize(section.DurationText);
            DurationHelpText = UiDeviceCopy.ChargingHelp(section.IsCharging, section.DurationText);
            DurationVisibility = section.ShowsDuration ? Visibility.Visible : Visibility.Collapsed;
            IsCharging = section.IsCharging;
        }

        public string Id { get; }

        public string PercentText { get; }

        public double BatteryPercentValue { get; }

        public string StatusText { get; }

        public string StatusGlyph { get; }

        public string DurationText { get; }

        public string DurationHelpText { get; }

        public Visibility DurationVisibility { get; }

        public bool IsCharging { get; }
    }

    public sealed class SettingsLaunchSectionViewModel
    {
        public SettingsLaunchSectionViewModel(DeviceExtraSection section)
        {
            Id = section.Id;
            Title = UiDeviceCopy.WindowsSettingsTitle(section.Id, section.Title);
            Description = UiDeviceCopy.WindowsSettingsDescription(section.Id, section.Description);
            LaunchUri = section.LaunchUri;
            ActionGlyph = section.ActionGlyph;
        }

        public string Id { get; }

        public string Title { get; }

        public string Description { get; }

        public string LaunchUri { get; }

        public string ActionGlyph { get; }
    }

    public sealed class CategoryHeaderViewModel
    {
        public CategoryHeaderViewModel(string title)
        {
            Title = title;
        }

        public string Title { get; }
    }

    public sealed class RelatedSupportSectionViewModel
    {
        public RelatedSupportSectionViewModel()
        {
            Title = LocalizedStrings.Get(DeviceRelatedSupportCatalog.SectionTitleKey);
            Links = DeviceRelatedSupportCatalog.Links
                .Select(link => new RelatedSupportLinkViewModel(link))
                .ToList();
        }

        public string Title { get; }

        public IReadOnlyList<RelatedSupportLinkViewModel> Links { get; }
    }

    public sealed class RelatedSupportLinkViewModel
    {
        public RelatedSupportLinkViewModel(DeviceRelatedSupportLink link)
        {
            Id = link.Id;
            TitleKey = link.TitleKey;
            Title = LocalizedStrings.Get(link.TitleKey);
        }

        public string Id { get; }

        public string TitleKey { get; }

        public string Title { get; }
    }

    public sealed class DeviceNotificationOptionViewModel : INotifyPropertyChanged
    {
        private string _choiceValue;
        private bool _isOn;
        private bool _isEnabled;

        public DeviceNotificationOptionViewModel(DeviceNotificationOption option)
        {
            Option = option;
            Id = option.Id;
            Title = UiDeviceCopy.NotificationTitle(option.Id, option.Title);
            Description = UiDeviceCopy.NotificationDescription(option.Id, option.Description);
            ControlKind = option.ControlKind;
            StoredChoices = option.Choices;
            Choices = UiChoiceMap.ToDisplayList(option.Choices);
            _choiceValue = Choices.Count > 0 ? Choices[0] : string.Empty;
            _isEnabled = true;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public DeviceNotificationOption Option { get; }

        public string Id { get; }

        public string Title { get; }

        public string Description { get; }

        public DeviceNotificationControlKind ControlKind { get; }

        public IReadOnlyList<string> StoredChoices { get; }

        public IReadOnlyList<string> Choices { get; }

        public string ChoiceValue
        {
            get => _choiceValue;
            set => SetField(ref _choiceValue, value);
        }

        public bool IsOn
        {
            get => _isOn;
            set => SetField(ref _isOn, value);
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetField(ref _isEnabled, value);
        }

        private void SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
