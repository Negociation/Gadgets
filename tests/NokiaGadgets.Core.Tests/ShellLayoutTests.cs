using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ShellLayoutTests
{
    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    public void Navigation_pane_hides_completely_below_the_desktop_minimum_width(double windowWidth)
    {
        Assert.False(ShellLayout.IsPaneOpen(windowWidth));
        Assert.False(ShellLayout.UsesCompactPane(windowWidth));
        Assert.True(ShellLayout.UsesMinimalPane(windowWidth));
        Assert.True(ShellLayout.UsesOverlayPane(windowWidth));
        Assert.True(ShellLayout.ShowsTitleBarMenuButton(windowWidth));
        Assert.False(ShellLayout.ShowsTitleBarLogo(windowWidth));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(640)]
    [InlineData(799)]
    public void Navigation_pane_uses_compact_overlay_from_500px_until_800px(double windowWidth)
    {
        Assert.False(ShellLayout.IsPaneOpen(windowWidth));
        Assert.True(ShellLayout.UsesCompactPane(windowWidth));
        Assert.False(ShellLayout.UsesMinimalPane(windowWidth));
        Assert.True(ShellLayout.UsesOverlayPane(windowWidth));
        Assert.False(ShellLayout.ShowsTitleBarMenuButton(windowWidth));
        Assert.True(ShellLayout.ShowsTitleBarLogo(windowWidth));
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Navigation_pane_stays_open_from_800px(double windowWidth)
    {
        Assert.True(ShellLayout.IsPaneOpen(windowWidth));
        Assert.False(ShellLayout.UsesCompactPane(windowWidth));
        Assert.False(ShellLayout.UsesMinimalPane(windowWidth));
        Assert.False(ShellLayout.UsesOverlayPane(windowWidth));
        Assert.False(ShellLayout.ShowsTitleBarMenuButton(windowWidth));
        Assert.True(ShellLayout.ShowsTitleBarLogo(windowWidth));
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    [InlineData(500)]
    [InlineData(799)]
    public void Shell_below_800px_moves_gadget_search_into_the_navigation_pane(double windowWidth)
    {
        Assert.False(ShellLayout.ShowsTitleBarSearch(windowWidth));
        Assert.True(ShellLayout.ShowsPaneSearch(windowWidth));
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Wide_shell_keeps_gadget_search_in_the_title_bar(double windowWidth)
    {
        Assert.True(ShellLayout.ShowsTitleBarSearch(windowWidth));
        Assert.False(ShellLayout.ShowsPaneSearch(windowWidth));
    }

    [Fact]
    public void Unknown_window_width_keeps_gadget_search_in_the_title_bar()
    {
        Assert.True(ShellLayout.ShowsTitleBarSearch(0));
        Assert.False(ShellLayout.ShowsPaneSearch(0));
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    [InlineData(500)]
    public void Closed_minimal_pane_keeps_search_available_from_the_title_bar(double windowWidth)
    {
        Assert.False(ShellLayout.ShowsPaneSearchIcon(windowWidth, isPaneOpen: false));
        Assert.True(ShellLayout.ShowsTitleBarSearchIcon(windowWidth, isPaneOpen: false));
        Assert.True(ShellLayout.ShowsSearchIcon(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen: false));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(640)]
    public void Closed_compact_pane_below_800px_keeps_search_available_from_the_sidebar(double windowWidth)
    {
        Assert.True(ShellLayout.ShowsPaneSearchIcon(windowWidth, isPaneOpen: false));
        Assert.True(ShellLayout.ShowsSearchIcon(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsTitleBarSearchIcon(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen: false));
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Closed_navigation_pane_from_800px_does_not_show_the_search_icon(double windowWidth)
    {
        Assert.False(ShellLayout.ShowsPaneSearchIcon(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsSearchIcon(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsTitleBarSearchIcon(windowWidth, isPaneOpen: false));
        Assert.True(ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen: false));
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    [InlineData(500)]
    [InlineData(799)]
    public void Open_pane_below_800px_keeps_gadget_search_inside_the_sidebar(double windowWidth)
    {
        Assert.False(ShellLayout.ShowsPaneSearchIcon(windowWidth, isPaneOpen: true));
        Assert.False(ShellLayout.ShowsTitleBarSearchIcon(windowWidth, isPaneOpen: true));
        Assert.False(ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen: true));
        Assert.True(ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen: true));
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Open_pane_from_800px_keeps_the_search_box_in_the_title_bar(double windowWidth)
    {
        Assert.False(ShellLayout.ShowsPaneSearchIcon(windowWidth, isPaneOpen: true));
        Assert.False(ShellLayout.ShowsTitleBarSearchIcon(windowWidth, isPaneOpen: true));
        Assert.True(ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen: true));
        Assert.False(ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen: true));
    }

    [Fact]
    public void Open_navigation_pane_is_280_pixels_wide()
    {
        Assert.Equal(280, ShellLayout.OpenPaneLength);
    }

    [Fact]
    public void Desktop_window_keeps_a_minimum_width_of_500px()
    {
        Assert.Equal(500, ShellLayout.MinWindowWidth);
        Assert.Equal(320, ShellLayout.MinWindowHeight);
    }

    [Fact]
    public void Unknown_window_width_does_not_replace_the_search_box_with_an_icon()
    {
        Assert.False(ShellLayout.ShowsPaneSearchIcon(0, isPaneOpen: false));
        Assert.False(ShellLayout.ShowsTitleBarSearchIcon(0, isPaneOpen: false));
        Assert.True(ShellLayout.ShowsTitleBarSearchBox(0, isPaneOpen: true));
    }

    [Fact]
    public void Settings_item_stays_in_the_navigation_pane_footer()
    {
        Assert.True(ShellLayout.PlacesSettingsInPaneFooter);
    }

    [Fact]
    public void Mobile_content_uses_a_twenty_pixel_negative_top_margin()
    {
        Assert.Equal(-20, ShellLayout.MobileContentTopMargin);
    }
}
