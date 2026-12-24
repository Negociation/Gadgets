using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagCustomizeChromeTests
{
    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.TreasureTagMini)]
    [InlineData(AccessoryKind.Valora)]
    public void Treasure_tag_customize_uses_the_wizard_icon_grid(AccessoryKind kind)
    {
        Assert.True(TreasureTagCustomizeChrome.ShowsIconGrid(kind));
        Assert.False(TreasureTagCustomizeChrome.ShowsIconGrid(AccessoryKind.Bh121));
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Valora)]
    public void Treasure_tag_customize_shows_the_orange_button_hint_above_the_first_option(AccessoryKind kind)
    {
        Assert.True(TreasureTagCustomizeChrome.ShowsButtonHint(kind));
        Assert.Equal("#ED6950", TreasureTagCustomizeChrome.AccentHex);
        Assert.False(TreasureTagCustomizeChrome.ShowsButtonHint(AccessoryKind.TreasureTagMini));
        Assert.False(TreasureTagCustomizeChrome.ShowsButtonHint(AccessoryKind.Bh121));
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Valora)]
    public void Treasure_tag_overview_places_play_sound_immediately_below_use(AccessoryKind kind)
    {
        var options = DeviceOptionCatalog.For(kind);

        Assert.Equal("usar", options[0].Id);
        Assert.Equal("play-sound", options[1].Id);
        Assert.Equal(DeviceOptionActionKind.InlinePlayAlert, options[1].ActionKind);
        Assert.Equal("fixar", options[2].Id);
        Assert.False(options[1].ShowsChevron);
    }

    [Fact]
    public void Treasure_tag_mini_overview_keeps_use_then_pin_without_play_sound()
    {
        var options = DeviceOptionCatalog.For(AccessoryKind.TreasureTagMini);

        Assert.Equal(new[] { "usar", "fixar", "encontrar", "personalizar" }, options.Select(option => option.Id));
        Assert.False(TreasureTagCustomizeChrome.ShowsPlaySound(AccessoryKind.TreasureTagMini));
    }

    [Fact]
    public void Play_sound_button_uses_the_treasure_tag_default_orange()
    {
        Assert.Equal("#ED6950", TreasureTagCustomizeChrome.PlaySoundBackgroundHex);
        Assert.Equal(TreasureTagCustomizeChrome.AccentHex, TreasureTagCustomizeChrome.PlaySoundBackgroundHex);
    }

    [Fact]
    public void Reminder_overlay_uses_the_original_device_hub_glyphs()
    {
        Assert.Equal(
            "ms-appx:///Assets/TreasureTag/List/Ic_TreasureTagDefault.png",
            TreasureTagComposedIcon.OverlayUri(TreasureTagReminderIconKind.Default));
        Assert.Equal(
            "ms-appx:///Assets/TreasureTag/Picker/Ic_UseFindConfigure_TreasureTag_Keys.png",
            TreasureTagComposedIcon.OverlayUri(TreasureTagReminderIconKind.Keys));
        Assert.Equal(
            "ms-appx:///Assets/TreasureTag/Picker/Ic_UseFindConfigure_TreasureTag_Heart.png",
            TreasureTagComposedIcon.OverlayUri(TreasureTagReminderIconKind.Heart));
        Assert.Equal(
            "ms-appx:///Assets/TreasureTag/List/Ic_TreasureTagDefault.png",
            TreasureTagComposedIcon.OverlayUri(TreasureTagReminderIconKind.Custom));
        Assert.Equal(
            "ms-appdata:///local/TreasureTagIcons/AAAAAAAAAA01.png",
            TreasureTagComposedIcon.OverlayUri(
                TreasureTagReminderIconKind.Custom,
                TreasureTagComposedIcon.CustomUri("AA:AA:AA:AA:AA:01")));
    }

    [Fact]
    public void Custom_reminder_photo_stays_an_overlay_file()
    {
        Assert.Equal(
            "ms-appdata:///local/TreasureTagIcons/AAAAAAAAAA01.png",
            TreasureTagComposedIcon.CustomUri("AA:AA:AA:AA:AA:01"));
        Assert.Equal(
            "TreasureTagIcons/AAAAAAAAAA01.png",
            TreasureTagComposedIcon.CustomRelativePath("AA:AA:AA:AA:AA:01"));
        Assert.Equal(
            "ms-appdata:///local/TreasureTagTiles/AAAAAAAAAA01.png",
            TreasureTagComposedIcon.LiveTileUri("AA:AA:AA:AA:AA:01"));
        Assert.Equal(
            "TreasureTagTiles/AAAAAAAAAA01.png",
            TreasureTagComposedIcon.LiveTileRelativePath("AA:AA:AA:AA:AA:01"));
        Assert.Equal(
            "TreasureTagIcons/AAAAAAAAAA01-42.png",
            TreasureTagComposedIcon.UniqueCustomRelativePath("AA:AA:AA:AA:AA:01", 42));
        Assert.Equal(
            "ms-appdata:///local/TreasureTagIcons/AAAAAAAAAA01-42.png",
            TreasureTagComposedIcon.UniqueCustomUri("AA:AA:AA:AA:AA:01", 42));
        Assert.True(TreasureTagComposedIcon.IsCustomIconFile("AAAAAAAAAA01.png", "AA:AA:AA:AA:AA:01"));
        Assert.True(TreasureTagComposedIcon.IsCustomIconFile("AAAAAAAAAA01-42.png", "AA:AA:AA:AA:AA:01"));
        Assert.False(TreasureTagComposedIcon.IsCustomIconFile("60F43AB49A6F.png", "AA:AA:AA:AA:AA:01"));
    }

    [Fact]
    public void Listing_hero_and_live_tile_keep_the_tag_base_under_the_reminder_overlay()
    {
        Assert.Equal(
            "ms-appx:///Assets/Devices/List/treasure-tag.png",
            TreasureTagComposedIcon.BaseUriForListing("treasure-tag"));
        Assert.Equal(
            "ms-appx:///Assets/Devices/treasure-tag.png",
            TreasureTagComposedIcon.BaseUriForHero("treasure-tag"));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Tiles/treasure-tag.png",
            TreasureTagComposedIcon.BaseUriForLiveTile("treasure-tag"));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Tiles/treasure-tag.png",
            ListingTileIcon.UriFor("treasure-tag", TreasureTagReminderIconKind.Keys));
        Assert.Equal(
            "ms-appx:///Assets/Devices/List/treasure-tag.png",
            ListingTileIcon.UriForList("treasure-tag", TreasureTagReminderIconKind.Keys));
        Assert.Equal(
            "ms-appx:///Assets/Devices/List/treasure-tag-mini.png",
            ListingTileIcon.UriForList("treasure-tag-mini", TreasureTagReminderIconKind.Heart));

        var listing = TreasureTagOverlayLayout.ForListingTile(TileLayout.MaxSize, "treasure-tag");
        var scale = TileLayout.MaxSize / TreasureTagOverlayLayout.LiveTileCanvasSize;
        Assert.Equal(TreasureTagOverlayLayout.LiveTileOverlaySize * scale, listing.Size, 3);

        var listRow = TreasureTagOverlayLayout.ForListIcon(40);
        Assert.Equal(32d * 40d / 81d, listRow.Size);
        Assert.Equal(-10d * 40d / 81d, listRow.TopMargin);

        var hero = TreasureTagOverlayLayout.ForHero(128);
        Assert.Equal(48d * 128d / 208d, hero.Size);
        Assert.Equal((128d - hero.Size) / 2d, hero.TopMargin);

        Assert.Equal(72, TreasureTagOverlayLayout.LiveTileOverlaySize);
        Assert.Equal(217, TreasureTagOverlayLayout.LiveTileOverlayTop);
        Assert.Equal(536, TreasureTagOverlayLayout.LiveTileCanvasSize);
    }

    [Fact]
    public void Live_tile_uses_the_composed_tag_bitmap_when_the_app_provides_one()
    {
        var device = ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true);
        var composed = TreasureTagComposedIcon.LiveTileUri(device.BluetoothAddress);
        var tile = LiveTileFactory.ForDevice(
            device,
            customName: null,
            connectedLabel: "Conectado",
            disconnectedLabel: "Desconectado",
            reminderKind: TreasureTagReminderIconKind.Wallet,
            customIconUri: composed);

        Assert.Equal(composed, tile.IconUri);
        Assert.Contains("TreasureTagTiles/AAAAAAAAAA01.png", tile.LargeXml);
    }

    [Fact]
    public void Live_tile_falls_back_to_the_original_tile_base_without_a_composed_bitmap()
    {
        var device = ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true);
        var tile = LiveTileFactory.ForDevice(device);

        Assert.Equal("ms-appx:///Assets/Devices/Tiles/treasure-tag.png", tile.IconUri);
    }
}
