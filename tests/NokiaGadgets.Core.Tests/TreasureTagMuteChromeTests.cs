using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagMuteChromeTests
{
    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Valora)]
    public void Treasure_tag_notifications_include_the_mute_toggle(AccessoryKind kind)
    {
        var options = DeviceNotificationCatalog.For(kind);
        var mute = Assert.Single(options, option => option.Id == DeviceNotificationCatalog.MuteOptionId);

        Assert.Equal("Silenciar o alerta de afastamento", mute.Title);
        Assert.Equal(DeviceNotificationControlKind.Toggle, mute.ControlKind);
        Assert.False(mute.IsParentOption);
        Assert.Contains(options, option => option.Id == DeviceNotificationCatalog.MuteOptionId);
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTagMini)]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.WirelessCharger)]
    public void Devices_without_a_proximity_alert_skip_the_mute_toggle(AccessoryKind kind)
    {
        var options = DeviceNotificationCatalog.For(kind);

        Assert.DoesNotContain(options, option => option.Id == DeviceNotificationCatalog.MuteOptionId);
    }

    [Fact]
    public void Mute_chrome_uses_segoe_mdl2_glyphs_for_active_and_silenced()
    {
        Assert.True(TreasureTagMuteChrome.AppliesTo(AccessoryKind.TreasureTag));
        Assert.True(TreasureTagMuteChrome.AppliesTo(AccessoryKind.Valora));
        Assert.False(TreasureTagMuteChrome.AppliesTo(AccessoryKind.TreasureTagMini));
        Assert.False(TreasureTagMuteChrome.AppliesTo(AccessoryKind.Bh121));
        Assert.Equal("\uEA8F", TreasureTagMuteChrome.ActiveGlyph);
        Assert.Equal("\uE7ED", TreasureTagMuteChrome.MutedGlyph);
        Assert.Equal(TreasureTagMuteChrome.ActiveGlyph, TreasureTagMuteChrome.GlyphFor(isMuted: false));
        Assert.Equal(TreasureTagMuteChrome.MutedGlyph, TreasureTagMuteChrome.GlyphFor(isMuted: true));
        Assert.False(TreasureTagMuteChrome.IsMuted("0"));
        Assert.True(TreasureTagMuteChrome.IsMuted("1"));
        Assert.Equal((byte)2, TreasureTagMuteChrome.LinkLossAlertLevel(isMuted: false));
        Assert.Equal((byte)0, TreasureTagMuteChrome.LinkLossAlertLevel(isMuted: true));
    }

    [Fact]
    public void Listing_tile_mute_glyph_is_smaller_than_the_battery_glyph()
    {
        Assert.Equal(14, TreasureTagMuteChrome.ListingMuteFontSize);
        Assert.True(TreasureTagMuteChrome.ListingMuteFontSize < TreasureTagMuteChrome.ListingBatteryFontSize);
        Assert.Equal(TreasureTagMuteChrome.ListingMuteFontSize, TreasureTagMuteChrome.ListingMuteGlyphWidth);
        Assert.Equal(
            TreasureTagMuteChrome.ListingChromeLeft
                + TreasureTagMuteChrome.ListingMuteGlyphWidth
                + 8,
            TreasureTagMuteChrome.ListingBatteryBesideMuteLeft);
    }

    [Fact]
    public void Listing_tile_places_the_battery_beside_the_mute_glyph()
    {
        var layout = TreasureTagMuteChrome.ListingTileLayout(AccessoryKind.TreasureTag, isConnected: true);

        Assert.True(layout.ShowsMute);
        Assert.Equal(TreasureTagMuteChrome.ListingMuteTop, layout.MuteTop);
        Assert.Equal(layout.MuteTop, layout.BatteryTop);
        Assert.True(layout.BatteryLeft > TreasureTagMuteChrome.ListingChromeLeft);

        var headset = TreasureTagMuteChrome.ListingTileLayout(AccessoryKind.Bh121, isConnected: true);
        Assert.False(headset.ShowsMute);
        Assert.Equal(TreasureTagMuteChrome.ListingMuteTop, headset.BatteryTop);
        Assert.Equal(TreasureTagMuteChrome.ListingChromeLeft, headset.BatteryLeft);
    }

    [Fact]
    public void Start_tile_replaces_battery_with_mute_status_and_keeps_battery_underneath()
    {
        var device = ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true, batteryPercent: 81);
        var tile = LiveTileFactory.ForDevice(
            device,
            customName: null,
            connectedLabel: "Conectado",
            disconnectedLabel: "Desconectado",
            reminderKind: TreasureTagReminderIconKind.Default,
            customIconUri: null,
            isMuted: true,
            activeLabel: "Ativo",
            mutedLabel: "Silenciado");

        Assert.Contains("Silenciado", tile.MediumXml);
        Assert.Contains("81%", tile.MediumXml);
        Assert.True(tile.MediumXml.IndexOf("Silenciado", StringComparison.Ordinal) < tile.MediumXml.IndexOf("81%", StringComparison.Ordinal));
        Assert.Contains("Silenciado", tile.WideXml);
        Assert.Contains("81%", tile.LargeXml);
        Assert.DoesNotContain("Ativo", tile.MediumXml);
    }

    [Fact]
    public void Headset_start_tile_keeps_battery_as_the_status_caption()
    {
        var device = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 100);
        var tile = LiveTileFactory.ForDevice(device);

        Assert.Contains("100%", tile.MediumXml);
        Assert.DoesNotContain("Ativo", tile.MediumXml);
        Assert.DoesNotContain("Silenciado", tile.MediumXml);
    }

    [Fact]
    public void Find_section_repeats_play_sound_and_keeps_the_map()
    {
        Assert.True(TreasureTagFindChrome.ShowsPlaySound(AccessoryKind.TreasureTag));
        Assert.True(TreasureTagFindChrome.ShowsPlaySound(AccessoryKind.Valora));
        Assert.False(TreasureTagFindChrome.ShowsPlaySound(AccessoryKind.TreasureTagMini));
        Assert.True(TreasureTagFindChrome.ShowsMap(AccessoryKind.TreasureTag));
        Assert.True(TreasureTagFindChrome.ShowsMap(AccessoryKind.Bh121));
        Assert.Equal("#ED6950", TreasureTagFindChrome.PlaySoundBackgroundHex);
    }

    [Fact]
    public void Listing_list_mode_shows_the_treasure_tag_without_the_reminder_overlay()
    {
        Assert.False(ListingLayout.ShowsReminderOverlay(usesList: true));
        Assert.True(ListingLayout.ShowsReminderOverlay(usesList: false));
        Assert.Equal(
            "ms-appx:///Assets/Devices/List/treasure-tag.png",
            ListingTileIcon.UriForList("treasure-tag", TreasureTagReminderIconKind.Keys));
        Assert.Equal(
            "ms-appx:///Assets/Devices/List/treasure-tag-mini.png",
            ListingTileIcon.UriForList("treasure-tag-mini", TreasureTagReminderIconKind.Keys));
    }

    [Fact]
    public void Compact_bar_shows_the_treasure_tag_icon_without_the_reminder_overlay()
    {
        Assert.True(DeviceCompactBarChrome.ShowsIcon("treasure-tag"));
        Assert.True(DeviceCompactBarChrome.ShowsIcon("treasure-tag-mini"));
        Assert.True(DeviceCompactBarChrome.ShowsIcon("valora"));
        Assert.True(DeviceCompactBarChrome.ShowsIcon("guru"));
        Assert.True(DeviceCompactBarChrome.ShowsIcon("myrsky"));
        Assert.False(DeviceCompactBarChrome.ShowsReminderOverlay("treasure-tag"));
        Assert.False(DeviceCompactBarChrome.ShowsReminderOverlay("treasure-tag-mini"));
        Assert.False(DeviceCompactBarChrome.ShowsReminderOverlay("valora"));
        Assert.False(DeviceCompactBarChrome.ShowsReminderOverlay("guru"));
        Assert.Equal(
            "ms-appx:///Assets/Devices/List/treasure-tag.png",
            ListingTileIcon.UriForCompactBar("treasure-tag"));
    }

    [Fact]
    public void Hero_overlay_sits_on_the_center_of_the_tag()
    {
        var hero = TreasureTagOverlayLayout.ForHero(128);

        Assert.Equal(48d * 128d / 208d, hero.Size);
        Assert.Equal((128d - hero.Size) / 2d, hero.TopMargin);
        Assert.True(hero.TopMargin > 20);
        Assert.True(hero.TopMargin + hero.Size < 128);
    }
}
