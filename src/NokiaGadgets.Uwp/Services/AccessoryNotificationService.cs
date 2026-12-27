using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using CoreNotifications = NokiaGadgets.Core.AccessoryNotificationService;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class AccessoryNotificationService : IAccessoryNotificationService
    {
        private readonly AccessoryChangeCoordinator _coordinator;

        public AccessoryNotificationService(
            INotificationService notifications,
            TreasureTagAlertCoordinator alerts,
            DeviceCatalogService catalog)
        {
            var inner = new CoreNotifications(
                new WinRtAccessorySnapshotStore(),
                new WinRtDeviceNotificationSettings(),
                new NotificationToastSink(notifications),
                alerts,
                WinRtBatteryProgressToast.CreateIfSupported(),
                WinRtBluetoothRadioMonitor.Shared);
            _coordinator = WinRtMonitoringComposition.Foreground.CreateCoordinator(
                catalog,
                inner,
                ForegroundAccessoryEvents.CreateOptions());
        }

        public Task ObserveAsync(IReadOnlyList<ConnectedDevice> devices)
        {
            return ObserveAsync(devices, AccessoryChangeSources.List);
        }

        public Task ObserveAsync(IReadOnlyList<ConnectedDevice> devices, string source)
        {
            return Task.Run(() => _coordinator.ObserveSnapshotAsync(devices, source));
        }

        public sealed class AlertToastSink : NokiaGadgets.Core.IAccessoryToastSink
        {
            private readonly INotificationService _notifications;

            public AlertToastSink(INotificationService notifications)
            {
                _notifications = notifications;
            }

            public void Show(
                string title,
                string body,
                string iconUri,
                string launchArguments,
                bool silent = false,
                string? audioUri = null)
            {
                _notifications.ShowToast(
                    title,
                    UiDeviceCopy.LocalizeToastBody(title, body),
                    iconUri,
                    launchArguments,
                    silent,
                    audioUri);
            }
        }

        private sealed class NotificationToastSink : NokiaGadgets.Core.ITaggedAccessoryToastSink
        {
            private readonly INotificationService _notifications;

            public NotificationToastSink(INotificationService notifications)
            {
                _notifications = notifications;
            }

            public void ShowTagged(
                string title,
                string body,
                string iconUri,
                string launchArguments,
                AccessoryToastIdentity identity)
            {
                try
                {
                    WinRtTaggedToast.Show(
                        title,
                        UiDeviceCopy.LocalizeToastBody(title, body),
                        iconUri,
                        launchArguments,
                        identity);
                }
                catch (System.Exception exception)
                {
                    RuntimeExceptionLog.Write("AccessoryNotificationService", exception);
                }
            }

            public void Show(
                string title,
                string body,
                string iconUri,
                string launchArguments,
                bool silent = false,
                string? audioUri = null)
            {
                _notifications.ShowToast(
                    title,
                    UiDeviceCopy.LocalizeToastBody(title, body),
                    iconUri,
                    launchArguments,
                    silent,
                    audioUri);
            }
        }
    }
}
