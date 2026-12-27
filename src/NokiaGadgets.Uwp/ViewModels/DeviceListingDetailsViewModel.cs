using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media.Imaging;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class DeviceListingDetailsViewModel
    {
        public DeviceListingDetailsViewModel(DeviceTileViewModel tile, IDeviceOptionSettings settings)
        {
            var details = DeviceListingDetails.From(
                tile.DisplayName,
                tile.HardwareName,
                tile.BluetoothAddress,
                tile.IsConnected,
                tile.BatteryPercent,
                tile.LastLocationText,
                settings.Read(tile.BluetoothAddress, SurfacePenIdentity.SerialSettingId, string.Empty),
                settings.Read(tile.BluetoothAddress, SurfacePenIdentity.FirmwareSettingId, string.Empty),
                settings.Read(tile.BluetoothAddress, SurfacePenIdentity.SoftwareSettingId, string.Empty));

            DisplayName = details.DisplayName;
            HardwareName = details.HardwareName;
            HardwareNameLabel = UiCopy.Get(UiStringKeys.ListingDetailsHardwareName);
            HardwareNameVisibility = details.ShowsHardwareName ? Visibility.Visible : Visibility.Collapsed;
            var icon = DeviceListingDetailsLayout.Resolve(tile.IconKey);
            IconSource = new BitmapImage(new System.Uri(icon.Uri));
            IconWidth = icon.Width;
            IconHeight = icon.Height;
            StatusText = details.IsConnected
                ? UiCopy.Get(UiStringKeys.StatusConnected)
                : UiCopy.Get(UiStringKeys.StatusDisconnected);
            BatteryLabel = UiCopy.Get(UiStringKeys.ListingDetailsBattery);
            BatteryText = details.ShowsBattery ? details.BatteryPercent + "%" : string.Empty;
            BatteryVisibility = details.ShowsBattery ? Visibility.Visible : Visibility.Collapsed;
            if (!details.ShowsBattery && tile.IsConnected && tile.BatteryVisibility == Visibility.Visible)
            {
                BatteryText = tile.BatteryText;
                BatteryVisibility = Visibility.Visible;
            }
            AddressText = details.ShowsAddress
                ? (details.IsConnected
                    ? UiCopy.Format(UiStringKeys.DeviceAddressConnected, details.Address)
                    : UiCopy.Format(UiStringKeys.DeviceAddress, details.Address))
                : string.Empty;
            AddressVisibility = details.ShowsAddress ? Visibility.Visible : Visibility.Collapsed;
            SerialText = details.ShowsSerial
                ? UiCopy.Format(UiStringKeys.DeviceSerial, details.SerialNumber)
                : string.Empty;
            SerialVisibility = details.ShowsSerial ? Visibility.Visible : Visibility.Collapsed;
            FirmwareText = details.ShowsFirmware
                ? UiCopy.Format(UiStringKeys.DeviceFirmware, details.FirmwareVersion)
                : string.Empty;
            FirmwareVisibility = details.ShowsFirmware ? Visibility.Visible : Visibility.Collapsed;
            SoftwareText = details.ShowsSoftware
                ? UiCopy.Format(UiStringKeys.DeviceSoftware, details.SoftwareVersion)
                : string.Empty;
            SoftwareVisibility = details.ShowsSoftware ? Visibility.Visible : Visibility.Collapsed;
            LastLocationCaption = UiCopy.Get(UiStringKeys.ListingLastLocation);
            LastLocationText = details.LastLocation ?? string.Empty;
            LastLocationVisibility = details.ShowsLastLocation ? Visibility.Visible : Visibility.Collapsed;
        }

        public string DisplayName { get; }

        public BitmapImage IconSource { get; }

        public double IconWidth { get; }

        public double IconHeight { get; }

        public string HardwareName { get; }

        public string HardwareNameLabel { get; }

        public Visibility HardwareNameVisibility { get; }

        public string StatusText { get; }

        public string BatteryLabel { get; }

        public string BatteryText { get; }

        public Visibility BatteryVisibility { get; }

        public string AddressText { get; }

        public Visibility AddressVisibility { get; }

        public string SerialText { get; }

        public Visibility SerialVisibility { get; }

        public string FirmwareText { get; }

        public Visibility FirmwareVisibility { get; }

        public string SoftwareText { get; }

        public Visibility SoftwareVisibility { get; }

        public string LastLocationCaption { get; }

        public string LastLocationText { get; }

        public Visibility LastLocationVisibility { get; }
    }
}
