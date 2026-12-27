using System;
using System.IO;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class AccessoryMonitorRunner
    {
        private static readonly TimeSpan EventRetryDelay = TimeSpan.FromMilliseconds(2500);

        public static Task RunAsync()
        {
            return RunAsync(WinRtMonitoringComposition.SelectCurrent(), AccessoryChangeSources.Timer);
        }

        public static Task RunDeviceHubEventAsync()
        {
            return RunAsync(WinRtMonitoringComposition.SelectCurrent(), AccessoryChangeSources.OemTrigger);
        }

        public static async Task RunAsync(WinRtMonitoringComposition composition, string source)
        {
            try
            {
                if (!WinRtBackgroundExecutionSettings.IsEnabled())
                {
                    RuntimeDiagnosticLog.Write("monitor", "background disabled source=" + source);
                    return;
                }

                RuntimeDiagnosticLog.Write(
                    "monitor",
                    $"background start source={source} platform={composition.Context.Platform} at={DateTimeOffset.Now:o}");

                var catalog = composition.CreateCatalog(out IDeviceStore _);
                var coordinator = composition.CreateCoordinator(
                    catalog,
                    WinRtMonitoringComposition.CreateBackgroundNotifications());

                if (source == AccessoryChangeSources.OemTrigger)
                {
                    if (composition.Context.Platform != MonitoringPlatform.MobileModern)
                    {
                        return;
                    }

                    var processed = await coordinator.ProcessEventsAsync(source).ConfigureAwait(false);
                    if (processed == 0)
                    {
                        // The original OEM trigger can arrive before the service worker publishes its event.
                        await Task.Delay(EventRetryDelay).ConfigureAwait(false);
                        processed = await coordinator.ProcessEventsAsync(source).ConfigureAwait(false);
                    }

                    RuntimeDiagnosticLog.Write("monitor", $"source={source} processed={processed}");
                    await NotifyPendingSetupAsync(catalog).ConfigureAwait(false);
                    RecordRun();
                    await WinRtTreasureTagBackground.SynchronizeAsync().ConfigureAwait(false);
                    await RefreshBatteryAsync(composition, catalog).ConfigureAwait(false);
                    return;
                }

                await coordinator.ProcessEventsAsync(source).ConfigureAwait(false);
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
                await coordinator.ObserveSnapshotAsync(devices, source).ConfigureAwait(false);
                await NotifyPendingSetupAsync(catalog).ConfigureAwait(false);
                RecordRun();
                if (composition.Context.Platform != MonitoringPlatform.Desktop)
                {
                    await WinRtTreasureTagBackground.SynchronizeAsync().ConfigureAwait(false);
                }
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

        private static async Task NotifyPendingSetupAsync(DeviceCatalogService catalog)
        {
            if (!WinRtAutoWizardSettings.IsEnabled())
            {
                return;
            }

            var uiOpenPath = Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.UiOpenFileName);
            var isUiOpen = File.Exists(uiOpenPath)
                && BackgroundExecutionPreference.IsEnabled(File.ReadAllText(uiOpenPath).Trim());
            if (isUiOpen)
            {
                return;
            }

            foreach (var address in await catalog.ClaimSetupNotificationsAsync().ConfigureAwait(false))
            {
                var device = await catalog.FindAsync(address).ConfigureAwait(false);
                if (device == null)
                {
                    continue;
                }

                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (!AutoWizardPolicy.ShouldLaunchRestored(
                        true,
                        device,
                        await catalog.IsOobeCompletedAsync(address).ConfigureAwait(false),
                        await catalog.IsHiddenAsync(address).ConfigureAwait(false)))
                {
                    continue;
                }

                var name = string.IsNullOrWhiteSpace(device.Name) ? profile.DisplayName : device.Name;
                var message = WinRtToastCopy.Text(
                    "DeletedDevice_SetupNotification",
                    "Toque para configurar este acessório novamente.");
                new WinRtAccessoryToastSink().Show(
                    name,
                    message,
                    ListingTileIcon.UriForList(profile.IconKey),
                    WizardLaunchUri.PendingLaunch(address));
            }
        }

        private static async Task RefreshBatteryAsync(WinRtMonitoringComposition composition, DeviceCatalogService catalog)
        {
            try
            {
                await composition.CreateBatteryRefreshService(catalog).RefreshAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("battery", exception);
            }
        }

        private static void RecordRun()
        {
            var stamp = DateTime.UtcNow.ToString("o");
            ApplicationData.Current.LocalSettings.Values[AccessoryMonitorSchedule.LastRunSettingsKey] = stamp;
            File.WriteAllText(Path.Combine(ApplicationData.Current.LocalFolder.Path, "monitor-last-run.txt"), stamp);
        }
    }

}
