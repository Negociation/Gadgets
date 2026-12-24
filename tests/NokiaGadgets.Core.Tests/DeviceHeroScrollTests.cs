using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHeroScrollTests
{
    [Fact]
    public void Overview_at_the_top_keeps_the_hero_visible_and_hides_the_compact_bar()
    {
        var state = DeviceHeroScroll.ForOverview(verticalOffset: 0, fadeDistance: 220, scrollableHeight: 400);

        Assert.Equal(1.0, state.HeroOpacity);
        Assert.Equal(0.0, state.BarOpacity);
        Assert.False(state.BarVisible);
    }

    [Fact]
    public void Overview_scroll_fades_the_hero_and_reveals_the_same_summary_bar()
    {
        var halfway = DeviceHeroScroll.ForOverview(verticalOffset: 110, fadeDistance: 220, scrollableHeight: 400);
        var finished = DeviceHeroScroll.ForOverview(verticalOffset: 220, fadeDistance: 220, scrollableHeight: 400);

        Assert.Equal(0.5, halfway.HeroOpacity);
        Assert.Equal(0.5, halfway.BarOpacity);
        Assert.True(halfway.BarVisible);
        Assert.Equal(0.0, finished.HeroOpacity);
        Assert.Equal(1.0, finished.BarOpacity);
        Assert.True(finished.BarVisible);
    }

    [Fact]
    public void Internal_page_keeps_the_compact_bar_fully_visible()
    {
        var state = DeviceHeroScroll.ForSection();

        Assert.Equal(0.0, state.HeroOpacity);
        Assert.Equal(1.0, state.BarOpacity);
        Assert.True(state.BarVisible);
    }

    [Fact]
    public void Internal_scroll_starts_twenty_pixels_below_the_compact_bar()
    {
        Assert.Equal(20, DeviceHeroScroll.CompactTopGap);
        Assert.Equal(92, DeviceHeroScroll.SectionScrollPaddingTop(72));
    }

    [Fact]
    public void Overview_bottom_padding_stays_at_the_page_margin_and_does_not_grow_with_the_hero()
    {
        Assert.Equal(24, DeviceHeroScroll.OverviewBottomPadding(280));
        Assert.Equal(24, DeviceHeroScroll.OverviewBottomPadding(0));
    }

    [Fact]
    public void Overview_shows_the_compact_bar_when_scroll_reaches_the_bottom()
    {
        var atBottom = DeviceHeroScroll.ForOverview(verticalOffset: 80, fadeDistance: 220, scrollableHeight: 80);

        Assert.True(atBottom.HeroOpacity > 0.0);
        Assert.True(atBottom.HeroOpacity < 1.0);
        Assert.Equal(1.0, atBottom.BarOpacity);
        Assert.True(atBottom.BarVisible);
    }

    [Fact]
    public void Overview_fade_starts_softer_than_a_linear_drop()
    {
        var early = DeviceHeroScroll.ForOverview(verticalOffset: 55, fadeDistance: 220, scrollableHeight: 400);

        Assert.True(early.HeroOpacity > 0.75);
        Assert.True(early.BarOpacity < 0.25);
        Assert.True(early.BarVisible);
    }

    [Fact]
    public void Overview_keeps_the_bar_hidden_when_the_page_did_not_scroll()
    {
        var noScroll = DeviceHeroScroll.ForOverview(verticalOffset: 0, fadeDistance: 220, scrollableHeight: 0);

        Assert.Equal(1.0, noScroll.HeroOpacity);
        Assert.Equal(0.0, noScroll.BarOpacity);
        Assert.False(noScroll.BarVisible);
    }

    [Fact]
    public void Overview_and_internal_bars_use_the_same_desktop_acrylic()
    {
        var overview = DeviceCompactBarChrome.ForOverview();
        var section = DeviceCompactBarChrome.ForSection();

        Assert.True(overview.ShowsBottomShadow);
        Assert.True(overview.UsesDesktopAcrylic);
        Assert.True(section.ShowsBottomShadow);
        Assert.True(section.UsesDesktopAcrylic);
    }

    [Fact]
    public void Visible_overview_bar_pads_the_scroll_content_so_options_clear_the_bar()
    {
        Assert.Equal(56, DeviceHeroScroll.OverviewContentPaddingTop(barVisible: false, barHeight: 88, restingTopPadding: 56));
        Assert.Equal(88, DeviceHeroScroll.OverviewContentPaddingTop(barVisible: true, barHeight: 88, restingTopPadding: 56));
    }
}
