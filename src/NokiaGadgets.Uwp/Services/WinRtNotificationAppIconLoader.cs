using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.ViewModels;
using Windows.ApplicationModel;
using Windows.Foundation;
using Windows.Foundation.Metadata;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Windows.UI.Xaml.Media.Imaging;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtNotificationAppIconLoader : INotificationAppIconLoader
    {
        private static readonly Size LogoSize = new Size(ExclusionAppTile.LogoRequestSize, ExclusionAppTile.LogoRequestSize);

        public async Task LoadAsync(ExclusionAppViewModel app)
        {
            if (app == null || string.IsNullOrWhiteSpace(app.AppId))
            {
                return;
            }

            try
            {
                if (NotificationAppCatalog.UsesOwnLogo(app.AppId))
                {
                    app.SetIcon(new BitmapImage(new Uri(NotificationAppCatalog.OwnLogoUri)));
                    return;
                }

                var cached = await TryLoadCachedAsync(app.AppId).ConfigureAwait(true);
                if (cached != null)
                {
                    app.SetIcon(cached);
                    return;
                }

                var logo = await TryReadLogoAsync(app.AppId).ConfigureAwait(true);
                if (logo == null || logo.Length == 0)
                {
                    return;
                }

                await SaveCacheAsync(app.AppId, logo).ConfigureAwait(true);
                app.SetIcon(await CreateBitmapAsync(logo).ConfigureAwait(true));
            }
            catch (Exception)
            {
            }
        }

        private static async Task<BitmapImage> TryLoadCachedAsync(string appId)
        {
            var file = await TryGetCacheFileAsync(appId, create: false).ConfigureAwait(true);
            if (file == null)
            {
                return null;
            }

            var buffer = await FileIO.ReadBufferAsync(file);
            if (buffer == null || buffer.Length == 0)
            {
                return null;
            }

            return await CreateBitmapAsync(buffer.ToArray()).ConfigureAwait(true);
        }

        private static async Task<byte[]> TryReadLogoAsync(string appId)
        {
            var fromListener = await TryReadLogoFromListenerAsync(appId).ConfigureAwait(true);
            if (fromListener != null)
            {
                return fromListener;
            }

            return await TryReadLogoFromPackageAsync(appId).ConfigureAwait(true);
        }

        private static async Task<byte[]> TryReadLogoFromListenerAsync(string appId)
        {
            try
            {
                var listener = UserNotificationListener.Current;
                if (listener.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed)
                {
                    return null;
                }

                var notifications = await listener.GetNotificationsAsync(NotificationKinds.Toast);
                foreach (var notification in notifications)
                {
                    if (notification.AppInfo == null
                        || !string.Equals(notification.AppInfo.AppUserModelId, appId, StringComparison.OrdinalIgnoreCase)
                        || notification.AppInfo.DisplayInfo == null)
                    {
                        continue;
                    }

                    var bytes = await ReadLogoAsync(notification.AppInfo.DisplayInfo.GetLogo(LogoSize)).ConfigureAwait(true);
                    if (bytes != null)
                    {
                        return bytes;
                    }
                }
            }
            catch (Exception)
            {
            }

            return null;
        }

        private static async Task<byte[]> TryReadLogoFromPackageAsync(string appId)
        {
            if (!ApiInformation.IsMethodPresent("Windows.ApplicationModel.AppInfo", "GetFromAppUserModelId"))
            {
                return null;
            }

            var direct = await TryReadLogoFromAppInfoAsync(appId).ConfigureAwait(true);
            if (direct != null)
            {
                return direct;
            }

            var family = NotificationAppIdentity.PackageFamilyName(appId);
            if (string.IsNullOrWhiteSpace(family) || string.Equals(appId, family + "!App", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return await TryReadLogoFromAppInfoAsync(family + "!App").ConfigureAwait(true);
        }

        private static async Task<byte[]> TryReadLogoFromAppInfoAsync(string appId)
        {
            try
            {
                var info = AppInfo.GetFromAppUserModelId(appId);
                if (info == null || info.DisplayInfo == null)
                {
                    return null;
                }

                return await ReadLogoAsync(info.DisplayInfo.GetLogo(LogoSize)).ConfigureAwait(true);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static async Task<byte[]> ReadLogoAsync(RandomAccessStreamReference logo)
        {
            if (logo == null)
            {
                return null;
            }

            using (var stream = await logo.OpenReadAsync())
            {
                if (stream == null || stream.Size == 0)
                {
                    return null;
                }

                var bytes = new byte[stream.Size];
                await stream.ReadAsync(bytes.AsBuffer(), (uint)stream.Size, InputStreamOptions.None);
                return bytes;
            }
        }

        private static async Task SaveCacheAsync(string appId, byte[] logo)
        {
            var file = await TryGetCacheFileAsync(appId, create: true).ConfigureAwait(true);
            if (file == null)
            {
                return;
            }

            await FileIO.WriteBytesAsync(file, logo);
        }

        private static async Task<StorageFile> TryGetCacheFileAsync(string appId, bool create)
        {
            var folder = await ApplicationData.Current.LocalFolder.CreateFolderAsync(
                LocalSettingsConstants.NotificationAppIconsFolderName,
                CreationCollisionOption.OpenIfExists);
            var fileName = Sanitize(appId) + "-" + ((int)ExclusionAppTile.LogoRequestSize) + ".png";
            if (create)
            {
                return await folder.CreateFileAsync(fileName, CreationCollisionOption.OpenIfExists);
            }

            try
            {
                return await folder.GetFileAsync(fileName);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static async Task<BitmapImage> CreateBitmapAsync(byte[] bytes)
        {
            var image = new BitmapImage();
            using (var stream = new InMemoryRandomAccessStream())
            {
                await stream.WriteAsync(bytes.AsBuffer());
                stream.Seek(0);
                await image.SetSourceAsync(stream);
            }

            return image;
        }

        private static string Sanitize(string appId)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = appId.Trim().ToCharArray();
            for (var index = 0; index < chars.Length; index++)
            {
                if (Array.IndexOf(invalid, chars[index]) >= 0)
                {
                    chars[index] = '_';
                }
            }

            return new string(chars);
        }
    }
}
