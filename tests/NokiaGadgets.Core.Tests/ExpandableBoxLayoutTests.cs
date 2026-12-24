using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ExpandableBoxLayoutTests
{
    [Fact]
    public void Expanded_box_shows_an_edge_to_edge_separator_in_the_screen_background_color()
    {
        Assert.True(ExpandableBoxLayout.ShowsHeaderSeparator(isExpanded: true));
        Assert.Equal(1, ExpandableBoxLayout.SeparatorThickness);
        Assert.Equal(0, ExpandableBoxLayout.SeparatorHorizontalInset);
        Assert.Equal(ExpandableBoxSeparatorSurface.ScreenBackground, ExpandableBoxLayout.SeparatorSurface);
    }

    [Fact]
    public void Collapsed_box_hides_the_header_separator()
    {
        Assert.False(ExpandableBoxLayout.ShowsHeaderSeparator(isExpanded: false));
    }
}
