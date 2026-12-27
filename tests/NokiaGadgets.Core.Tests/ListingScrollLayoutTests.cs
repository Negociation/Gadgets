using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ListingScrollLayoutTests
{
    [Theory]
    [InlineData(320, 320)]
    [InlineData(360, 640)]
    [InlineData(400, 800)]
    public void Short_home_height_scrolls_the_header_together_with_the_listing(double contentHeight, double windowWidth)
    {
        Assert.True(ListingLayout.ChainsHeaderWithListing(contentHeight, windowWidth));
    }

    [Theory]
    [InlineData(720, 500)]
    [InlineData(800, 800)]
    [InlineData(900, 1200)]
    public void Tall_home_height_keeps_the_header_fixed_while_the_listing_scrolls(double contentHeight, double windowWidth)
    {
        Assert.False(ListingLayout.ChainsHeaderWithListing(contentHeight, windowWidth));
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(720, 480)]
    [InlineData(800, 499)]
    public void Minimal_width_always_scrolls_the_header_together_with_the_listing(double contentHeight, double windowWidth)
    {
        Assert.True(ListingLayout.ChainsHeaderWithListing(contentHeight, windowWidth));
    }

    [Fact]
    public void Unknown_home_height_keeps_the_header_fixed_outside_minimal_width()
    {
        Assert.False(ListingLayout.ChainsHeaderWithListing(0, 640));
    }

    [Fact]
    public void Unknown_home_height_still_scrolls_the_whole_page_in_minimal_width()
    {
        Assert.True(ListingLayout.ChainsHeaderWithListing(0, 360));
    }
}
