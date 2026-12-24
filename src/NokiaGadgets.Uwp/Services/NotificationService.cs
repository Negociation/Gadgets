using System;
using NokiaGadgets.Core;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class NotificationService : INotificationService
    {
        private readonly object _sync = new object();
        private bool _initialized;

        public void Initialize()
        {
            lock (_sync)
            {
                if (_initialized)
                {
                    return;
                }

                _initialized = true;
            }
        }

        public void ShowToast(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            Initialize();
            try
            {
                var document = new XmlDocument();
                document.LoadXml(AccessoryToastFactory.Xml(title, body, iconUri, launchArguments, silent, audioUri));
                ToastNotificationManager.CreateToastNotifier().Show(new ToastNotification(document)
                {
                    ExpirationTime = DateTimeOffset.UtcNow.AddHours(12)
                });
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("NotificationService", exception);
            }
        }
    }
}
