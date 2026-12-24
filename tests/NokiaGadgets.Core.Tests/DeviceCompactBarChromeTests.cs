using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceCompactBarChromeTests
{
    [Fact]
    public void Overview_bar_uses_the_same_desktop_acrylic_as_the_internal_bar()
    {
        Assert.Equal(DeviceCompactBarSurface.DesktopAcrylic, DeviceCompactBarChrome.ForOverview().Surface);
        Assert.Equal(DeviceCompactBarSurface.DesktopAcrylic, DeviceCompactBarChrome.ForSection().Surface);
    }

    [Fact]
    public void Auxiliary_pages_keep_the_compact_bar_bottom_shadow()
    {
        Assert.True(DeviceCompactBarChrome.ForSection().ShowsBottomShadow);
    }
}
