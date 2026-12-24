using System.IO.Compression;

namespace NokiaGadgets.Core.Tests;

public sealed class SplashScreenAssetTests
{
    [Fact]
    public void Splash_manifest_uses_a_transparent_background()
    {
        var manifest = File.ReadAllText(Path.Combine(FindUwpRoot(), "Package.appxmanifest"));
        Assert.Contains("SplashScreen Image=\"Assets\\SplashScreen.png\" BackgroundColor=\"transparent\"", manifest);
    }

    [Theory]
    [InlineData("SplashScreen.png", 620, 300)]
    [InlineData("SplashScreen.scale-200.png", 1240, 600)]
    [InlineData("SplashScreen.scale-240.png", 1488, 720)]
    public void Splash_image_keeps_the_wide_logo_on_a_transparent_canvas(string fileName, int width, int height)
    {
        var path = Path.Combine(FindUwpRoot(), "Assets", fileName);
        Assert.True(File.Exists(path), path);

        var image = PngRgbaImage.Load(path);
        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        Assert.Equal(0, image.AlphaAt(0, 0));
        Assert.Equal(0, image.AlphaAt(width - 1, 0));
        Assert.Equal(0, image.AlphaAt(0, height - 1));
        Assert.Equal(0, image.AlphaAt(width - 1, height - 1));
        Assert.True(image.HasVisibleCenterArtwork(), "The splash icon should stay visible in the center.");
    }

    private static string FindUwpRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp folder was not found.");
    }

    private sealed class PngRgbaImage
    {
        private readonly byte[] _pixels;

        private PngRgbaImage(int width, int height, byte[] pixels)
        {
            Width = width;
            Height = height;
            _pixels = pixels;
        }

        public int Width { get; }

        public int Height { get; }

        public byte AlphaAt(int x, int y)
        {
            return _pixels[((y * Width) + x) * 4 + 3];
        }

        public bool HasVisibleCenterArtwork()
        {
            var left = Width / 3;
            var right = (Width * 2) / 3;
            var top = Height / 3;
            var bottom = (Height * 2) / 3;
            for (var y = top; y < bottom; y++)
            {
                for (var x = left; x < right; x++)
                {
                    var index = ((y * Width) + x) * 4;
                    if (_pixels[index + 3] > 200 && (_pixels[index] > 200 || _pixels[index + 1] > 200 || _pixels[index + 2] > 200))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static PngRgbaImage Load(string path)
        {
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 24);
            Assert.Equal(137, bytes[0]);
            var width = ReadInt(bytes, 16);
            var height = ReadInt(bytes, 20);
            Assert.Equal(8, bytes[24]);
            Assert.Equal(6, bytes[25]);

            using var compressed = new MemoryStream();
            var offset = 8;
            while (offset + 8 <= bytes.Length)
            {
                var length = ReadInt(bytes, offset);
                var type = System.Text.Encoding.ASCII.GetString(bytes, offset + 4, 4);
                if (type == "IDAT")
                {
                    compressed.Write(bytes, offset + 8, length);
                }

                offset += 12 + length;
                if (type == "IEND")
                {
                    break;
                }
            }

            compressed.Position = 0;
            using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
            using var raw = new MemoryStream();
            zlib.CopyTo(raw);
            var filtered = raw.ToArray();
            var stride = width * 4;
            var pixels = new byte[height * stride];
            var source = 0;
            for (var y = 0; y < height; y++)
            {
                var filter = filtered[source++];
                for (var x = 0; x < stride; x++)
                {
                    var value = filtered[source++];
                    var left = x >= 4 ? pixels[(y * stride) + x - 4] : (byte)0;
                    var up = y > 0 ? pixels[((y - 1) * stride) + x] : (byte)0;
                    var upLeft = y > 0 && x >= 4 ? pixels[((y - 1) * stride) + x - 4] : (byte)0;
                    pixels[(y * stride) + x] = filter switch
                    {
                        0 => value,
                        1 => (byte)(value + left),
                        2 => (byte)(value + up),
                        3 => (byte)(value + ((left + up) / 2)),
                        4 => (byte)(value + Paeth(left, up, upLeft)),
                        _ => throw new InvalidDataException("Unsupported PNG filter.")
                    };
                }
            }

            return new PngRgbaImage(width, height, pixels);
        }

        private static int ReadInt(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
        }

        private static byte Paeth(byte left, byte up, byte upLeft)
        {
            var estimate = left + up - upLeft;
            var distanceLeft = Math.Abs(estimate - left);
            var distanceUp = Math.Abs(estimate - up);
            var distanceUpLeft = Math.Abs(estimate - upLeft);
            if (distanceLeft <= distanceUp && distanceLeft <= distanceUpLeft)
            {
                return left;
            }

            return distanceUp <= distanceUpLeft ? up : upLeft;
        }
    }
}
