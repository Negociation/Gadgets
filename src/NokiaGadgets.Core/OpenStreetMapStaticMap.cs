using System.Globalization;

namespace NokiaGadgets.Core;

public static class OpenStreetMapStaticMap
{
    public const int DefaultZoom = 15;

    public const int DefaultWidth = 640;

    public const int DefaultHeight = 180;

    public static string BuildPreviewUrl(
        double latitude,
        double longitude,
        int width = DefaultWidth,
        int height = DefaultHeight,
        int zoom = DefaultZoom)
    {
        var lat = Format(latitude);
        var lon = Format(longitude);
        var clampedZoom = Math.Max(0, Math.Min(18, zoom));
        var clampedWidth = Math.Max(1, Math.Min(1280, width));
        var clampedHeight = Math.Max(1, Math.Min(1280, height));
        var center = Uri.EscapeDataString(lat + "," + lon);
        var markers = Uri.EscapeDataString(lat + "," + lon);
        return "https://mapmap.ai/api/static-map"
            + "?center=" + center
            + "&zoom=" + clampedZoom.ToString(CultureInfo.InvariantCulture)
            + "&size=" + clampedWidth.ToString(CultureInfo.InvariantCulture)
            + "x" + clampedHeight.ToString(CultureInfo.InvariantCulture)
            + "&markers=" + markers;
    }

    private static string Format(double value)
    {
        return value.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
