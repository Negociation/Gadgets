using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class PairingContentLayoutTests
{
    [Fact]
    public void Pairing_content_keeps_at_least_forty_pixels_above_and_below()
    {
        Assert.Equal(40, PairingContentLayout.MinVerticalMargin);
    }

    [Fact]
    public void Short_pairing_content_is_centered_in_the_page_viewport()
    {
        var placement = PairingContentLayout.Place(viewportHeight: 600, contentHeight: 280);

        Assert.Equal(160, placement.Top);
        Assert.Equal(160, placement.Bottom);
        Assert.True(placement.Top >= PairingContentLayout.MinVerticalMargin);
        Assert.True(placement.Bottom >= PairingContentLayout.MinVerticalMargin);
        Assert.False(placement.RequiresScroll);
    }

    [Fact]
    public void Tall_pairing_content_scrolls_and_still_keeps_the_minimum_margins()
    {
        var placement = PairingContentLayout.Place(viewportHeight: 400, contentHeight: 500);

        Assert.Equal(40, placement.Top);
        Assert.Equal(40, placement.Bottom);
        Assert.True(placement.RequiresScroll);
    }

    [Fact]
    public void Content_that_only_fits_with_the_minimum_margins_stays_centered()
    {
        var placement = PairingContentLayout.Place(viewportHeight: 400, contentHeight: 320);

        Assert.Equal(40, placement.Top);
        Assert.Equal(40, placement.Bottom);
        Assert.False(placement.RequiresScroll);
    }
}
