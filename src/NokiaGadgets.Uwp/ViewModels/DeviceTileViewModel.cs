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

        public bool IsAddDevice { get; }

        public string BluetoothAddress { get; }

        public AccessoryKind Kind { get; }

        public string DisplayName { get; }

        public string HardwareName { get; }

        public string HardwareStatusText { get; }

        public string MoreAutomationName { get; }

        public string IconKey { get; }

        public string IconUri { get; }

        public int? BatteryPercent { get; }

        public bool IsCharging { get; }

        public string ListIconUri { get; }

        public string OverlayIconUri { get; }

        public Visibility OverlayVisibility { get; }

        public double TileOverlaySize { get; }

        public Thickness TileOverlayMargin { get; }

        public double ListOverlaySize { get; }

        public Thickness ListOverlayMargin { get; }

        public bool IsConnected { get; }

        public Brush TileBrush { get; }

        public Brush ForegroundBrush { get; }

        public double IconOpacity { get; }

        public string BatteryGlyph { get; }

        public string BatteryText { get; }

        public Visibility BatteryVisibility { get; }

        public string MuteGlyph { get; }

        public double MuteFontSize { get; }

        public double BatteryFontSize { get; }

        public double ListBatteryGlyphFontSize { get; }

        public double ListBatteryTextFontSize { get; }

        public Visibility MuteVisibility { get; }

        public Visibility ListMuteVisibility { get; }

        public Thickness MuteMargin { get; }

        public Thickness BatteryMargin { get; }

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

        public bool UsesList { get; }

        public double TileSize { get; }

        public double ItemWidth { get; }

        public double ItemHeight { get; }

        public Thickness ItemMargin { get; }

        public double ListIconSize { get; }

        public Visibility TileLayoutVisibility { get; }

        public Visibility ListLayoutVisibility { get; }

        public Visibility ListStatusVisibility { get; }

        public CornerRadius CornerRadius { get; }

        public Visibility DeviceIconVisibility { get; }

        public Visibility AddDeviceIconVisibility { get; }

        public double ListingIconWidth { get; }

        public double ListingIconHeight { get; }

        public Visibility DeviceNameVisibility { get; }

        public string StatusText { get; }

        public string LastLocationText { get; }

        public string LastLocationCaption { get; }

        public bool HasLastLocation { get; }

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
