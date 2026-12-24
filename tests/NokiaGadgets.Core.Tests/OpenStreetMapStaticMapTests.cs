using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class OpenStreetMapStaticMapTests
{
    [Fact]
    public void Preview_url_centers_on_the_point_with_a_marker_and_tight_zoom()
    {
        var url = OpenStreetMapStaticMap.BuildPreviewUrl(-23.5614, -46.6559, 640, 240, 15);

        Assert.StartsWith("https://mapmap.ai/api/static-map?", url);
        Assert.Contains("center=-23.5614%2C-46.6559", url);
        Assert.Contains("zoom=15", url);
        Assert.Contains("size=640x240", url);
        Assert.Contains("markers=-23.5614%2C-46.6559", url);
    }
}
