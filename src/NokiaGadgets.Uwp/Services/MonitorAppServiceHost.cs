using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel;
using Windows.ApplicationModel.AppService;
using Windows.ApplicationModel.Background;
using Windows.Foundation.Collections;
using CoreNotifications = NokiaGadgets.Core.AccessoryNotificationService;

namespace NokiaGadgets.Uwp.Services
{
    public static class MonitorAppServiceHost
    {
        private static BackgroundTaskDeferral _deferral;
        private static AppServiceConnection _connection;
        private static readonly NotificationBlinkSession BlinkSession = new NotificationBlinkSession();
        private static DateTime? LastIdleChargerBlinkClearUtc;

        public static void Handle(IBackgroundTaskInstance taskInstance)
        {
            var details = taskInstance == null ? null : taskInstance.TriggerDetails as AppServiceTriggerDetails;
            if (details == null)
            {
                return;
            }

            if (!string.Equals(details.CallerPackageFamilyName, Package.Current.Id.FamilyName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _deferral = taskInstance.GetDeferral();
            taskInstance.Canceled += OnCanceled;
            _connection = details.AppServiceConnection;
            _connection.RequestReceived += OnRequestReceived;
            _connection.ServiceClosed += OnServiceClosed;
        }

        private static async void OnRequestReceived(AppServiceConnection sender, AppServiceRequestReceivedEventArgs args)
        {
            var requestDeferral = args.GetDeferral();
            try
            {
                var values = ToDictionary(args.Request.Message);
                var notice = AccessoryChangeNoticeCodec.TryDecode(values);
                if (notice != null)
                {
                    await DispatchAsync(notice).ConfigureAwait(false);
                }

                var windowsNotice = WindowsNotificationNoticeCodec.TryDecode(values);
                if (windowsNotice != null)
                {
                    await DispatchWindowsNotificationAsync(windowsNotice).ConfigureAwait(false);
                }

                var snapshot = WindowsNotificationSnapshotNoticeCodec.TryDecode(values);
                if (snapshot != null)
                {
                    await ReconcileChargerBlinkAsync(snapshot).ConfigureAwait(false);
                }

                var treasureNotice = TreasureTagAlertNoticeCodec.TryDecode(values);
                if (treasureNotice != null)
                {
                    await DispatchTreasureTagAlertAsync(treasureNotice).ConfigureAwait(false);
                }

                var response = new ValueSet { ["ok"] = true };
                await args.Request.SendResponseAsync(response);
            }
            catch (Exception exception)
            {
                WriteError(exception);
            }
            finally
            {
                requestDeferral.Complete();
            }
        }

        private static async Task DispatchAsync(AccessoryChangeNotice notice)
        {
            var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var storedDevice = stored.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, notice.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
            if (storedDevice == null)
            {
                return;
            }

            var name = string.IsNullOrWhiteSpace(notice.Name) ? storedDevice.Name : notice.Name;
            var device = ConnectedDevice.Create(
                notice.BluetoothAddress,
                name,
                notice.IsConnected,
                notice.BatteryPercent,
                storedDevice.IsCharging,
                storedDevice.AudioLink,
                storedDevice.HasMicrophone);
            await catalog.ApplyConnectionChangeAsync(device).ConfigureAwait(false);
            AccessoryLiveConnectionHub.Publish(device);

            if (!WinRtBackgroundExecutionSettings.IsEnabled())
            {
                return;
            }

            await WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync().ConfigureAwait(false);
            var notifications = new CoreNotifications(
                new WinRtAccessorySnapshotStore(),
                new WinRtDeviceNotificationSettings(),
                new WinRtAccessoryToastSink(),
                App.Services.GetRequiredService<TreasureTagAlertCoordinator>(),
                WinRtBatteryProgressToast.CreateIfSupported(),
                WinRtBluetoothRadioMonitor.Shared);
            notifications.ObserveChange(device);

            var stamp = DateTime.UtcNow.ToString("o");
            Windows.Storage.ApplicationData.Current.LocalSettings.Values[AccessoryMonitorSchedule.LastRunSettingsKey] = stamp;
            File.WriteAllText(Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, "monitor-last-run.txt"), stamp);
        }

        private static async Task DispatchTreasureTagAlertAsync(TreasureTagAlertNotice notice)
        {
            var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var storedName = FindStoredName(stored, notice.BluetoothAddress);
            if (storedName == null)
            {
                return;
            }

            var name = string.IsNullOrWhiteSpace(notice.Name) ? storedName : notice.Name;
            var device = ConnectedDevice.Create(notice.BluetoothAddress, name, isConnected: true);
            var alerts = App.Services.GetRequiredService<TreasureTagAlertCoordinator>();
            if (notice.Kind == TreasureTagAlertKind.Motion)
            {
                alerts.HandleMotion(device, notice.Value);
                await PlayMotionTagAlertAsync(device.BluetoothAddress).ConfigureAwait(false);
                return;
            }

            alerts.HandleKeyPress(device, notice.Value);
            File.WriteAllText(
                Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, "treasure-alert-handled.txt"),
                DateTime.UtcNow.ToString("o") + " key-press " + notice.BluetoothAddress);
        }

        private static async Task PlayMotionTagAlertAsync(string bluetoothAddress)
        {
            try
            {
                var gatt = App.Services.GetRequiredService<IGattAccessoryClient>();
                await gatt.WriteByteAsync(
                    bluetoothAddress,
                    NokiaUuids.ImmediateAlert,
                    NokiaUuids.AlertLevel,
                    TreasureTagPlaySoundChrome.PlayLevel,
                    writeWithoutResponse: true).ConfigureAwait(false);
                await Task.Delay(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
                await gatt.WriteByteAsync(
                    bluetoothAddress,
                    NokiaUuids.ImmediateAlert,
                    NokiaUuids.AlertLevel,
                    TreasureTagPlaySoundChrome.StopLevel,
                    writeWithoutResponse: true).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                WriteError(exception);
            }
        }

        private static async Task DispatchWindowsNotificationAsync(WindowsNotificationNotice notice)
        {
            if (!WinRtBackgroundExecutionSettings.IsEnabled())
            {
                return;
            }

            if (notice != null && notice.IsEnded)
            {
                if (BlinkSession.Ended(notice.NotificationId))
                {
                    await ClearConnectedChargerBlinksAsync().ConfigureAwait(false);
                    WinRtNotificationBlinkState.SetActive(false);
                }

                return;
            }

            notice = await ResolveAppAsync(notice).ConfigureAwait(false);
            if (notice == null || string.IsNullOrWhiteSpace(notice.AppId))
            {
                return;
            }

            WinRtNotificationExclusionStore.RememberApp(notice.AppId, notice.AppName);
            var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var exclusions = WinRtNotificationExclusionStore.LoadExclusions();
            var settings = new WinRtDeviceNotificationSettings();
            var gatt = App.Services.GetRequiredService<IGattAccessoryClient>();
            var history = App.Services.GetRequiredService<INotificationExclusionHistoryStore>();
            var focusActive = WinRtFocusAssistState.IsActive();
            var blinked = false;
            var ignored = false;

            foreach (var device in stored)
            {
                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (profile.Kind == AccessoryKind.WirelessCharger)
                {
                    var ledEnabled = settings.Read(device.BluetoothAddress, DeviceNotificationCatalog.LedOptionId, "0") == "1";
                    var considerFocus = DeviceNotificationToggle.IsOn(
                        settings.Read(
                            device.BluetoothAddress,
                            DeviceNotificationCatalog.FocusOptionId,
                            DeviceNotificationCatalog.DefaultToggleValue(DeviceNotificationCatalog.FocusOptionId)));
                    if (FocusAssistPolicy.ShouldSuppress(considerFocus, focusActive))
                    {
                        continue;
                    }

                    if (ChargerNotificationPolicy.ShouldCountIgnored(ledEnabled, notice.AppId, exclusions))
                    {
                        ignored = true;
                        continue;
                    }

                    if (!ChargerNotificationPolicy.ShouldBlink(ledEnabled, notice.AppId, exclusions))
                    {
                        continue;
                    }

                    try
                    {
                        await new ChargerBlinkWriter(gatt).StartNotificationAsync(device.BluetoothAddress).ConfigureAwait(false);
                        blinked = true;
                    }
                    catch (Exception exception)
                    {
                        WriteError(exception);
                    }

                    continue;
                }

                if (!TreasureTagCustomizeChrome.ShowsPlaySound(profile.Kind) || !device.IsConnected)
                {
                    continue;
                }

                var alertEnabled = DeviceNotificationToggle.IsOn(
                    settings.Read(device.BluetoothAddress, DeviceNotificationCatalog.TagAlertOptionId, "0"));
                var inclusions = WinRtNotificationInclusionStore.Load(device.BluetoothAddress);
                if (!TreasureTagNotificationPolicy.ShouldAlert(alertEnabled, notice.AppId, inclusions))
                {
                    continue;
                }

                if (ShouldSilenceTagNotification(settings, device.BluetoothAddress, focusActive))
                {
                    continue;
                }

                try
                {
                    await PlayTagNotificationAsync(gatt, device.BluetoothAddress).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    WriteError(exception);
                }
            }

            if (ignored)
            {
                await history.IncrementIgnoredAsync(notice.AppId).ConfigureAwait(false);
            }

            if (blinked)
            {
                BlinkSession.Started(notice.NotificationId);
                WinRtNotificationBlinkState.SetActive(true);
            }
        }

        private static async Task ReconcileChargerBlinkAsync(WindowsNotificationSnapshotNotice snapshot)
        {
            if (!WinRtBackgroundExecutionSettings.IsEnabled())
            {
                return;
            }

            var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var exclusions = WinRtNotificationExclusionStore.LoadExclusions();
            var settings = new WinRtDeviceNotificationSettings();
            var gatt = App.Services.GetRequiredService<IGattAccessoryClient>();
            var remainBlinking = false;
            var startSucceeded = false;
            var clearFailed = false;
            var wroteIdleClear = false;
            var latchActive = WinRtNotificationBlinkState.IsActive();
            var nowUtc = DateTime.UtcNow;

            foreach (var device in stored)
            {
                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (profile.Kind != AccessoryKind.WirelessCharger || !device.IsConnected)
                {
                    continue;
                }

                var ledEnabled = settings.Read(device.BluetoothAddress, DeviceNotificationCatalog.LedOptionId, "0") == "1";
                var considerFocus = DeviceNotificationToggle.IsOn(
                    settings.Read(
                        device.BluetoothAddress,
                        DeviceNotificationCatalog.FocusOptionId,
                        DeviceNotificationCatalog.DefaultToggleValue(DeviceNotificationCatalog.FocusOptionId)));
                var shouldRemain = ChargerBlinkReconcilePolicy.ShouldRemainBlinking(
                    ledEnabled,
                    snapshot.VisibleAppIds,
                    exclusions,
                    considerFocus,
                    WinRtFocusAssistState.IsActive());
                if (shouldRemain)
                {
                    remainBlinking = true;
                    if (ChargerBlinkReconcileWritePolicy.ShouldWriteStart(shouldRemain, latchActive))
                    {
                        try
                        {
                            await new ChargerBlinkWriter(gatt).StartNotificationAsync(device.BluetoothAddress).ConfigureAwait(false);
                            startSucceeded = true;
                        }
                        catch (Exception exception)
                        {
                            WriteError(exception);
                        }
                    }

                    continue;
                }

                if (!ChargerBlinkReconcileWritePolicy.ShouldWriteClear(
                    shouldRemain,
                    latchActive,
                    LastIdleChargerBlinkClearUtc,
                    nowUtc))
                {
                    continue;
                }

                try
                {
                    await new ChargerBlinkWriter(gatt).ClearAsync(device.BluetoothAddress).ConfigureAwait(false);
                    wroteIdleClear = true;
                }
                catch (Exception exception)
                {
                    clearFailed = true;
                    WriteError(exception);
                }
            }

            if (remainBlinking)
            {
                if (latchActive || startSucceeded)
                {
                    WinRtNotificationBlinkState.SetActive(true);
                }

                return;
            }

            if (clearFailed)
            {
                return;
            }

            if (wroteIdleClear)
            {
                LastIdleChargerBlinkClearUtc = nowUtc;
            }

            if (latchActive)
            {
                WinRtNotificationBlinkState.SetActive(false);
            }
        }

        private static async Task ClearConnectedChargerBlinksAsync()
        {
            var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var gatt = App.Services.GetRequiredService<IGattAccessoryClient>();
            foreach (var device in stored)
            {
                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (profile.Kind != AccessoryKind.WirelessCharger)
                {
                    continue;
                }

                try
                {
                    await new ChargerBlinkWriter(gatt).ClearAsync(device.BluetoothAddress).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    WriteError(exception);
                }
            }
        }

        private static async Task<WindowsNotificationNotice> ResolveAppAsync(WindowsNotificationNotice notice)
        {
            if (!string.IsNullOrWhiteSpace(notice.AppId) || notice.NotificationId == 0)
            {
                return notice;
            }

            try
            {
                var listener = Windows.UI.Notifications.Management.UserNotificationListener.Current;
                if (listener.GetAccessStatus() != Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Allowed)
                {
                    return notice;
                }

                var notifications = await listener.GetNotificationsAsync(Windows.UI.Notifications.NotificationKinds.Toast);
                foreach (var notification in notifications)
                {
                    if (notification.Id != notice.NotificationId || notification.AppInfo == null)
                    {
                        continue;
                    }

                    var appName = notification.AppInfo.DisplayInfo == null
                        ? string.Empty
                        : notification.AppInfo.DisplayInfo.DisplayName;
                    return new WindowsNotificationNotice(
                        notification.AppInfo.AppUserModelId,
                        appName,
                        notice.NotificationId,
                        notice.IsEnded);
                }
            }
            catch (Exception exception)
            {
                WriteError(exception);
            }

            return notice;
        }

        private static string FindStoredName(IReadOnlyList<ConnectedDevice> stored, string address)
        {
            foreach (var device in stored)
            {
                if (string.Equals(device.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase))
                {
                    return device.Name;
                }
            }

            return null;
        }

        private static bool ShouldSilenceTagNotification(
            WinRtDeviceNotificationSettings settings,
            string bluetoothAddress,
            bool focusActive)
        {
            var quietZones = new WinRtQuietZoneStore();
            WinRtWifiNetworkService.Shared.RefreshCurrentSsid();
            var considerFocus = DeviceNotificationToggle.IsOn(
                settings.Read(
                    bluetoothAddress,
                    DeviceNotificationCatalog.FocusOptionId,
                    DeviceNotificationCatalog.DefaultToggleValue(DeviceNotificationCatalog.FocusOptionId)));
            return TreasureTagNotificationMute.ShouldSilence(
                TreasureTagAlertPolicy.IsQuietZoneActive(settings, bluetoothAddress),
                WinRtWifiNetworkService.Shared.CurrentSsid,
                quietZones.Load(bluetoothAddress),
                DeviceNotificationToggle.IsOn(settings.Read(bluetoothAddress, QuietTimePolicy.EnabledOptionId, "0")),
                DateTime.Now,
                ParseQuietTime(settings.Read(bluetoothAddress, QuietTimePolicy.StartOptionId, QuietTimePolicy.DefaultStart), QuietTimePolicy.DefaultStart),
                ParseQuietTime(settings.Read(bluetoothAddress, QuietTimePolicy.EndOptionId, QuietTimePolicy.DefaultEnd), QuietTimePolicy.DefaultEnd),
                considerFocus,
                focusActive);
        }

        private static TimeSpan ParseQuietTime(string value, string fallback)
        {
            TimeSpan parsed;
            return TimeSpan.TryParse(value, out parsed) ? parsed : TimeSpan.Parse(fallback);
        }

        private static async Task PlayTagNotificationAsync(IGattAccessoryClient gatt, string bluetoothAddress)
        {
            await gatt.WriteByteAsync(
                bluetoothAddress,
                NokiaUuids.ImmediateAlert,
                NokiaUuids.AlertLevel,
                TreasureTagPlaySoundChrome.PlayLevel,
                writeWithoutResponse: true).ConfigureAwait(false);
            await Task.Delay(TreasureTagPlaySoundChrome.OverviewDuration).ConfigureAwait(false);
            await gatt.WriteByteAsync(
                bluetoothAddress,
                NokiaUuids.ImmediateAlert,
                NokiaUuids.AlertLevel,
                TreasureTagPlaySoundChrome.StopLevel,
                writeWithoutResponse: true).ConfigureAwait(false);
        }

        private static Dictionary<string, object> ToDictionary(ValueSet message)
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            if (message == null)
            {
                return values;
            }

            foreach (var pair in message)
            {
                values[pair.Key] = pair.Value;
            }

            return values;
        }

        private static void OnCanceled(IBackgroundTaskInstance sender, BackgroundTaskCancellationReason reason)
        {
            Complete();
        }

        private static void OnServiceClosed(AppServiceConnection sender, AppServiceClosedEventArgs args)
        {
            Complete();
        }

        private static void Complete()
        {
            try
            {
                if (_connection != null)
                {
                    _connection.RequestReceived -= OnRequestReceived;
                    _connection.ServiceClosed -= OnServiceClosed;
                    _connection.Dispose();
                }
            }
            catch (Exception exception)
            {
                WriteError(exception);
            }

            _connection = null;
            if (_deferral != null)
            {
                _deferral.Complete();
                _deferral = null;
            }
        }

        private static void WriteError(Exception exception)
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, "monitor-error.txt"),
                    exception.ToString());
            }
            catch (Exception)
            {
                // Last-resort: the error file itself could not be written.
            }
        }
    }
}
