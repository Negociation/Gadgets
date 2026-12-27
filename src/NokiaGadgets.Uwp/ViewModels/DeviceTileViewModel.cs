using System;
using System.ComponentModel;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class DeviceTileViewModel : INotifyPropertyChanged
    {
        private Visibility _overflowVisibility;
        private double _identityOpacity;
        private double _locationOpacity;

        public DeviceTileViewModel(
            DeviceGridItem item,
            string customName = null,
            bool usesList = false,
            double listWidth = 0,
            string lastLocationText = null,
            TreasureTagReminderIconKind reminderKind = TreasureTagReminderIconKind.Default,
            string overlayIconUri = null,
            bool isMuted = false)
        {
            _input = new TileInput(item, customName, usesList, listWidth, lastLocationText, reminderKind, overlayIconUri, isMuted);
            IsAddDevice = item.IsAddDevice;
            BluetoothAddress = item.BluetoothAddress;
            MoreAutomationName = UiCopy.Get(UiStringKeys.ListingMore);
            if (item.IsAddDevice || item.Device == null)
            {
                DisplayName = UiCopy.Get(UiStringKeys.ListingAddDevice);
                HardwareName = string.Empty;
                HardwareStatusText = string.Empty;
            }
            else
            {
                var audioLink = item.Kind == AccessoryKind.GenericAudioWired
                    ? AudioLink.Wired
                    : item.Kind == AccessoryKind.GenericAudioBluetooth
                        ? AudioLink.Bluetooth
                        : AudioLink.None;
                var device = ConnectedDevice.Create(
                    item.Device.BluetoothAddress,
                    item.HardwareName,
                    item.IsConnected,
                    item.BatteryPercent,
                    item.IsCharging,
                    audioLink,
                    audioLink != AudioLink.None);
                var names = DeviceTileNaming.Resolve(device, customName);
                DisplayName = names.DisplayName;
                HardwareName = names.HardwareName;
                HardwareStatusText = UiDeviceCopy.HardwareStatus(names.HardwareName, item.IsConnected, item.BatteryPercent);
            }

            IconKey = item.IconKey;
            IconUri = ListingTileIcon.UriFor(item.IconKey, reminderKind);
            ListIconUri = ListingTileIcon.UriForList(item.IconKey, reminderKind);
            var appliesOverlay = !item.IsAddDevice && TreasureTagComposedIcon.AppliesTo(item.IconKey);
            OverlayIconUri = appliesOverlay
                ? (string.IsNullOrWhiteSpace(overlayIconUri)
                    ? TreasureTagComposedIcon.OverlayUri(reminderKind)
                    : overlayIconUri)
                : null;
            OverlayVisibility = appliesOverlay && ListingLayout.ShowsReminderOverlay(usesList)
                ? Visibility.Visible
                : Visibility.Collapsed;
            var listingOverlay = TreasureTagOverlayLayout.ForListingTile(TileLayout.MaxSize, item.IconKey);
            TileOverlaySize = listingOverlay.Size;
            TileOverlayMargin = new Thickness(
                listingOverlay.LeftMargin,
                listingOverlay.TopMargin,
                -listingOverlay.LeftMargin,
                -listingOverlay.TopMargin);
            var listOverlay = TreasureTagOverlayLayout.ForListIcon(ListingLayout.ListIconSize);
            ListOverlaySize = listOverlay.Size;
            ListOverlayMargin = new Thickness(0, listOverlay.TopMargin, 0, 0);
            IsConnected = item.IsConnected;
            BatteryPercent = item.BatteryPercent;
            IsCharging = item.IsCharging;
            var appearance = TileAppearance.For(item.IsAddDevice, item.IsConnected);
            TileBrush = ResolveListingBrush(item.IsAddDevice, item.IsConnected);
            var lightTheme = Application.Current.RequestedTheme == ApplicationTheme.Light;
            ForegroundBrush = appearance.Foreground == NokiaGadgets.Core.TileForeground.Muted
                ? new SolidColorBrush(lightTheme
                    ? Color.FromArgb(255, 70, 70, 70)
                    : Color.FromArgb(255, 220, 220, 220))
                : new SolidColorBrush(lightTheme
                    ? Color.FromArgb(255, 20, 20, 20)
                    : Color.FromArgb(255, 255, 255, 255));
            IconOpacity = appearance.IconOpacity;
            var badge = BatteryBadge.For(item.IsConnected, item.BatteryPercent, item.IsCharging);
            if (!item.IsAddDevice && item.Device != null)
            {
                var batteryAudioLink = item.Kind == AccessoryKind.GenericAudioWired
                    ? AudioLink.Wired
                    : AudioLink.None;
                var batteryDevice = ConnectedDevice.Create(
                    item.Device.BluetoothAddress,
                    item.HardwareName,
                    item.IsConnected,
                    item.BatteryPercent,
                    item.IsCharging,
                    batteryAudioLink);
                badge = BatteryBadge.ForDevice(batteryDevice);
            }
            if (item.IsAddDevice || !item.IsConnected)
            {
                badge = BatteryBadge.For(false, null);
            }

            BatteryText = badge.Text;
            BatteryGlyph = badge.Glyph;
            BatteryVisibility = badge.IsVisible ? Visibility.Visible : Visibility.Collapsed;
            var kind = item.IsAddDevice ? AccessoryKind.Unknown : item.Kind;
            Kind = kind;
            var listingMute = TreasureTagMuteChrome.ListingTileLayout(kind, item.IsConnected);
            MuteGlyph = TreasureTagMuteChrome.GlyphFor(isMuted);
            MuteFontSize = TreasureTagMuteChrome.ListingMuteFontSize;
            BatteryFontSize = TreasureTagMuteChrome.ListingBatteryFontSize;
            ListBatteryGlyphFontSize = ListingLayout.ListBatteryGlyphFontSize;
            ListBatteryTextFontSize = ListingLayout.ListBatteryTextFontSize;
            MuteVisibility = listingMute.ShowsMute ? Visibility.Visible : Visibility.Collapsed;
            MuteMargin = new Thickness(TreasureTagMuteChrome.ListingChromeLeft, listingMute.MuteTop, 0, 0);
            BatteryMargin = new Thickness(listingMute.BatteryLeft, listingMute.BatteryTop, 0, 0);
            ListMuteVisibility = listingMute.ShowsMute ? Visibility.Visible : Visibility.Collapsed;
            UsesList = usesList;
            _overflowVisibility = !item.IsAddDevice && usesList
                ? Visibility.Visible
                : Visibility.Collapsed;
            TileSize = TileLayout.MaxSize;
            ItemWidth = usesList ? double.NaN : TileLayout.MaxSize;
            ItemHeight = usesList ? ListingLayout.ListRowHeight : TileLayout.MaxSize;
            ItemMargin = usesList
                ? new Thickness(0, ListingLayout.ListItemTopMargin, 0, 0)
                : new Thickness(ListingLayout.TileMargin);
            ListIconSize = ListingLayout.ListIconSize;
            CornerRadius = new CornerRadius(TileLayout.CornerRadius);
            DeviceIconVisibility = item.IsAddDevice ? Visibility.Collapsed : Visibility.Visible;
            AddDeviceIconVisibility = item.IsAddDevice ? Visibility.Visible : Visibility.Collapsed;
            ListingIconWidth = item.IsAddDevice ? TileLayout.AddDeviceListingIconSize : double.NaN;
            ListingIconHeight = item.IsAddDevice ? TileLayout.AddDeviceListingIconSize : double.NaN;
            DeviceNameVisibility = item.IsAddDevice ? Visibility.Collapsed : Visibility.Visible;
            TileLayoutVisibility = usesList ? Visibility.Collapsed : Visibility.Visible;
            ListLayoutVisibility = usesList ? Visibility.Visible : Visibility.Collapsed;
            ListStatusVisibility = item.IsAddDevice ? Visibility.Collapsed : Visibility.Visible;
            StatusText = item.IsAddDevice
                ? string.Empty
                : HardwareStatusText;
            LastLocationText = item.IsAddDevice ? string.Empty : (lastLocationText ?? string.Empty);
            LastLocationCaption = string.IsNullOrWhiteSpace(LastLocationText)
                ? string.Empty
                : UiCopy.Get(UiStringKeys.ListingLastLocation);
            HasLastLocation = !item.IsAddDevice && !string.IsNullOrWhiteSpace(LastLocationText);
            _identityOpacity = 1;
            _locationOpacity = 0;
        }

        public bool MatchesInput(
            DeviceGridItem item,
            string customName,
            bool usesList,
            string lastLocationText,
            TreasureTagReminderIconKind reminderKind,
            string overlayIconUri,
            bool isMuted)
        {
            return _input.Matches(item, customName, usesList, lastLocationText, reminderKind, overlayIconUri, isMuted);
        }

        public void UpdateFrom(DeviceTileViewModel updated)
        {
            _input = updated._input;
            if (IsConnected != updated.IsConnected)
            {
                TileBrush = updated.TileBrush;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileBrush)));
            }
            if (!Equals(((SolidColorBrush)ForegroundBrush).Color, ((SolidColorBrush)updated.ForegroundBrush).Color))
            {
                ForegroundBrush = updated.ForegroundBrush;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ForegroundBrush)));
            }
            if (!System.Collections.Generic.EqualityComparer<AccessoryKind>.Default.Equals(Kind, updated.Kind))
            {
                Kind = updated.Kind;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Kind)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(DisplayName, updated.DisplayName))
            {
                DisplayName = updated.DisplayName;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(HardwareName, updated.HardwareName))
            {
                HardwareName = updated.HardwareName;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HardwareName)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(HardwareStatusText, updated.HardwareStatusText))
            {
                HardwareStatusText = updated.HardwareStatusText;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HardwareStatusText)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(MoreAutomationName, updated.MoreAutomationName))
            {
                MoreAutomationName = updated.MoreAutomationName;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MoreAutomationName)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(IconKey, updated.IconKey))
            {
                IconKey = updated.IconKey;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconKey)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(IconUri, updated.IconUri))
            {
                IconUri = updated.IconUri;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconUri)));
            }
            if (!System.Collections.Generic.EqualityComparer<int?>.Default.Equals(BatteryPercent, updated.BatteryPercent))
            {
                BatteryPercent = updated.BatteryPercent;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryPercent)));
            }
            if (!System.Collections.Generic.EqualityComparer<bool>.Default.Equals(IsCharging, updated.IsCharging))
            {
                IsCharging = updated.IsCharging;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCharging)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(ListIconUri, updated.ListIconUri))
            {
                ListIconUri = updated.ListIconUri;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListIconUri)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(OverlayIconUri, updated.OverlayIconUri))
            {
                OverlayIconUri = updated.OverlayIconUri;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OverlayIconUri)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(OverlayVisibility, updated.OverlayVisibility))
            {
                OverlayVisibility = updated.OverlayVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OverlayVisibility)));
            }
            if (!TileOverlaySize.Equals(updated.TileOverlaySize))
            {
                TileOverlaySize = updated.TileOverlaySize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileOverlaySize)));
            }
            if (!System.Collections.Generic.EqualityComparer<Thickness>.Default.Equals(TileOverlayMargin, updated.TileOverlayMargin))
            {
                TileOverlayMargin = updated.TileOverlayMargin;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileOverlayMargin)));
            }
            if (!ListOverlaySize.Equals(updated.ListOverlaySize))
            {
                ListOverlaySize = updated.ListOverlaySize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOverlaySize)));
            }
            if (!System.Collections.Generic.EqualityComparer<Thickness>.Default.Equals(ListOverlayMargin, updated.ListOverlayMargin))
            {
                ListOverlayMargin = updated.ListOverlayMargin;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListOverlayMargin)));
            }
            if (!System.Collections.Generic.EqualityComparer<bool>.Default.Equals(IsConnected, updated.IsConnected))
            {
                IsConnected = updated.IsConnected;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsConnected)));
            }
            if (!IconOpacity.Equals(updated.IconOpacity))
            {
                IconOpacity = updated.IconOpacity;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconOpacity)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(BatteryGlyph, updated.BatteryGlyph))
            {
                BatteryGlyph = updated.BatteryGlyph;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryGlyph)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(BatteryText, updated.BatteryText))
            {
                BatteryText = updated.BatteryText;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryText)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(BatteryVisibility, updated.BatteryVisibility))
            {
                BatteryVisibility = updated.BatteryVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(MuteGlyph, updated.MuteGlyph))
            {
                MuteGlyph = updated.MuteGlyph;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteGlyph)));
            }
            if (!MuteFontSize.Equals(updated.MuteFontSize))
            {
                MuteFontSize = updated.MuteFontSize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteFontSize)));
            }
            if (!BatteryFontSize.Equals(updated.BatteryFontSize))
            {
                BatteryFontSize = updated.BatteryFontSize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryFontSize)));
            }
            if (!ListBatteryGlyphFontSize.Equals(updated.ListBatteryGlyphFontSize))
            {
                ListBatteryGlyphFontSize = updated.ListBatteryGlyphFontSize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListBatteryGlyphFontSize)));
            }
            if (!ListBatteryTextFontSize.Equals(updated.ListBatteryTextFontSize))
            {
                ListBatteryTextFontSize = updated.ListBatteryTextFontSize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListBatteryTextFontSize)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(MuteVisibility, updated.MuteVisibility))
            {
                MuteVisibility = updated.MuteVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(ListMuteVisibility, updated.ListMuteVisibility))
            {
                ListMuteVisibility = updated.ListMuteVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListMuteVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<Thickness>.Default.Equals(MuteMargin, updated.MuteMargin))
            {
                MuteMargin = updated.MuteMargin;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MuteMargin)));
            }
            if (!System.Collections.Generic.EqualityComparer<Thickness>.Default.Equals(BatteryMargin, updated.BatteryMargin))
            {
                BatteryMargin = updated.BatteryMargin;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BatteryMargin)));
            }
            if (!System.Collections.Generic.EqualityComparer<bool>.Default.Equals(UsesList, updated.UsesList))
            {
                UsesList = updated.UsesList;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UsesList)));
            }
            if (!TileSize.Equals(updated.TileSize))
            {
                TileSize = updated.TileSize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileSize)));
            }
            if (!ItemWidth.Equals(updated.ItemWidth))
            {
                ItemWidth = updated.ItemWidth;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ItemWidth)));
            }
            if (!ItemHeight.Equals(updated.ItemHeight))
            {
                ItemHeight = updated.ItemHeight;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ItemHeight)));
            }
            if (!System.Collections.Generic.EqualityComparer<Thickness>.Default.Equals(ItemMargin, updated.ItemMargin))
            {
                ItemMargin = updated.ItemMargin;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ItemMargin)));
            }
            if (!ListIconSize.Equals(updated.ListIconSize))
            {
                ListIconSize = updated.ListIconSize;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListIconSize)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(TileLayoutVisibility, updated.TileLayoutVisibility))
            {
                TileLayoutVisibility = updated.TileLayoutVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileLayoutVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(ListLayoutVisibility, updated.ListLayoutVisibility))
            {
                ListLayoutVisibility = updated.ListLayoutVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListLayoutVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(ListStatusVisibility, updated.ListStatusVisibility))
            {
                ListStatusVisibility = updated.ListStatusVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListStatusVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<CornerRadius>.Default.Equals(CornerRadius, updated.CornerRadius))
            {
                CornerRadius = updated.CornerRadius;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CornerRadius)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(DeviceIconVisibility, updated.DeviceIconVisibility))
            {
                DeviceIconVisibility = updated.DeviceIconVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DeviceIconVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(AddDeviceIconVisibility, updated.AddDeviceIconVisibility))
            {
                AddDeviceIconVisibility = updated.AddDeviceIconVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AddDeviceIconVisibility)));
            }
            if (!ListingIconWidth.Equals(updated.ListingIconWidth))
            {
                ListingIconWidth = updated.ListingIconWidth;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListingIconWidth)));
            }
            if (!ListingIconHeight.Equals(updated.ListingIconHeight))
            {
                ListingIconHeight = updated.ListingIconHeight;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ListingIconHeight)));
            }
            if (!System.Collections.Generic.EqualityComparer<Visibility>.Default.Equals(DeviceNameVisibility, updated.DeviceNameVisibility))
            {
                DeviceNameVisibility = updated.DeviceNameVisibility;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DeviceNameVisibility)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(StatusText, updated.StatusText))
            {
                StatusText = updated.StatusText;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(LastLocationText, updated.LastLocationText))
            {
                LastLocationText = updated.LastLocationText;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastLocationText)));
            }
            if (!System.Collections.Generic.EqualityComparer<string>.Default.Equals(LastLocationCaption, updated.LastLocationCaption))
            {
                LastLocationCaption = updated.LastLocationCaption;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastLocationCaption)));
            }
            if (!System.Collections.Generic.EqualityComparer<bool>.Default.Equals(HasLastLocation, updated.HasLastLocation))
            {
                HasLastLocation = updated.HasLastLocation;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasLastLocation)));
            }
        }

        private TileInput _input;

        private sealed class TileInput
        {
            private readonly bool _isAddDevice;
            private readonly string _address;
            private readonly bool _hasDevice;
            private readonly string _hardwareName;
            private readonly bool _isConnected;
            private readonly int? _battery;
            private readonly bool _isCharging;
            private readonly AccessoryKind _kind;
            private readonly string _iconKey;
            private readonly string _customName;
            private readonly bool _usesList;
            private readonly string _location;
            private readonly TreasureTagReminderIconKind _reminderKind;
            private readonly string _overlay;
            private readonly bool _isMuted;

            public TileInput(
                DeviceGridItem item,
                string customName,
                bool usesList,
                double listWidth,
                string lastLocationText,
                TreasureTagReminderIconKind reminderKind,
                string overlayIconUri,
                bool isMuted)
            {
                _isAddDevice = item.IsAddDevice;
                _address = item.BluetoothAddress;
                _hasDevice = item.Device != null;
                _hardwareName = item.HardwareName;
                _isConnected = item.IsConnected;
                _battery = item.BatteryPercent;
                _isCharging = item.IsCharging;
                _kind = item.Kind;
                _iconKey = item.IconKey;
                _customName = customName;
                _usesList = usesList;
                _location = lastLocationText;
                _reminderKind = reminderKind;
                _overlay = overlayIconUri;
                _isMuted = isMuted;
            }

            public bool Matches(
                DeviceGridItem item,
                string customName,
                bool usesList,
                string lastLocationText,
                TreasureTagReminderIconKind reminderKind,
                string overlayIconUri,
                bool isMuted)
            {
                return _isAddDevice == item.IsAddDevice
                    && _address == item.BluetoothAddress
                    && _hasDevice == (item.Device != null)
                    && _hardwareName == item.HardwareName
                    && _isConnected == item.IsConnected
                    && _battery == item.BatteryPercent
                    && _isCharging == item.IsCharging
                    && _kind == item.Kind
                    && _iconKey == item.IconKey
                    && _customName == customName
                    && _usesList == usesList
                    && _location == lastLocationText
                    && _reminderKind == reminderKind
                    && _overlay == overlayIconUri
                    && _isMuted == isMuted;
            }
        }

        public bool IsAddDevice { get; }

        public string BluetoothAddress { get; }

        public AccessoryKind Kind { get; private set; }

        public string DisplayName { get; private set; }

        public string HardwareName { get; private set; }

        public string HardwareStatusText { get; private set; }

        public string MoreAutomationName { get; private set; }

        public string IconKey { get; private set; }

        public string IconUri { get; private set; }

        public int? BatteryPercent { get; private set; }

        public bool IsCharging { get; private set; }

        public string ListIconUri { get; private set; }

        public string OverlayIconUri { get; private set; }

        public Visibility OverlayVisibility { get; private set; }

        public double TileOverlaySize { get; private set; }

        public Thickness TileOverlayMargin { get; private set; }

        public double ListOverlaySize { get; private set; }

        public Thickness ListOverlayMargin { get; private set; }

        public bool IsConnected { get; private set; }

        public Brush TileBrush { get; private set; }

        public Brush ForegroundBrush { get; private set; }

        public double IconOpacity { get; private set; }

        public string BatteryGlyph { get; private set; }

        public string BatteryText { get; private set; }

        public Visibility BatteryVisibility { get; private set; }

        public string MuteGlyph { get; private set; }

        public double MuteFontSize { get; private set; }

        public double BatteryFontSize { get; private set; }

        public double ListBatteryGlyphFontSize { get; private set; }

        public double ListBatteryTextFontSize { get; private set; }

        public Visibility MuteVisibility { get; private set; }

        public Visibility ListMuteVisibility { get; private set; }

        public Thickness MuteMargin { get; private set; }

        public Thickness BatteryMargin { get; private set; }

        public Visibility OverflowVisibility
        {
            get { return _overflowVisibility; }
            set
            {
                if (_overflowVisibility == value)
                {
                    return;
                }

                _overflowVisibility = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OverflowVisibility)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public bool UsesList { get; private set; }

        public double TileSize { get; private set; }

        public double ItemWidth { get; private set; }

        public double ItemHeight { get; private set; }

        public Thickness ItemMargin { get; private set; }

        public double ListIconSize { get; private set; }

        public Visibility TileLayoutVisibility { get; private set; }

        public Visibility ListLayoutVisibility { get; private set; }

        public Visibility ListStatusVisibility { get; private set; }

        public CornerRadius CornerRadius { get; private set; }

        public Visibility DeviceIconVisibility { get; private set; }

        public Visibility AddDeviceIconVisibility { get; private set; }

        public double ListingIconWidth { get; private set; }

        public double ListingIconHeight { get; private set; }

        public Visibility DeviceNameVisibility { get; private set; }

        public string StatusText { get; private set; }

        public string LastLocationText { get; private set; }

        public string LastLocationCaption { get; private set; }

        public bool HasLastLocation { get; private set; }

        public double IdentityOpacity
        {
            get { return _identityOpacity; }
            private set
            {
                if (Math.Abs(_identityOpacity - value) < 0.001)
                {
                    return;
                }

                _identityOpacity = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IdentityOpacity)));
            }
        }

        public double LocationOpacity
        {
            get { return _locationOpacity; }
            private set
            {
                if (Math.Abs(_locationOpacity - value) < 0.001)
                {
                    return;
                }

                _locationOpacity = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LocationOpacity)));
            }
        }

        public void ApplyLocationRotation(double elapsedSeconds, bool usesList, bool previewEnabled = true)
        {
            var frame = TileLocationRotation.Resolve(
                BluetoothAddress,
                elapsedSeconds,
                HasLastLocation,
                usesList,
                IsAddDevice,
                previewEnabled);
            IdentityOpacity = frame.IdentityOpacity;
            LocationOpacity = frame.LocationOpacity;
        }

        private static Brush ResolveListingBrush(bool isAddDevice, bool isConnected)
        {
            var surface = SurfacePalette.ForListingBox(isAddDevice, isConnected);
            if (surface == null)
            {
                return (Brush)Application.Current.Resources["SystemControlBackgroundAccentBrush"];
            }

            if (isAddDevice)
            {
                return ResolveBrush("AddDeviceTileBrush", Color.FromArgb(230, 58, 58, 58));
            }

            return ResolveBrush("DisconnectedTileBrush", Color.FromArgb(255, 51, 51, 51));
        }

        private static Brush ResolveBrush(string key, Color fallback)
        {
            if (Application.Current.Resources.ContainsKey(key) && Application.Current.Resources[key] is Brush brush)
            {
                return brush;
            }

            return new SolidColorBrush(fallback);
        }
    }
}
