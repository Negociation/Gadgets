using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TileAppearanceTests
{
    [Fact]
    public void Connected_tile_uses_accent_color()
    {
        var appearance = TileAppearance.For(isAddDevice: false, isConnected: true);

        Assert.Equal(TileTone.Accent, appearance.Tone);
        Assert.Equal(TileForeground.Light, appearance.Foreground);
        Assert.True(appearance.ShowsBatterySlot);
        Assert.Equal(1.0, appearance.IconOpacity);
    }

    [Fact]
    public void Disconnected_tile_uses_settings_gray_and_muted_foreground()
    {
        var appearance = TileAppearance.For(isAddDevice: false, isConnected: false);

        Assert.Equal(TileTone.SettingsGray, appearance.Tone);
        Assert.Equal(TileForeground.Muted, appearance.Foreground);
        Assert.False(appearance.ShowsBatterySlot);
        Assert.Equal(0.4, appearance.IconOpacity);
    }

    [Fact]
    public void Add_device_tile_uses_settings_gray_instead_of_accent()
    {
        var appearance = TileAppearance.For(isAddDevice: true, isConnected: false);

        Assert.Equal(TileTone.SettingsGray, appearance.Tone);
        Assert.Equal(TileForeground.Light, appearance.Foreground);
        Assert.False(appearance.ShowsBatterySlot);
        Assert.Equal(1.0, appearance.IconOpacity);
    }

    [Theory]
    [InlineData(true, 87, true, "87%")]
    [InlineData(true, null, false, "")]
    [InlineData(false, 87, false, "")]
    public void Battery_badge_appears_only_when_connected_and_level_is_known(
        bool isConnected,
        int? batteryPercent,
        bool expectedVisible,
        string expectedText)
    {
        var badge = BatteryBadge.For(isConnected, batteryPercent);

        Assert.Equal(expectedVisible, badge.IsVisible);
        Assert.Equal(expectedText, badge.Text);
    }

    [Theory]
    [InlineData(0, "\uE850")]
    [InlineData(14, "\uE851")]
    [InlineData(50, "\uE855")]
    [InlineData(87, "\uE858")]
    [InlineData(100, "\uE83F")]
    public void Battery_badge_uses_fluent_glyph_for_the_charge_level(int batteryPercent, string expectedGlyph)
    {
        var badge = BatteryBadge.For(isConnected: true, batteryPercent);

        Assert.Equal(expectedGlyph, badge.Glyph);
    }
}
