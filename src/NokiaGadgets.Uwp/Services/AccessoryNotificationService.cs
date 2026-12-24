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
        private readonly CoreNotifications _inner;

        public AccessoryNotificationService(
            INotificationService notifications,
            TreasureTagAlertCoordinator alerts)
        {
            _inner = new CoreNotifications(
                new WinRtAccessorySnapshotStore(),
                new WinRtDeviceNotificationSettings(),
                new NotificationToastSink(notifications),
                alerts,
                WinRtBatteryProgressToast.CreateIfSupported(),
                WinRtBluetoothRadioMonitor.Shared);
        }

        public async Task ObserveAsync(IReadOnlyList<ConnectedDevice> devices)
        {
            await WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync().ConfigureAwait(true);
            _inner.Observe(devices);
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

        private sealed class NotificationToastSink : NokiaGadgets.Core.IAccessoryToastSink
        {
            private readonly INotificationService _notifications;

            public NotificationToastSink(INotificationService notifications)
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
    }
}
