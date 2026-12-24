using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagOverlayLayoutTests
{
    // Devices/treasure-tag.png is 253x300; the white square face sits left of the
    // canvas because the strap occupies the top-right. Measured body: x 18..182.
    private const double HeroCanvasWidth = 253;
    private const double HeroSquareCenterX = 100.0;

    [Fact]
    public void Treasure_tag_hero_overlay_centers_on_the_square_face()
    {
        var heroSize = DeviceHeroLayout.ResolveHeroSize("treasure-tag", 960);
        var overlay = TreasureTagOverlayLayout.ForHero(heroSize.Height, "treasure-tag");

        var overlayCenterX = (heroSize.Width / 2d) + overlay.LeftMargin;
        var squareCenterX = HeroSquareCenterX * (heroSize.Width / HeroCanvasWidth);

        Assert.Equal(squareCenterX, overlayCenterX, 3);
        Assert.True(overlay.LeftMargin < 0);
        Assert.Equal(48d * heroSize.Height / 208d, overlay.Size, 3);
        Assert.Equal((heroSize.Height - overlay.Size) / 2d, overlay.TopMargin, 3);
    }

    [Theory]
    [InlineData("treasure-tag-mini")]
    [InlineData("valora")]
    public void Other_tag_heroes_keep_the_overlay_on_the_canvas_center(string iconKey)
    {
        var heroSize = DeviceHeroLayout.ResolveHeroSize(iconKey, 960);
        var overlay = TreasureTagOverlayLayout.ForHero(heroSize.Height, iconKey);

        Assert.Equal(0, overlay.LeftMargin);
    }

    [Fact]
    public void Treasure_tag_live_tile_overlay_centers_on_the_square_face()
    {
        const double canvasWidth = 536;
        // Tiles/treasure-tag.png square face: x 185..349 on the 536 canvas.
        const double squareCenterX = 267.0;
        var originX = TreasureTagOverlayLayout.LiveTileOverlayOriginX("treasure-tag");

        Assert.Equal(squareCenterX, originX + (TreasureTagOverlayLayout.LiveTileOverlaySize / 2d), 3);
        Assert.NotEqual((canvasWidth - TreasureTagOverlayLayout.LiveTileOverlaySize) / 2d, originX);
    }

    [Fact]
    public void Treasure_tag_listing_tile_uses_the_start_tile_glyph_and_centers_the_overlay_on_the_square()
    {
        const double tileSize = TileLayout.MaxSize;
        var overlay = TreasureTagOverlayLayout.ForListingTile(tileSize, "treasure-tag");
        var scale = tileSize / TreasureTagOverlayLayout.LiveTileCanvasSize;
        var overlayCenterX = (tileSize / 2d) + overlay.LeftMargin;
        var overlayCenterY = (tileSize / 2d) + overlay.TopMargin;
        const double measuredSquareCenterX = 267.0;
        var squareCenterX = measuredSquareCenterX * scale;
        var squareCenterY = (TreasureTagOverlayLayout.LiveTileOverlayTop
            + (TreasureTagOverlayLayout.LiveTileOverlaySize / 2d)) * scale;
        var previousCenterX = 276.5 * scale;

        Assert.Equal(
            "ms-appx:///Assets/Devices/Tiles/treasure-tag.png",
            ListingTileIcon.UriFor("treasure-tag"));
        Assert.Equal(squareCenterX, overlayCenterX, 3);
        Assert.Equal(squareCenterY, overlayCenterY, 3);
        Assert.True(overlayCenterX < previousCenterX);
    }
}
