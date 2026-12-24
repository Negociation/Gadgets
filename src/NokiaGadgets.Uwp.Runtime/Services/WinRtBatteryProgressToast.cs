using System;
using NokiaGadgets.Core;
using Windows.Data.Xml.Dom;
using Windows.System.Profile;
using Windows.UI.Notifications;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtBatteryProgressToast : IBatteryProgressToast
    {
        private const string Group = "battery";

        private WinRtBatteryProgressToast()
        {
        }

        // Null where the bar is unsupported, so the text toast is used instead.
        public static IBatteryProgressToast? CreateIfSupported()
        {
            return AccessoryToastFactory.SupportsBatteryProgress(AnalyticsInfo.VersionInfo.DeviceFamily)
                ? new WinRtBatteryProgressToast()
                : null;
        }

        public void Show(string bluetoothAddress, string title, int percent, string iconUri, string launchArguments)
        {
            Run(() =>
            {
                var document = new XmlDocument();
                document.LoadXml(AccessoryToastFactory.BatteryProgressXml(
                    title,
                    WinRtToastCopy.Text(UiStringKeys.ListingDetailsBattery, "Battery"),
                    WinRtToastCopy.Text(UiStringKeys.ToastBatteryProgressStatus, "Battery is low. Please charge it."),
                    iconUri,
                    launchArguments));
                ToastNotificationManager.CreateToastNotifier().Show(new ToastNotification(document)
                {
                    Tag = bluetoothAddress,
                    Group = Group,
                    Data = Data(percent),
                    ExpirationTime = DateTimeOffset.UtcNow.AddHours(12)
                });
            });
        }

        public void Update(string bluetoothAddress, int percent)
        {
            Run(() => ToastNotificationManager.CreateToastNotifier().Update(Data(percent), bluetoothAddress, Group));
        }

        public void Remove(string bluetoothAddress)
        {
            Run(() => ToastNotificationManager.History.Remove(bluetoothAddress, Group));
        }

        private static NotificationData Data(int percent)
        {
            var data = new NotificationData();
            foreach (var pair in AccessoryToastFactory.BatteryProgressValues(percent))
            {
                data.Values[pair.Key] = pair.Value;
            }

            return data;
        }

        private static void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBatteryProgressToast", exception);
            }
        }
    }
}
