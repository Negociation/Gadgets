using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ListingLayoutTests
{
    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    [InlineData(500)]
    [InlineData(640)]
    [InlineData(799)]
    public void Desktop_listing_below_800px_uses_the_device_list(double windowWidth)
    {
        Assert.True(ListingLayout.UsesList(windowWidth, isDesktop: true));
        Assert.True(ListingLayout.ShowsOverflowWithoutHover(windowWidth, isDesktop: true));
        Assert.Equal(68, ListingLayout.ListRowHeight);
        Assert.Equal(40, ListingLayout.ListIconSize);
        Assert.Equal(18, ListingLayout.ListBatteryGlyphFontSize);
        Assert.Equal(12, ListingLayout.ListBatteryTextFontSize);
        Assert.Equal(0, ListingLayout.ListPadding);
        Assert.Equal(4, ListingLayout.ListItemTopMargin);
        Assert.Equal(72, ListingLayout.ListItemSlotHeight);
        Assert.Equal(1, ListingLayout.TileTitleMaxLines);
        Assert.Equal(1, ListingLayout.TileDescriptionMaxLines);
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Desktop_listing_from_800px_keeps_the_square_tiles(double windowWidth)
    {
        Assert.False(ListingLayout.UsesList(windowWidth, isDesktop: true));
        Assert.False(ListingLayout.ShowsOverflowWithoutHover(windowWidth, isDesktop: true));
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    public void Non_desktop_listing_below_500px_uses_the_device_list(double windowWidth)
    {
        Assert.True(ListingLayout.UsesList(windowWidth, isDesktop: false));
        Assert.True(ListingLayout.ShowsOverflowWithoutHover(windowWidth, isDesktop: false));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(640)]
    [InlineData(799)]
    [InlineData(800)]
    [InlineData(1200)]
    public void Non_desktop_listing_from_500px_keeps_the_square_tiles(double windowWidth)
    {
        Assert.False(ListingLayout.UsesList(windowWidth, isDesktop: false));
        Assert.False(ListingLayout.ShowsOverflowWithoutHover(windowWidth, isDesktop: false));
    }

    [Fact]
    public void Unknown_window_width_keeps_the_square_tiles()
    {
        Assert.False(ListingLayout.UsesList(0, isDesktop: true));
        Assert.False(ListingLayout.UsesList(0, isDesktop: false));
        Assert.False(ListingLayout.ShowsOverflowWithoutHover(0, isDesktop: true));
        Assert.False(ListingLayout.ShowsOverflowWithoutHover(0, isDesktop: false));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(589)]
    [InlineData(799)]
    public void Desktop_minimal_listing_renders_items_one_below_another(double windowWidth)
    {
        Assert.True(ListingLayout.UsesList(windowWidth, isDesktop: true));
        Assert.True(ListingLayout.RendersItemsOneBelowAnother(windowWidth, isDesktop: true));
        Assert.Equal(1, ListingLayout.ResolveItemColumnCount(windowWidth, isDesktop: true, availableWidth: windowWidth));
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Desktop_wide_listing_keeps_wrapping_tiles(double windowWidth)
    {
        Assert.False(ListingLayout.RendersItemsOneBelowAnother(windowWidth, isDesktop: true));
        Assert.True(ListingLayout.ResolveItemColumnCount(windowWidth, isDesktop: true, availableWidth: windowWidth) > 1);
    }

    [Theory]
    [InlineData(848)]
    [InlineData(920)]
    [InlineData(1200)]
    public void Extended_listing_fits_at_most_four_tiles_per_row(double availableWidth)
    {
        Assert.Equal(4, ListingLayout.MaxTileColumns);
        Assert.Equal(848, ListingLayout.MaxTileContentWidth);
        Assert.Equal(0, ListingLayout.TileContainerMargin);
        Assert.Equal(212, ListingLayout.TileSlotWidth);
        Assert.Equal(4, ListingLayout.ResolveItemColumnCount(1200, isDesktop: true, availableWidth));
    }

    [Fact]
    public void Home_listing_scroll_keeps_at_least_20px_bottom_padding()
    {
        Assert.True(ListingLayout.ScrollBottomPadding >= 20);
        Assert.Equal(0, ListingLayout.ListPadding);
    }
}
