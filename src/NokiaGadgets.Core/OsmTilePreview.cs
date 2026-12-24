namespace NokiaGadgets.Core;

public sealed class OsmTilePreviewTile
{
    public OsmTilePreviewTile(int x, int y, string url, double left, double top)
    {
        X = x;
        Y = y;
        Url = url;
        Left = left;
        Top = top;
    }

    public int X { get; }

    public int Y { get; }

    public string Url { get; }

    public double Left { get; }

    public double Top { get; }
}

public sealed class OsmTilePreviewFrame
{
    public OsmTilePreviewFrame(
        int zoom,
        int width,
        int height,
        double pinLeft,
        double pinTop,
        IReadOnlyList<OsmTilePreviewTile> tiles)
    {
        Zoom = zoom;
        Width = width;
        Height = height;
        PinLeft = pinLeft;
        PinTop = pinTop;
        Tiles = tiles;
    }

    public int Zoom { get; }

    public int Width { get; }

    public int Height { get; }

    public double PinLeft { get; }

    public double PinTop { get; }

    public IReadOnlyList<OsmTilePreviewTile> Tiles { get; }
}

public static class OsmTilePreview
{
    public const int TileSize = 256;

    public const int DefaultZoom = 15;

    public const int DefaultWidth = 640;

    public const int DefaultHeight = 200;

    public const int CompactHeight = 200;

    public const int WideHeight = 272;

    public const double WideBreakpoint = 800;

    public static int HeightFor(double windowWidth)
    {
        return windowWidth > WideBreakpoint ? WideHeight : CompactHeight;
    }

    public static OsmTilePreviewFrame Build(
        double latitude,
        double longitude,
        int width = DefaultWidth,
        int height = DefaultHeight,
        int zoom = DefaultZoom)
    {
        var clampedZoom = Math.Max(0, Math.Min(19, zoom));
        var clampedWidth = Math.Max(1, width);
        var clampedHeight = Math.Max(1, height);
        var worldSize = TileSize * Math.Pow(2, clampedZoom);
        var centerX = (longitude + 180d) / 360d * worldSize;
        var latRad = latitude * Math.PI / 180d;
        var centerY = (1d - Math.Log(Math.Tan(latRad) + (1d / Math.Cos(latRad))) / Math.PI) / 2d * worldSize;
        var originX = centerX - (clampedWidth / 2d);
        var originY = centerY - (clampedHeight / 2d);
        var firstTileX = (int)Math.Floor(originX / TileSize);
        var firstTileY = (int)Math.Floor(originY / TileSize);
        var lastTileX = (int)Math.Floor((originX + clampedWidth - 1) / TileSize);
        var lastTileY = (int)Math.Floor((originY + clampedHeight - 1) / TileSize);
        var maxIndex = (1 << clampedZoom) - 1;
        var tiles = new List<OsmTilePreviewTile>();
        for (var tileY = firstTileY; tileY <= lastTileY; tileY++)
        {
            for (var tileX = firstTileX; tileX <= lastTileX; tileX++)
            {
                var wrappedX = ((tileX % (maxIndex + 1)) + (maxIndex + 1)) % (maxIndex + 1);
                var clampedY = Math.Max(0, Math.Min(maxIndex, tileY));
                tiles.Add(new OsmTilePreviewTile(
                    wrappedX,
                    clampedY,
                    "https://tile.openstreetmap.org/"
                        + clampedZoom + "/" + wrappedX + "/" + clampedY + ".png",
                    (tileX * TileSize) - originX,
                    (tileY * TileSize) - originY));
            }
        }

        return new OsmTilePreviewFrame(
            clampedZoom,
            clampedWidth,
            clampedHeight,
            clampedWidth / 2d,
            clampedHeight / 2d,
            tiles);
    }
}
