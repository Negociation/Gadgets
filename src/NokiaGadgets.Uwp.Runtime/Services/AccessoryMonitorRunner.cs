using System;
using System.IO;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Persistence;
using NokiaGadgets.Uwp.Services;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class AccessoryMonitorRunner
    {
        public static async Task RunAsync()
        {
            try
            {
                if (!WinRtBackgroundExecutionSettings.IsEnabled())
                {
                    RuntimeDiagnosticLog.Write("monitor", "background disabled");
                    return;
                }

                RuntimeDiagnosticLog.Write("monitor", "background scan start");

                var scanner = new WinRtBluetoothScanner(new WinRtGattAccessoryClient());
                var store = new SqliteDeviceStore(Path.Combine(ApplicationData.Current.LocalFolder.Path, "nokia-gadgets.db"));
                var catalog = new DeviceCatalogService(scanner, store);
                await WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync().ConfigureAwait(false);
                if (WinRtBluetoothRadioMonitor.Shared.IsOn)
                {
                    await catalog.RefreshAsync().ConfigureAwait(false);
                }
                else
                {
                    await catalog.MarkBluetoothDisconnectedAsync().ConfigureAwait(false);
                }

                var devices = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
                var settings = new WinRtDeviceNotificationSettings();
                var toasts = new WinRtAccessoryToastSink();
                var notifications = new AccessoryNotificationService(
                    new WinRtAccessorySnapshotStore(),
                    settings,
                    toasts,
                    new TreasureTagAlertCoordinator(
                        settings,
                        toasts,
                        quietZones: new WinRtQuietZoneStore(),
                        wifi: WinRtWifiNetworkService.Shared),
                    WinRtBatteryProgressToast.CreateIfSupported(),
                    WinRtBluetoothRadioMonitor.Shared);
                notifications.Observe(devices);
                var stamp = DateTime.UtcNow.ToString("o");
                ApplicationData.Current.LocalSettings.Values[AccessoryMonitorSchedule.LastRunSettingsKey] = stamp;
                File.WriteAllText(Path.Combine(ApplicationData.Current.LocalFolder.Path, "monitor-last-run.txt"), stamp);
            }
            catch (Exception exception)
            {
                try
                {
                    File.WriteAllText(Path.Combine(ApplicationData.Current.LocalFolder.Path, "monitor-error.txt"), exception.ToString());
                }
                catch (Exception)
                {
                }

                throw;
            }
        }
    }
}
