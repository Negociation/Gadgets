using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHeroLayoutTests
{
    [Theory]
    [InlineData(320)]
    [InlineData(500)]
    public void Hero_icon_keeps_the_current_size_up_to_500px(double windowWidth)
    {
        Assert.Equal(128, DeviceHeroLayout.ResolveIconSize(windowWidth));
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1200)]
    public void Hero_icon_grows_a_little_from_800px(double windowWidth)
    {
        Assert.Equal(152, DeviceHeroLayout.ResolveIconSize(windowWidth));
    }

    [Fact]
    public void Hero_icon_stays_at_the_current_size_between_500_and_800()
    {
        Assert.Equal(128, DeviceHeroLayout.ResolveIconSize(640));
    }

    [Fact]
    public void Gadget_page_keeps_forty_extra_pixels_above_the_hero_icon()
    {
        Assert.Equal(56, DeviceHeroLayout.PageTopPadding);
    }

    [Fact]
    public void Compact_bar_sits_on_the_page_top_under_the_title_bar()
    {
        Assert.Equal(0, DeviceHeroLayout.CompactBarTopOffset);
        Assert.Equal(56, DeviceHeroLayout.PageTopPadding);
    }

    [Fact]
    public void Gadget_options_keep_forty_pixels_below_the_general_description()
    {
        Assert.Equal(40, DeviceHeroLayout.OptionsTopMargin);
    }

    [Theory]
    [InlineData(460, 144)]
    [InlineData(960, 168)]
    public void W820bt_hero_is_a_little_larger_than_the_standard_square(double windowWidth, double expectedSize)
    {
        var size = DeviceHeroLayout.ResolveHeroSize("w820bt", windowWidth);
        var standard = DeviceHeroLayout.ResolveHeroSize("guru", windowWidth);

        Assert.Equal(expectedSize, size.Width);
        Assert.Equal(expectedSize, size.Height);
        Assert.True(size.Width > standard.Width);
    }

    [Fact]
    public void Bh121_hero_keeps_the_square_visualization_size()
    {
        var size = DeviceHeroLayout.ResolveHeroSize("guru", 960);

        Assert.Equal(152, size.Width);
        Assert.Equal(152, size.Height);
    }

    [Fact]
    public void Treasure_tag_hero_keeps_the_native_portrait_aspect()
    {
        var tag = DeviceHeroLayout.ResolveHeroSize("treasure-tag", 960);

        Assert.Equal(152, tag.Height);
        Assert.Equal(Math.Round(152d * 253d / 300d), tag.Width);
        Assert.True(tag.Width < tag.Height);
    }

    [Fact]
    public void Dt910_hero_uses_the_same_square_as_the_bh121_photo()
    {
        var bh121 = DeviceHeroLayout.ResolveHeroSize("guru", 960);
        var dt910 = DeviceHeroLayout.ResolveHeroSize("dt910", 960);

        Assert.Equal(bh121.Width, dt910.Width);
        Assert.Equal(bh121.Height, dt910.Height);
    }

    [Theory]
    [InlineData(460)]
    [InlineData(960)]
    public void Dt903_hero_is_wide_enough_to_read_beside_the_bh121_photo(double windowWidth)
    {
        var bh121 = DeviceHeroLayout.ResolveHeroSize("guru", windowWidth);
        var charger = DeviceHeroLayout.ResolveHeroSize("myrsky", windowWidth);

        Assert.True(charger.Width > bh121.Width);
        Assert.True(charger.Height >= 68);
        Assert.True(charger.Width <= windowWidth - 48);
        Assert.True(charger.Width <= 280);
    }

    [Theory]
    [InlineData("generic-audio")]
    [InlineData("generic-audio-mic")]
    [InlineData("generic-audio-bt")]
    [InlineData("generic-audio-bt-mic")]
    public void Generic_audio_hero_keeps_native_wide_art_and_reads_larger_than_the_square(string iconKey)
    {
        var generic = DeviceHeroLayout.ResolveHeroSize(iconKey, 960);
        var standard = DeviceHeroLayout.ResolveHeroSize("guru", 960);

        Assert.Equal(Math.Round(generic.Height * 1080d / 468d), generic.Width);
        Assert.True(generic.Width > standard.Width);
        Assert.True(generic.Height >= 180);
        Assert.True(generic.Width <= 960 - 48);
    }

    [Fact]
    public void Generic_audio_hero_stays_inside_a_narrow_window()
    {
        var size = DeviceHeroLayout.ResolveHeroSize("generic-audio", 320);

        Assert.True(size.Width <= 320 - 48);
        Assert.Equal(Math.Round(size.Width * 468d / 1080d), size.Height);
        Assert.True(size.Width > DeviceHeroLayout.CurrentIconSize);
    }

    [Theory]
    [InlineData("generic-bluetooth", 460, 200)]
    [InlineData("generic-bluetooth", 960, 232)]
    [InlineData("slim-pen-2", 460, 200)]
    [InlineData("slim-pen-2", 960, 232)]
    [InlineData("slim-pen", 460, 200)]
    [InlineData("slim-pen", 960, 232)]
    public void Generic_bluetooth_hero_is_large_enough_for_the_padded_glyph(
        string iconKey,
        double windowWidth,
        double expectedSize)
    {
        var generic = DeviceHeroLayout.ResolveHeroSize(iconKey, windowWidth);
        var standard = DeviceHeroLayout.ResolveHeroSize("guru", windowWidth);

        Assert.Equal(expectedSize, generic.Width);
        Assert.Equal(expectedSize, generic.Height);
        Assert.True(generic.Height > standard.Height);
    }

    [Theory]
    [InlineData(460)]
    [InlineData(960)]
    public void Xbox_hero_uses_the_same_square_as_the_bh121_photo(double windowWidth)
    {
        var xbox = DeviceHeroLayout.ResolveHeroSize("xbox-bt", windowWidth);
        var bh121 = DeviceHeroLayout.ResolveHeroSize("guru", windowWidth);
        var generic = DeviceHeroLayout.ResolveHeroSize("generic-bluetooth", windowWidth);

        Assert.Equal(bh121.Width, xbox.Width);
        Assert.Equal(bh121.Height, xbox.Height);
        Assert.True(xbox.Height < generic.Height);
    }

    [Fact]
    public void Hero_art_that_falls_back_to_generic_bluetooth_uses_the_larger_square()
    {
        var fallback = DeviceHeroLayout.ResolveHeroSize("unknown-gadget", 960);
        var generic = DeviceHeroLayout.ResolveHeroSize("generic-bluetooth", 960);

        Assert.Equal(generic.Width, fallback.Width);
        Assert.Equal(generic.Height, fallback.Height);
    }
}
