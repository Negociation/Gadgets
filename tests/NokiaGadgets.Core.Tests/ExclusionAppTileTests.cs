using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ExclusionAppTileTests
{
    [Fact]
    public void Exclusion_app_icon_uses_a_square_wp8_accent_tile()
    {
        Assert.Equal(40, ExclusionAppTile.Size);
        Assert.Equal(ExclusionAppTile.Size, ExclusionAppTile.IconSize);
        Assert.True(ExclusionAppTile.FillsSquare);
        Assert.True(ExclusionAppTile.LogoRequestSize >= ExclusionAppTile.Size);
        Assert.Equal(0, ExclusionAppTile.CornerRadius);
        Assert.True(ExclusionAppTile.UsesAccent);
    }
}
