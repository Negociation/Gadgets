using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TileLayoutTests
{
    [Fact]
    public void Device_tiles_use_three_pixel_corner_radius_and_max_size()
    {
        Assert.Equal(3, TileLayout.CornerRadius);
        Assert.Equal(200, TileLayout.MaxSize);
        Assert.Equal(200, TileLayout.ResolveSize(320));
        Assert.Equal(160, TileLayout.ResolveSize(160));
    }
}
