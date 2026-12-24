using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ContentLayoutTests
{
    [Theory]
    [InlineData(1200, 800)]
    [InlineData(800, 800)]
    [InlineData(640, 640)]
    [InlineData(320, 320)]
    public void Overview_content_is_centered_up_to_800px(double availableWidth, double expectedWidth)
    {
        Assert.Equal(expectedWidth, ContentLayout.ResolveWidth(availableWidth));
    }

    [Theory]
    [InlineData(320, false)]
    [InlineData(800, false)]
    [InlineData(801, true)]
    [InlineData(1200, true)]
    public void Wizard_uses_extended_layout_above_800px(double windowWidth, bool expected)
    {
        Assert.Equal(expected, ContentLayout.IsExtended(windowWidth));
    }

    [Theory]
    [InlineData(1200, 176)]
    [InlineData(896, 24)]
    [InlineData(848, 24)]
    [InlineData(600, 24)]
    [InlineData(320, 24)]
    public void Listing_grid_stays_centered_while_scroll_uses_the_full_width(double viewportWidth, double expectedInset)
    {
        Assert.Equal(expectedInset, ContentLayout.ResolveListingInset(viewportWidth));
    }

    [Fact]
    public void Listing_content_width_fits_four_device_tiles()
    {
        Assert.Equal(848, ListingLayout.MaxTileContentWidth);
        Assert.Equal(ListingLayout.MaxTileContentWidth, ContentLayout.ResolveListingWidth(1200));
        Assert.True(ContentLayout.ResolveListingWidth(1200) >= (TileLayout.MaxSize + 12) * 4);
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    public void Compact_shell_drops_the_horizontal_container_padding_below_500px(double windowWidth)
    {
        Assert.Equal(0, ContentLayout.ResolvePageHorizontalPadding(windowWidth));
        Assert.Equal(24, ContentLayout.ResolveScreenHorizontalPadding(windowWidth));
        Assert.Equal(0, ContentLayout.ResolveCenteredContentPadding(windowWidth));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(800)]
    [InlineData(1200)]
    public void Shell_keeps_the_horizontal_container_padding_from_500px(double windowWidth)
    {
        Assert.Equal(24, ContentLayout.ResolvePageHorizontalPadding(windowWidth));
        Assert.Equal(0, ContentLayout.ResolveScreenHorizontalPadding(windowWidth));
        Assert.Equal(48, ContentLayout.ResolveCenteredContentPadding(windowWidth));
    }

    [Fact]
    public void Unknown_window_width_keeps_the_horizontal_container_padding()
    {
        Assert.Equal(24, ContentLayout.ResolvePageHorizontalPadding(0));
        Assert.Equal(0, ContentLayout.ResolveScreenHorizontalPadding(0));
        Assert.Equal(48, ContentLayout.ResolveCenteredContentPadding(0));
    }
}
