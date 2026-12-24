using System;
using NokiaGadgets.Core;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class TreasureTagCustomIconComposer
    {
        private const int OverlaySize = 297;

        public static async System.Threading.Tasks.Task<string> EnsureAsync(
            string bluetoothAddress,
            byte[] customImageBytes,
            bool forceRewrite = false)
        {
            if (customImageBytes == null || customImageBytes.Length == 0)
            {
                return TreasureTagComposedIcon.CustomUri(bluetoothAddress);
            }

            var folder = await ApplicationData.Current.LocalFolder.CreateFolderAsync(
                "TreasureTagIcons",
                CreationCollisionOption.OpenIfExists);
            if (!forceRewrite)
            {
                var existing = await FindLatestUriAsync(folder, bluetoothAddress);
                if (!string.IsNullOrWhiteSpace(existing))
                {
                    return existing;
                }
            }

            var overlay = await ComposeOverlayAsync(customImageBytes);
            var stamp = DateTime.UtcNow.Ticks;
            var uniqueName = FileNameFromRelative(TreasureTagComposedIcon.UniqueCustomRelativePath(bluetoothAddress, stamp));
            var uniqueFile = await folder.CreateFileAsync(uniqueName, CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteBytesAsync(uniqueFile, overlay);
            await TryWriteCanonicalAsync(folder, bluetoothAddress, overlay);
            await TryDeleteOlderIconsAsync(folder, bluetoothAddress, uniqueName);
            return TreasureTagComposedIcon.UniqueCustomUri(bluetoothAddress, stamp);
        }

        private static async System.Threading.Tasks.Task<string> FindLatestUriAsync(
            StorageFolder folder,
            string bluetoothAddress)
        {
            StorageFile latest = null;
            DateTimeOffset latestModified = DateTimeOffset.MinValue;
            var files = await folder.GetFilesAsync();
            foreach (var file in files)
            {
                if (!TreasureTagComposedIcon.IsCustomIconFile(file.Name, bluetoothAddress))
                {
                    continue;
                }

                var properties = await file.GetBasicPropertiesAsync();
                if (latest == null || properties.DateModified > latestModified)
                {
                    latest = file;
                    latestModified = properties.DateModified;
                }
            }

            return latest == null
                ? null
                : "ms-appdata:///local/TreasureTagIcons/" + latest.Name;
        }

        private static async System.Threading.Tasks.Task TryWriteCanonicalAsync(
            StorageFolder folder,
            string bluetoothAddress,
            byte[] overlay)
        {
            try
            {
                var file = await folder.CreateFileAsync(
                    ConnectedAddressFileName(bluetoothAddress),
                    CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteBytesAsync(file, overlay);
            }
            catch (Exception)
            {
            }
        }

        private static async System.Threading.Tasks.Task TryDeleteOlderIconsAsync(
            StorageFolder folder,
            string bluetoothAddress,
            string keepFileName)
        {
            try
            {
                var files = await folder.GetFilesAsync();
                foreach (var file in files)
                {
                    if (!TreasureTagComposedIcon.IsCustomIconFile(file.Name, bluetoothAddress)
                        || string.Equals(file.Name, keepFileName, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(file.Name, ConnectedAddressFileName(bluetoothAddress), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        await file.DeleteAsync();
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static string FileNameFromRelative(string relative)
        {
            var slash = relative.LastIndexOf('/');
            return slash >= 0 ? relative.Substring(slash + 1) : relative;
        }

        public static string ConnectedAddressFileName(string bluetoothAddress)
        {
            var relative = TreasureTagComposedIcon.CustomRelativePath(bluetoothAddress);
            var slash = relative.LastIndexOf('/');
            return slash >= 0 ? relative.Substring(slash + 1) : relative;
        }

        private static async System.Threading.Tasks.Task<byte[]> ComposeOverlayAsync(byte[] customImageBytes)
        {
            var photo = await TreasureTagBitmapCodec.DecodeAsync(customImageBytes);
            var overlay = TreasureTagBitmapCodec.CreateTransparent(OverlaySize, OverlaySize);
            OverlayCircularPhoto(overlay, photo);
            return await TreasureTagBitmapCodec.EncodeAsync(overlay);
        }

        private static void OverlayCircularPhoto(TreasureTagBitmapCodec.DecodedImage target, TreasureTagBitmapCodec.DecodedImage photo)
        {
            var radius = OverlaySize / 2d;
            var center = radius;
            for (var y = 0; y < OverlaySize; y++)
            {
                for (var x = 0; x < OverlaySize; x++)
                {
                    var dx = x - center + 0.5;
                    var dy = y - center + 0.5;
                    if ((dx * dx) + (dy * dy) > radius * radius)
                    {
                        continue;
                    }

                    var sample = TreasureTagBitmapCodec.Sample(photo, x / (double)OverlaySize, y / (double)OverlaySize);
                    TreasureTagBitmapCodec.SetPixel(target, x, y, sample);
                }
            }
        }
    }
}
