using System;
using NokiaGadgets.Core;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtAccessoryToastSink : ITaggedAccessoryToastSink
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
                    WinRtToastCopy.Localize(title, body),
                    iconUri,
                    launchArguments,
                    identity);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtAccessoryToastSink", exception);
            }
        }
    }

    public static class WinRtTaggedToast
    {
        public static void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            AccessoryToastIdentity identity)
        {
            var document = new XmlDocument();
            document.LoadXml(AccessoryToastFactory.Xml(title, body, iconUri, launchArguments, false, null));
            var toast = new ToastNotification(document)
            {
                ExpirationTime = DateTimeOffset.UtcNow.AddHours(12),
                Tag = identity.Tag,
                Group = identity.Group
            };
            ToastNotificationManager.CreateToastNotifier().Show(toast);
            RuntimeDiagnosticLog.Write(
                "notification",
                $"shown at={DateTimeOffset.Now:o} tag={identity.Tag} launch={launchArguments} body={body}");
        }
    }
}
