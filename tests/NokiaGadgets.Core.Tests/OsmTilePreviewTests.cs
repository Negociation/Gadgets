using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class OsmTilePreviewTests
{
    [Fact]
    public void Medianeira_preview_uses_openstreetmap_tiles_around_the_saved_point()
    {
        var frame = OsmTilePreview.Build(-25.2957, -54.0853, 640, 180, 15);

        Assert.Equal(15, frame.Zoom);
        Assert.True(frame.Tiles.Count >= 3);
        Assert.All(frame.Tiles, tile =>
        {
            Assert.StartsWith("https://tile.openstreetmap.org/15/", tile.Url);
            Assert.EndsWith(".png", tile.Url);
        });
        Assert.Contains(frame.Tiles, tile => tile.X == 11461 && tile.Y == 18765);
        Assert.InRange(frame.PinLeft, 300, 340);
        Assert.InRange(frame.PinTop, 70, 110);
    }

    [Fact]
    public void Preview_does_not_point_at_mapmap()
    {
        var frame = OsmTilePreview.Build(-25.2957, -54.0853, 640, 180, 15);
        Assert.DoesNotContain(frame.Tiles, tile => tile.Url.Contains("mapmap.ai", StringComparison.OrdinalIgnoreCase));
    }
}
