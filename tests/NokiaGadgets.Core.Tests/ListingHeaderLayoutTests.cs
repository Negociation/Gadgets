using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ListingHeaderLayoutTests
{
    [Fact]
    public void Home_header_speaks_to_nokia_and_microsoft_gadgets_in_one_place()
    {
        Assert.Equal(
            "Todos os seus dispositivos Nokia e Microsoft em um só lugar",
            ListingHeaderLayout.HeroTitle);
        Assert.Equal(
            "Fones, carregadores e acessórios reunidos neste aplicativo, com conexão, bateria e uso de cada gadget.",
            ListingHeaderLayout.HeroDescription);
        Assert.Equal("Seus Dispositivos", ListingHeaderLayout.SectionTitle);
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    public void Compact_home_header_keeps_a_short_full_bleed_band(double windowWidth)
    {
        Assert.Equal(208, ListingHeaderLayout.ResolveHeight(windowWidth));
        Assert.Equal(20, ListingHeaderLayout.ResolveTitleSize(windowWidth));
        Assert.Equal(12, ListingHeaderLayout.ResolveDescriptionSize(windowWidth));
        Assert.True(ListingHeaderLayout.CentersCopy(windowWidth));
        Assert.Equal(24, ListingHeaderLayout.ResolveCopyPadding(windowWidth));
        Assert.Equal(Math.Max(160, windowWidth - 48), ListingHeaderLayout.ResolveCopyMaxWidth(windowWidth));
        Assert.Equal(16, ListingHeaderLayout.ResolveSectionTopMargin(windowWidth));
        var compactScrim = ListingHeaderLayout.ResolveScrim(windowWidth, windowWidth);
        Assert.True(compactScrim.EndAlpha >= 0xB0);
        Assert.True(compactScrim.HoldOffset >= 0.6);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(800)]
    public void Header_up_to_800px_keeps_the_current_gap_before_seus_dispositivos(double windowWidth)
    {
        Assert.Equal(280, ListingHeaderLayout.ResolveHeight(windowWidth));
        Assert.Equal(32, ListingHeaderLayout.ResolveTitleSize(windowWidth));
        Assert.Equal(14, ListingHeaderLayout.ResolveDescriptionSize(windowWidth));
        Assert.False(ListingHeaderLayout.CentersCopy(windowWidth));
        Assert.Equal(40, ListingHeaderLayout.ResolveCopyPadding(windowWidth));
        Assert.Equal(windowWidth == 500 ? 350 : 500, ListingHeaderLayout.ResolveCopyMaxWidth(windowWidth, windowWidth));
        Assert.Equal(16, ListingHeaderLayout.ResolveSectionTopMargin(windowWidth));
        var narrowScrim = ListingHeaderLayout.ResolveScrim(windowWidth, windowWidth);
        Assert.True(narrowScrim.HoldOffset >= 0.55);
        Assert.True(narrowScrim.EndAlpha >= 0x28);
    }

    [Fact]
    public void Header_just_above_800px_opens_a_larger_gap_and_keeps_copy_on_the_dark_side()
    {
        Assert.Equal(280, ListingHeaderLayout.ResolveHeight(801));
        Assert.Equal(32, ListingHeaderLayout.ResolveTitleSize(801));
        Assert.Equal(14, ListingHeaderLayout.ResolveDescriptionSize(801));
        Assert.False(ListingHeaderLayout.CentersCopy(801));
        Assert.Equal(40, ListingHeaderLayout.ResolveCopyPadding(801));
        Assert.Equal(500.5, ListingHeaderLayout.ResolveCopyMaxWidth(801, 801));
        Assert.Equal(32, ListingHeaderLayout.ResolveSectionTopMargin(801));
        var scrim = ListingHeaderLayout.ResolveScrim(801, 801);
        Assert.True(scrim.HoldOffset >= 0.55);
        Assert.True(scrim.EndAlpha >= 0x28);
    }

    [Fact]
    public void Wide_header_keeps_the_full_copy_width_and_fades_the_scrim_on_the_right()
    {
        Assert.Equal(280, ListingHeaderLayout.ResolveHeight(1200));
        Assert.Equal(32, ListingHeaderLayout.ResolveTitleSize(1200));
        Assert.Equal(14, ListingHeaderLayout.ResolveDescriptionSize(1200));
        Assert.False(ListingHeaderLayout.CentersCopy(1200));
        Assert.Equal(40, ListingHeaderLayout.ResolveCopyPadding(1200));
        Assert.Equal(540, ListingHeaderLayout.ResolveCopyMaxWidth(1200, 1200));
        Assert.Equal(32, ListingHeaderLayout.ResolveSectionTopMargin(1200));
        var wideScrim = ListingHeaderLayout.ResolveScrim(1200, 1200);
        Assert.Equal(0, wideScrim.EndAlpha);
        Assert.True(wideScrim.HoldOffset <= 0.45);
    }

    [Fact]
    public void Narrow_header_keeps_copy_inside_the_dark_side_of_the_photo()
    {
        Assert.Equal(420, ListingHeaderLayout.ResolveCopyMaxWidth(640, 640));
        var scrim = ListingHeaderLayout.ResolveScrim(640, 640);
        Assert.True(scrim.HoldAlpha >= 0xD0);
        Assert.True(scrim.EndAlpha >= 0x28);
    }
}
