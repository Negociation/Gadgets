using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class SurfacePenPressureCurveTests
{
    [Theory]
    [InlineData(1, "ms-appx:///Assets/Devices/PenPressure/PressureCurve1.png")]
    [InlineData(6, "ms-appx:///Assets/Devices/PenPressure/PressureCurve6.png")]
    [InlineData(12, "ms-appx:///Assets/Devices/PenPressure/PressureCurve12.png")]
    public void Curve_level_maps_to_the_matching_redrawn_asset(int level, string uri)
    {
        Assert.Equal(uri, SurfacePenPressureCurve.UriFor(level));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(6, 6)]
    [InlineData(12, 12)]
    [InlineData(13, 12)]
    public void Curve_level_clamps_to_the_surface_range(int level, int expected)
    {
        Assert.Equal(expected, SurfacePenPressureCurve.Clamp(level));
    }

    [Fact]
    public void Default_curve_matches_the_surface_app()
    {
        Assert.Equal(1, SurfacePenPressureCurve.Minimum);
        Assert.Equal(6, SurfacePenPressureCurve.DefaultLevel);
        Assert.Equal(12, SurfacePenPressureCurve.Maximum);
        Assert.Equal(SurfacePenPressureCurve.UriFor(6), SurfacePenPressureCurve.UriFor(SurfacePenPressureCurve.DefaultLevel));
        Assert.Equal(800, SurfacePenPressureCurve.MaxGraphWidth);
    }
}
