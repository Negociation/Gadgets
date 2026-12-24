namespace NokiaGadgets.Core;

public readonly struct TreasureTagOverlayPlacement
{
    public TreasureTagOverlayPlacement(double size, double topMargin, double leftMargin = 0)
    {
        Size = size;
        TopMargin = topMargin;
        LeftMargin = leftMargin;
    }

    public double Size { get; }

    public double TopMargin { get; }

    public double LeftMargin { get; }
}

public static class TreasureTagOverlayLayout
{
    public const double ListingBaseSize = 81;

    public const double ListingOverlaySize = 32;

    public const double ListingOverlayTopMargin = -10;

    public const double UseSensorHeight = 208;

    public const double UseOverlaySize = 48;

    public const double UseOverlayTopMargin = 75;

    public const double LiveTileCanvasSize = 536;

    public const double LiveTileOverlaySize = 72;

    public const double LiveTileOverlayTop = 217;

    public const double TreasureTagHeroCanvasWidth = 253;

    public const double TreasureTagHeroCanvasHeight = 300;

    public const double TreasureTagHeroSquareCenterX = 100.0;

    public const double TreasureTagLiveTileSquareCenterX = 267.0;

    public static TreasureTagOverlayPlacement ForListingTile()
    {
        return ForListingTile(TileLayout.MaxSize, "treasure-tag");
    }

    public static TreasureTagOverlayPlacement ForListingTile(double tileSize, string? iconKey)
    {
        if (tileSize <= 0)
        {
            return new TreasureTagOverlayPlacement(0, 0);
        }

        var scale = tileSize / LiveTileCanvasSize;
        var size = LiveTileOverlaySize * scale;
        var originX = LiveTileOverlayOriginX(iconKey) * scale;
        var originY = LiveTileOverlayTop * scale;
        return new TreasureTagOverlayPlacement(
            size,
            originY - ((tileSize - size) / 2d),
            originX - ((tileSize - size) / 2d));
    }

    public static TreasureTagOverlayPlacement ForListIcon(double iconSize)
    {
        var scale = iconSize / ListingBaseSize;
        return new TreasureTagOverlayPlacement(
            ListingOverlaySize * scale,
            ListingOverlayTopMargin * scale);
    }

    public static TreasureTagOverlayPlacement ForHero(double heroHeight, string? iconKey = null)
    {
        var scale = heroHeight / UseSensorHeight;
        var size = UseOverlaySize * scale;
        return new TreasureTagOverlayPlacement(
            size,
            (heroHeight - size) / 2d,
            HeroLeftMargin(iconKey, heroHeight));
    }

    public static double LiveTileOverlayOriginX(string? iconKey)
    {
        var squareCenterX = string.Equals(iconKey, "treasure-tag", StringComparison.OrdinalIgnoreCase)
            ? TreasureTagLiveTileSquareCenterX
            : LiveTileCanvasSize / 2d;
        return squareCenterX - (LiveTileOverlaySize / 2d);
    }

    private static double HeroLeftMargin(string? iconKey, double heroHeight)
    {
        if (!string.Equals(iconKey, "treasure-tag", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        var heroWidth = Math.Round(heroHeight * TreasureTagHeroCanvasWidth / TreasureTagHeroCanvasHeight);
        var squareCenterX = TreasureTagHeroSquareCenterX * (heroWidth / TreasureTagHeroCanvasWidth);
        return squareCenterX - (heroWidth / 2d);
    }
}
