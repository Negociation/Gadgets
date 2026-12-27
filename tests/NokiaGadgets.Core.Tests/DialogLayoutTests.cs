using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DialogLayoutTests
{
    [Fact]
    public void Desktop_dialogs_keep_the_default_content_dialog_width_range()
    {
        Assert.Equal(320, DialogLayout.ResolveMinWidth(1200, isDesktop: true));
        Assert.Equal(548, DialogLayout.ResolveMaxWidth(1200, isDesktop: true));
        Assert.Equal(320, DialogLayout.ResolveMinWidth(360, isDesktop: true));
        Assert.Equal(548, DialogLayout.ResolveMaxWidth(360, isDesktop: true));
    }

    [Theory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(480)]
    public void Mobile_dialogs_stay_inside_the_visible_width(double hostWidth)
    {
        var minWidth = DialogLayout.ResolveMinWidth(hostWidth, isDesktop: false);
        var maxWidth = DialogLayout.ResolveMaxWidth(hostWidth, isDesktop: false);

        Assert.True(maxWidth <= hostWidth - DialogLayout.MobileHorizontalInset);
        Assert.True(minWidth <= maxWidth);
        Assert.True(maxWidth <= DialogLayout.MobilePreferredMaxWidth);
        Assert.True(minWidth >= DialogLayout.MobileMinWidth || maxWidth < DialogLayout.MobileMinWidth);
    }

    [Fact]
    public void Narrow_phone_dialog_does_not_keep_the_desktop_minimum_that_pushes_it_off_center()
    {
        Assert.Equal(280, DialogLayout.ResolveMinWidth(320, isDesktop: false));
        Assert.Equal(296, DialogLayout.ResolveMaxWidth(320, isDesktop: false));
    }

    [Fact]
    public void Unknown_mobile_width_uses_the_preferred_mobile_cap()
    {
        Assert.Equal(DialogLayout.MobileMinWidth, DialogLayout.ResolveMinWidth(0, isDesktop: false));
        Assert.Equal(DialogLayout.MobilePreferredMaxWidth, DialogLayout.ResolveMaxWidth(0, isDesktop: false));
    }
}
