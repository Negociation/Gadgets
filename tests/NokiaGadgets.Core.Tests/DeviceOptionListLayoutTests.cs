using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceOptionListLayoutTests
{
    [Fact]
    public void Option_list_height_follows_content_when_items_grow_on_a_larger_window()
    {
        var openedHeight = DeviceOptionListLayout.ResolveHeight(previousHeight: 360, contentHeight: 360, availableHeight: 360);
        var fullscreenHeight = DeviceOptionListLayout.ResolveHeight(previousHeight: openedHeight, contentHeight: 540, availableHeight: 900);

        Assert.Equal(360, openedHeight);
        Assert.Equal(540, fullscreenHeight);
    }

    [Fact]
    public void Option_list_remeasures_without_the_previous_height_so_items_are_not_clipped()
    {
        Assert.True(double.IsNaN(DeviceOptionListLayout.UnconstrainedMeasureHeight));
        Assert.True(DeviceOptionListLayout.ShouldAssignHeight(currentHeight: 360, contentHeight: 540));
        Assert.False(DeviceOptionListLayout.ShouldAssignHeight(currentHeight: 540, contentHeight: 540.4));
    }

    [Fact]
    public void Option_list_height_uses_only_the_content_and_ignores_extra_window_space()
    {
        var height = DeviceOptionListLayout.ResolveHeight(
            previousHeight: 900,
            contentHeight: 420,
            availableHeight: 900);

        Assert.Equal(420, height);
    }

    [Fact]
    public void Shrinking_the_window_does_not_keep_the_extra_height_from_the_large_screen()
    {
        var height = DeviceOptionListLayout.ResolveHeight(
            previousHeight: 900,
            contentHeight: 480,
            availableHeight: 360);

        Assert.Equal(480, height);
        Assert.Equal(480, DeviceOptionListLayout.ResolveContentHeight(measuredContentHeight: 480, extentHeight: 900));
    }
}
