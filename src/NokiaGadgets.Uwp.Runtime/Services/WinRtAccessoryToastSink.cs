using System;
using NokiaGadgets.Core;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtAccessoryToastSink : IAccessoryToastSink
    {
        public void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            try
            {
                var document = new XmlDocument();
                document.LoadXml(AccessoryToastFactory.Xml(
                    title,
                    WinRtToastCopy.Localize(title, body),
                    iconUri,
                    launchArguments,
                    silent,
                    audioUri));
                ToastNotificationManager.CreateToastNotifier().Show(new ToastNotification(document)
                {
                    ExpirationTime = DateTimeOffset.UtcNow.AddHours(12)
                });
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtAccessoryToastSink", exception);
            }
        }
    }
}
