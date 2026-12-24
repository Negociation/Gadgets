using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceListingDetailsLayoutTests
{
    [Theory]
    [InlineData("generic-audio")]
    [InlineData("generic-audio-mic")]
    [InlineData("generic-audio-bt")]
    [InlineData("generic-audio-bt-mic")]
    [InlineData("generic-bluetooth")]
    [InlineData("slim-pen-2")]
    [InlineData("slim-pen")]
    public void Generic_listing_details_icon_uses_the_square_list_glyph_at_a_larger_size(string iconKey)
    {
        var mapped = DeviceListingDetailsLayout.Resolve("dt910");
        var generic = DeviceListingDetailsLayout.Resolve(iconKey);

        Assert.Equal(ListingTileIcon.UriForList(iconKey), generic.Uri);
        Assert.True(generic.Width >= 96);
        Assert.Equal(generic.Width, generic.Height);
        Assert.True(generic.Height > mapped.Height);
    }

    [Fact]
    public void Mapped_listing_details_icon_keeps_the_hero_art()
    {
        var size = DeviceListingDetailsLayout.Resolve("dt910");

        Assert.Equal(ListingTileIcon.UriForHero("dt910"), size.Uri);
        Assert.Equal(72, size.Width);
        Assert.Equal(72, size.Height);
    }

    [Fact]
    public void Xbox_listing_details_icon_uses_the_same_mapped_hero_size_as_bh121()
    {
        var xbox = DeviceListingDetailsLayout.Resolve("xbox-bt");
        var bh121 = DeviceListingDetailsLayout.Resolve("guru");

        Assert.Equal(ListingTileIcon.UriForHero("xbox-bt"), xbox.Uri);
        Assert.Equal(bh121.Width, xbox.Width);
        Assert.Equal(bh121.Height, xbox.Height);
        Assert.Equal(72, xbox.Width);
    }
}
