using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class FindMapsUriTests
{
    [Fact]
    public void Bing_maps_uri_centers_on_the_last_known_point()
    {
        var uri = FindMapsUri.ToBingMapsUri(-25.2957, -54.0853);

        Assert.StartsWith("bingmaps:?cp=-25.2957~-54.0853", uri);
        Assert.Contains("&lvl=16", uri);
    }

    [Fact]
    public void Bing_maps_uri_can_name_the_last_location()
    {
        var uri = FindMapsUri.ToBingMapsUri(-25.2957, -54.0853, "Rua Amapá, Medianeira");

        Assert.Contains("collection=point.-25.2957_-54.0853_Rua_Amap%C3%A1%2C_Medianeira", uri);
    }
}
