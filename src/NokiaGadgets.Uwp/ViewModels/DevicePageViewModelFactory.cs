using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.ViewModels
{
    public static class DevicePageViewModelFactory
    {
        public static DevicePageViewModel CreateFromTile(DeviceTileViewModel tile)
        {
            return CreatePartial(
                tile.BluetoothAddress,
                string.IsNullOrWhiteSpace(tile.HardwareName) ? tile.DisplayName : tile.HardwareName,
                tile.DisplayName,
                tile.IsConnected,
                tile.BatteryPercent,
                tile.IsCharging,
                tile.Kind);
        }

        public static DevicePageViewModel CreateFromAddress(string bluetoothAddress)
        {
            var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            return CreatePartial(address, address, address, false, null, false);
        }

        public static DevicePageViewModel CreatePartial(
            string bluetoothAddress,
            string hardwareName,
            string displayName,
            bool isConnected,
            int? batteryPercent,
            bool isCharging,
            AccessoryKind kind = AccessoryKind.Unknown)
        {
            var audioLink = kind == AccessoryKind.GenericAudioWired
                ? AudioLink.Wired
                : kind == AccessoryKind.GenericAudioBluetooth
                    ? AudioLink.Bluetooth
                    : AudioLink.None;
            var model = DevicePageFactory.Create(
                bluetoothAddress,
                hardwareName,
                isConnected,
                batteryPercent,
                isCharging,
                audioLink: audioLink,
                hasMicrophone: false);
            var profile = NokiaAccessoryCatalog.Resolve(
                ConnectedDevice.Create(
                    bluetoothAddress,
                    hardwareName,
                    isConnected,
                    batteryPercent,
                    isCharging,
                    audioLink,
                    hasMicrophone: false));
            var experience = AccessoryPivotCatalog.For(profile.Kind);
            switch (DeviceViewModelCatalog.For(profile.Kind))
            {
                case DeviceViewModelFamily.SurfaceAccessory:
                    return new SurfaceAccessoryPageViewModel(model, profile, experience, displayName);
                case DeviceViewModelFamily.TreasureTag:
                    return new TreasureTagPageViewModel(model, profile, experience, displayName);
                case DeviceViewModelFamily.WirelessCharger:
                    return new WirelessChargerPageViewModel(model, profile, experience, displayName);
                case DeviceViewModelFamily.ClassicAudio:
                    return new ClassicAudioPageViewModel(model, profile, experience, displayName);
                case DeviceViewModelFamily.JblControl:
                    return new JblControlPageViewModel(model, profile, experience, displayName);
                case DeviceViewModelFamily.PairFreeHeadset:
                    return new PairFreeHeadsetPageViewModel(model, profile, experience, displayName);
                default:
                    return new GenericDevicePageViewModel(model, profile, experience, displayName);
            }
        }
    }
}
