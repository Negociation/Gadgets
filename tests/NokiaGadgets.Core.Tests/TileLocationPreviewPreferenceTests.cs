using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TileLocationPreviewPreferenceTests
{
    [Fact]
    public void Missing_value_keeps_tile_location_preview_on()
    {
        Assert.True(TileLocationPreviewPreference.DefaultEnabled);
        Assert.True(TileLocationPreviewPreference.IsEnabled(null));
    }

    [Fact]
    public void Stored_false_turns_tile_location_preview_off()
    {
        Assert.False(TileLocationPreviewPreference.IsEnabled(false));
        Assert.False(TileLocationPreviewPreference.IsEnabled("false"));
    }

    [Fact]
    public void Stored_true_keeps_tile_location_preview_on()
    {
        Assert.True(TileLocationPreviewPreference.IsEnabled(true));
        Assert.True(TileLocationPreviewPreference.IsEnabled("true"));
    }

    [Fact]
    public void Local_settings_key_is_stable()
    {
        Assert.Equal("TileLocationPreviewEnabled", LocalSettingsConstants.TileLocationPreviewEnabled);
    }
}
