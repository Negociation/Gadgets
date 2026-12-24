using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class SurfacePaletteTests
{
    [Fact]
    public void Disabled_listing_box_uses_the_333333_surface()
    {
        Assert.Equal("#FF333333", SurfacePalette.DisabledBox);
        Assert.Equal(SurfacePalette.DisabledBox, SurfacePalette.ForListingBox(isAddDevice: false, isConnected: false));
    }

    [Fact]
    public void Detail_boxes_use_the_same_333333_surface()
    {
        Assert.Equal("#FF333333", SurfacePalette.DetailBox);
    }

    [Fact]
    public void Connected_listing_box_keeps_the_accent_surface()
    {
        Assert.Null(SurfacePalette.ForListingBox(isAddDevice: false, isConnected: true));
    }

    [Fact]
    public void Add_device_listing_box_keeps_the_previous_settings_gray()
    {
        Assert.Equal("#E63A3A3A", SurfacePalette.AddDeviceBox);
        Assert.Equal(SurfacePalette.AddDeviceBox, SurfacePalette.ForListingBox(isAddDevice: true, isConnected: false));
    }
}
