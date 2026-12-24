using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;


namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class DeviceDetailViewModelFactory
    {
        private readonly DeviceCatalogService _catalog;
        private readonly IGattAccessoryClient _gatt;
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
        private readonly ISurfaceHidClient _hid;

        public DeviceDetailViewModelFactory(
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
            ITreasureTagReminderStore reminderIcons,
            ISurfaceHidClient hid)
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
            _hid = hid;
        }

        public DeviceDetailViewModel Create(AccessoryKind kind)
        {
            DeviceDetailViewModel detail;
            switch (DeviceViewModelCatalog.For(kind))
            {
                case DeviceViewModelFamily.SurfaceAccessory:
                    detail = new SurfaceAccessoryDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
                case DeviceViewModelFamily.TreasureTag:
                    detail = new TreasureTagDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
                case DeviceViewModelFamily.WirelessCharger:
                    detail = new WirelessChargerDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
                case DeviceViewModelFamily.ClassicAudio:
                    detail = new ClassicAudioDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
                case DeviceViewModelFamily.JblControl:
                    detail = new JblControlDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
                case DeviceViewModelFamily.PairFreeHeadset:
                    detail = new PairFreeHeadsetDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
                default:
                    detail = new GenericDeviceDetailViewModel(
                        _catalog, _gatt, _connections, _liveTiles, _notifications, _settings,
                        _blink, _exclusionHistory, _locations, _dialogs, _icons, _reminderIcons);
                    break;
            }

            detail.AttachHid(_hid);
            return detail;
        }
    }
}
