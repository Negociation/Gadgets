using System;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class TreasureTagBitmapCodec
    {
        public static async System.Threading.Tasks.Task<DecodedImage> DecodeAsync(byte[] bytes)
        {
            using (var stream = new InMemoryRandomAccessStream())
            {
                await stream.WriteAsync(bytes.AsBuffer());
                stream.Seek(0);
                var decoder = await BitmapDecoder.CreateAsync(stream);
                var data = await decoder.GetPixelDataAsync(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied,
                    new BitmapTransform(),
                    ExifOrientationMode.IgnoreExifOrientation,
                    ColorManagementMode.DoNotColorManage);
                return new DecodedImage((int)decoder.PixelWidth, (int)decoder.PixelHeight, data.DetachPixelData());
            }
        }

        public static DecodedImage CreateTransparent(int width, int height)
        {
            return new DecodedImage(width, height, new byte[width * height * 4]);
        }

        public static async System.Threading.Tasks.Task<byte[]> EncodeAsync(DecodedImage image)
        {
            using (var stream = new InMemoryRandomAccessStream())
            {
                var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
                encoder.SetPixelData(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied,
                    (uint)image.Width,
                    (uint)image.Height,
                    96,
                    96,
                    image.Pixels);
                await encoder.FlushAsync();
                stream.Seek(0);
                var bytes = new byte[stream.Size];
                await stream.ReadAsync(bytes.AsBuffer(), (uint)stream.Size, InputStreamOptions.None);
                return bytes;
            }
        }

        public static byte[] Sample(DecodedImage image, double u, double v)
        {
            var x = Math.Min(image.Width - 1, Math.Max(0, (int)(u * image.Width)));
            var y = Math.Min(image.Height - 1, Math.Max(0, (int)(v * image.Height)));
            var index = ((y * image.Width) + x) * 4;
            return new[]
            {
                image.Pixels[index],
                image.Pixels[index + 1],
                image.Pixels[index + 2],
                image.Pixels[index + 3]
            };
        }

        public static void SetPixel(DecodedImage image, int x, int y, byte[] bgra)
        {
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return;
            }

            var index = ((y * image.Width) + x) * 4;
            image.Pixels[index] = bgra[0];
            image.Pixels[index + 1] = bgra[1];
            image.Pixels[index + 2] = bgra[2];
            image.Pixels[index + 3] = bgra[3];
        }

        public static void OverlayScaled(
            DecodedImage target,
            DecodedImage overlay,
            int originX,
            int originY,
            int size)
        {
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var sample = Sample(overlay, (x + 0.5) / size, (y + 0.5) / size);
                    if (sample[3] == 0)
                    {
                        continue;
                    }

                    Blend(target, originX + x, originY + y, sample);
                }
            }
        }

        private static void Blend(DecodedImage image, int x, int y, byte[] overlay)
        {
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return;
            }

            var index = ((y * image.Width) + x) * 4;
            var overlayAlpha = overlay[3] / 255d;
            var baseAlpha = image.Pixels[index + 3] / 255d;
            var outAlpha = overlayAlpha + (baseAlpha * (1d - overlayAlpha));
            if (outAlpha <= 0)
            {
                image.Pixels[index] = 0;
                image.Pixels[index + 1] = 0;
                image.Pixels[index + 2] = 0;
                image.Pixels[index + 3] = 0;
                return;
            }

            image.Pixels[index] = BlendChannel(overlay[0], image.Pixels[index], overlayAlpha, baseAlpha, outAlpha);
            image.Pixels[index + 1] = BlendChannel(overlay[1], image.Pixels[index + 1], overlayAlpha, baseAlpha, outAlpha);
            image.Pixels[index + 2] = BlendChannel(overlay[2], image.Pixels[index + 2], overlayAlpha, baseAlpha, outAlpha);
            image.Pixels[index + 3] = (byte)Math.Round(outAlpha * 255d);
        }

        private static byte BlendChannel(byte overlay, byte destination, double overlayAlpha, double baseAlpha, double outAlpha)
        {
            var value = ((overlay * overlayAlpha) + (destination * baseAlpha * (1d - overlayAlpha))) / outAlpha;
            return (byte)Math.Max(0, Math.Min(255, Math.Round(value)));
        }

        public sealed class DecodedImage
        {
            public DecodedImage(int width, int height, byte[] pixels)
            {
                Width = width;
                Height = height;
                Pixels = pixels;
            }

            public int Width { get; }

            public int Height { get; }

            public byte[] Pixels { get; }
        }
    }
}
