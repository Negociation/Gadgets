using System;
using System.Runtime.InteropServices.WindowsRuntime;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class TreasureTagLiveTileComposer
    {
        public static async System.Threading.Tasks.Task<string> EnsureAsync(
            string iconKey,
            string bluetoothAddress,
            string overlayUri)
        {
            var folder = await ApplicationData.Current.LocalFolder.CreateFolderAsync(
                "TreasureTagTiles",
                CreationCollisionOption.OpenIfExists);
            var composed = await ComposeAsync(iconKey, overlayUri);
            try
            {
                var file = await folder.CreateFileAsync(
                    FileName(bluetoothAddress),
                    CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteBytesAsync(file, composed);
                return TreasureTagComposedIcon.LiveTileUri(bluetoothAddress);
            }
            catch (Exception)
            {
                var stamp = DateTime.UtcNow.Ticks;
                var uniqueName = FileName(bluetoothAddress).Replace(".png", "-" + stamp + ".png");
                var uniqueFile = await folder.CreateFileAsync(uniqueName, CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteBytesAsync(uniqueFile, composed);
                return "ms-appdata:///local/TreasureTagTiles/" + uniqueName;
            }
        }

        private static string FileName(string bluetoothAddress)
        {
            var relative = TreasureTagComposedIcon.LiveTileRelativePath(bluetoothAddress);
            var slash = relative.LastIndexOf('/');
            return slash >= 0 ? relative.Substring(slash + 1) : relative;
        }

        private static async System.Threading.Tasks.Task<byte[]> ComposeAsync(string iconKey, string overlayUri)
        {
            var baseImage = await TreasureTagBitmapCodec.DecodeAsync(
                await ReadUriAsync(TreasureTagComposedIcon.BaseUriForLiveTile(iconKey)));
            var overlay = await TreasureTagBitmapCodec.DecodeAsync(await ReadUriAsync(overlayUri));
            var scaleX = baseImage.Width / TreasureTagOverlayLayout.LiveTileCanvasSize;
            var scaleY = baseImage.Height / TreasureTagOverlayLayout.LiveTileCanvasSize;
            var size = (int)Math.Round(TreasureTagOverlayLayout.LiveTileOverlaySize * scaleX);
            var originX = (int)Math.Round(
                TreasureTagOverlayLayout.LiveTileOverlayOriginX(iconKey) * scaleX);
            var originY = (int)Math.Round(TreasureTagOverlayLayout.LiveTileOverlayTop * scaleY);
            TreasureTagBitmapCodec.OverlayScaled(baseImage, overlay, originX, originY, size);
            return await TreasureTagBitmapCodec.EncodeAsync(baseImage);
        }

        private static async System.Threading.Tasks.Task<byte[]> ReadUriAsync(string uri)
        {
            var file = await StorageFile.GetFileFromApplicationUriAsync(new Uri(uri));
            var buffer = await FileIO.ReadBufferAsync(file);
            return buffer.ToArray();
        }
    }
}
