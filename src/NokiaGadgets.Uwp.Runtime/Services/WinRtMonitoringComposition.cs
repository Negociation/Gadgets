using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using NokiaGadgets.Uwp.Services;
using Windows.Storage;
using Windows.System.Profile;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtMonitoringComposition
    {
        private static readonly object Gate = new object();
        private static WinRtMonitoringComposition _foreground;

        private WinRtMonitoringComposition(MonitoringPlatform platform)
        {
            Context = new MonitoringPlatformContext(platform);
            var local = ApplicationData.Current.LocalFolder.Path;
            switch (platform)
            {
                case MonitoringPlatform.Desktop:
                    ScanSource = new DesktopBluetoothScanSource();
                    break;
                case MonitoringPlatform.MobileModern:
                    ScanSource = new DeviceHubBluetoothScanSource();
                    Events = new DeviceHubEventQueue(
                        new[]
                        {
                            Path.Combine(local, DeviceHubEventQueue.FolderName),
                            Path.Combine(DeviceHubServiceContract.MailboxFolder, DeviceHubEventQueue.FolderName)
                        },
                        Path.Combine(local, DeviceHubEventQueue.CursorFileName));
                    break;
                case MonitoringPlatform.MobileLegacy:
                    ScanSource = new LegacyMobileBluetoothScanSource();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform));
            }
        }

        public MonitoringPlatformContext Context { get; }
        public IBluetoothScanSource ScanSource { get; }
        public DeviceHubEventQueue Events { get; }

        public ILiveAccessorySource CreateLiveAccessorySource()
        {
            switch (Context.Platform)
            {
                case MonitoringPlatform.MobileModern:
                    return new DeviceHubLiveAccessorySource();
                case MonitoringPlatform.MobileLegacy:
                    return new WindowsLiveAccessorySource();
                case MonitoringPlatform.Desktop:
                    return new DesktopLiveAccessorySource();
                default:
                    throw new InvalidOperationException("Unknown monitoring platform.");
            }
        }

        public static WinRtMonitoringComposition Foreground
        {
            get
            {
                lock (Gate)
                {
                    if (_foreground == null)
                    {
                        _foreground = SelectCurrent();
                        RuntimeDiagnosticLog.Write("composition", "platform=" + _foreground.Context.Platform);
                    }

                    return _foreground;
                }
            }
        }

        public static WinRtMonitoringComposition SelectCurrent()
        {
            var desktop = IsDesktop();
            var modern = !desktop && WinRtModernGadgetsSettings.IsEnabled();
            return new WinRtMonitoringComposition(MonitoringPlatformSelector.Select(desktop, modern));
        }

        private const string BatteryCacheFileName = DeletedDeviceDataCleaner.BatteryCacheFileName;

        public static AccessoryBatteryCache SharedBatteryCache { get; } =
            new AccessoryBatteryCache(Path.Combine(ApplicationData.Current.LocalFolder.Path, BatteryCacheFileName));

        private IAccessoryDeviceBatteryReader _battery;

        public IBluetoothScanner CreateScanner(IGattAccessoryClient gatt)
        {
            return new WinRtBluetoothScanner(gatt, ScanSource, CreateDeviceBatteryReader(gatt));
        }

        public IAccessoryBatteryReader CreateBatteryReader(IGattAccessoryClient gatt)
        {
            return CreateDeviceBatteryReader(gatt);
        }

        public IAccessoryDeviceBatteryReader CreateDeviceBatteryReader(IGattAccessoryClient gatt)
        {
            lock (Gate)
            {
                if (_battery == null)
                {
                    _battery = Context.Platform == MonitoringPlatform.MobileModern
                        ? (IAccessoryDeviceBatteryReader)new DeviceHubBatteryReader()
                        : new WindowsAccessoryBatteryReader(gatt, Context.Platform);
                }

                return _battery;
            }
        }

        public AccessoryBatteryRefreshService CreateBatteryRefreshService(
            DeviceCatalogService catalog,
            Action<ConnectedDevice> changed = null)
        {
            return new AccessoryBatteryRefreshService(
                catalog,
                CreateDeviceBatteryReader(new WinRtGattAccessoryClient()),
                WinRtAccessorySnapshotStore.SharedLock,
                new AccessoryBatteryRefreshOptions
                {
                    Cache = SharedBatteryCache,
                    Changed = changed,
                    ReadDeviceHubAsync = Context.Platform == MonitoringPlatform.MobileModern
                        ? (Func<Task<System.Collections.Generic.IReadOnlyList<DeviceHubDeviceFile>>>)WinRtDeviceHubDropReader.ReadAsync
                        : null,
                    Log = message => RuntimeDiagnosticLog.Write("battery", message)
                });
        }

        public DeviceCatalogService CreateCatalog(out IDeviceStore store)
        {
            store = WinRtDeviceStoreFactory.Create();
            return new DeviceCatalogService(CreateScanner(new WinRtGattAccessoryClient()), store);
        }

        public AccessoryChangeCoordinator CreateCoordinator(
            DeviceCatalogService catalog,
            AccessoryNotificationService notifications,
            AccessoryChangeCoordinatorOptions options = null)
        {
            options = options ?? new AccessoryChangeCoordinatorOptions();
            options.Events = Events;
            options.AddUnknownDevices = Context.Platform == MonitoringPlatform.MobileModern;
            options.RefreshRadioAsync = () => WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync();
            options.Log = message => RuntimeDiagnosticLog.Write("accessory-change", message);
            if (Context.Platform == MonitoringPlatform.MobileModern)
            {
                options.ConnectionTransition = device => SharedBatteryCache.Forget(device.BluetoothAddress);
            }
            return new AccessoryChangeCoordinator(
                catalog,
                notifications,
                WinRtAccessorySnapshotStore.SharedLock,
                options);
        }

        public static AccessoryNotificationService CreateBackgroundNotifications(TreasureTagAlertCoordinator alerts = null)
        {
            var settings = new WinRtDeviceNotificationSettings();
            var toasts = new WinRtAccessoryToastSink();
            return new AccessoryNotificationService(
                new WinRtAccessorySnapshotStore(),
                settings,
                toasts,
                alerts ?? WinRtTreasureTagBackground.CreateAlerts(
                    settings,
                    toasts,
                    TreasureTagAlertSource.Background,
                    new WinRtQuietZoneStore(),
                    WinRtWifiNetworkService.Shared),
                WinRtBatteryProgressToast.CreateIfSupported(),
                WinRtBluetoothRadioMonitor.Shared);
        }

        private static bool IsDesktop()
        {
            try
            {
                return string.Equals(
                    AnalyticsInfo.VersionInfo.DeviceFamily,
                    "Windows.Desktop",
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtMonitoringComposition", exception);
                return true;
            }
        }
    }

    public sealed class WindowsAccessoryBatteryReader : WinRtFallbackBatteryReader
    {
        public WindowsAccessoryBatteryReader(
            IGattAccessoryClient gatt,
            MonitoringPlatform platform = MonitoringPlatform.Desktop)
            : base(platform, WinRtMonitoringComposition.SharedBatteryCache)
        {
            if (gatt == null)
            {
                throw new ArgumentNullException(nameof(gatt));
            }
        }
    }

    public sealed class DeviceHubBatteryReader : WinRtFallbackBatteryReader
    {
        public DeviceHubBatteryReader()
            : base(MonitoringPlatform.MobileModern, WinRtMonitoringComposition.SharedBatteryCache)
        {
        }
    }
}
