using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class SettingsLayoutTests
{
    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    public void Settings_below_the_desktop_minimum_width_hide_toggle_labels_and_stack_the_combo_box(double windowWidth)
    {
        Assert.True(SettingsLayout.HidesToggleLabels(windowWidth));
        Assert.True(SettingsLayout.StacksChoiceBelowCopy(windowWidth));
        Assert.True(SettingsLayout.StacksControlBelowCopy(windowWidth));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(800)]
    [InlineData(1200)]
    public void Settings_from_the_desktop_minimum_width_keep_toggle_labels_and_inline_combo_box(double windowWidth)
    {
        Assert.False(SettingsLayout.HidesToggleLabels(windowWidth));
        Assert.False(SettingsLayout.StacksChoiceBelowCopy(windowWidth));
        Assert.False(SettingsLayout.StacksControlBelowCopy(windowWidth));
    }

    [Fact]
    public void Unknown_settings_width_keeps_the_desktop_toggle_and_combo_layout()
    {
        Assert.False(SettingsLayout.HidesToggleLabels(0));
        Assert.False(SettingsLayout.StacksChoiceBelowCopy(0));
        Assert.False(SettingsLayout.StacksControlBelowCopy(0));
    }
}
