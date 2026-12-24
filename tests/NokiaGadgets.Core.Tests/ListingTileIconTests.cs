using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ListingTileIconTests
{
    [Fact]
    public void Listing_uses_the_square_tile_art_that_keeps_original_transparency()
    {
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/myrsky.png", ListingTileIcon.UriFor("myrsky"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/guru.png", ListingTileIcon.UriFor("guru"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/dt910.png", ListingTileIcon.UriFor("dt910"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/w820bt.png", ListingTileIcon.UriFor("w820bt"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/slim-pen-2.png", ListingTileIcon.UriFor("slim-pen-2"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/slim-pen.png", ListingTileIcon.UriFor("slim-pen"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/xbox-bt.png", ListingTileIcon.UriFor("xbox-bt"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/jbl-playup.png", ListingTileIcon.UriFor("jbl-playup"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/jbl-powerup.png", ListingTileIcon.UriFor("jbl-powerup"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/jbl.png", ListingTileIcon.UriFor("jbl"));
        Assert.Equal("ms-appx:///Assets/Devices/add-device.png", ListingTileIcon.UriFor("add-device"));
    }

    [Fact]
    public void List_mode_uses_the_compact_list_glyphs()
    {
        Assert.Equal("ms-appx:///Assets/Devices/List/myrsky.png", ListingTileIcon.UriForList("myrsky"));
        Assert.Equal("ms-appx:///Assets/Devices/List/guru.png", ListingTileIcon.UriForList("guru"));
        Assert.Equal("ms-appx:///Assets/Devices/List/md12.png", ListingTileIcon.UriForList("md12"));
        Assert.Equal("ms-appx:///Assets/Devices/List/generic-bluetooth.png", ListingTileIcon.UriForList("generic-bluetooth"));
        Assert.Equal("ms-appx:///Assets/Devices/List/dt910.png", ListingTileIcon.UriForList("dt910"));
        Assert.Equal("ms-appx:///Assets/Devices/List/w820bt.png", ListingTileIcon.UriForList("w820bt"));
        Assert.Equal("ms-appx:///Assets/Devices/List/jbl-playup.png", ListingTileIcon.UriForList("jbl-playup"));
        Assert.Equal("ms-appx:///Assets/Devices/List/jbl-powerup.png", ListingTileIcon.UriForList("jbl-powerup"));
        Assert.Equal("ms-appx:///Assets/Devices/List/jbl.png", ListingTileIcon.UriForList("jbl"));
        Assert.Equal("ms-appx:///Assets/Devices/List/generic-bluetooth.png", ListingTileIcon.UriForList("slim-pen-2"));
        Assert.Equal("ms-appx:///Assets/Devices/List/generic-bluetooth.png", ListingTileIcon.UriForList("slim-pen"));
        Assert.Equal("ms-appx:///Assets/Devices/add-device.png", ListingTileIcon.UriForList("add-device"));
    }

    [Fact]
    public void Missing_hero_and_live_tile_art_falls_back_to_generic_bluetooth()
    {
        Assert.Equal("ms-appx:///Assets/Devices/guru.png", ListingTileIcon.UriForHero("guru"));
        Assert.Equal("ms-appx:///Assets/Devices/jbl-playup.png", ListingTileIcon.UriForHero("jbl-playup"));
        Assert.Equal("ms-appx:///Assets/Devices/jbl-powerup.png", ListingTileIcon.UriForHero("jbl-powerup"));
        Assert.Equal("ms-appx:///Assets/Devices/jbl.png", ListingTileIcon.UriForHero("jbl"));
        Assert.Equal("ms-appx:///Assets/Devices/generic-bluetooth.png", ListingTileIcon.UriForHero("slim-pen-2"));
        Assert.Equal("ms-appx:///Assets/Devices/generic-bluetooth.png", ListingTileIcon.UriForHero("slim-pen"));
        Assert.Equal("ms-appx:///Assets/Devices/generic-bluetooth.png", ListingTileIcon.UriForHero("generic-bluetooth"));
        Assert.Equal("ms-appx:///Assets/Devices/xbox-bt.png", ListingTileIcon.UriForHero("xbox-bt"));
        Assert.Equal("ms-appx:///Assets/Devices/List/xbox-bt.png", ListingTileIcon.UriForList("xbox-bt"));
    }

    [Theory]
    [InlineData("w820bt")]
    [InlineData("guru")]
    [InlineData("myrsky")]
    [InlineData("generic-bluetooth")]
    [InlineData("xbox-bt")]
    public void Compact_bar_uses_the_list_icon_instead_of_the_large_device_art(string iconKey)
    {
        Assert.Equal(ListingTileIcon.UriForList(iconKey), ListingTileIcon.UriForCompactBar(iconKey));
        Assert.StartsWith("ms-appx:///Assets/Devices/List/", ListingTileIcon.UriForCompactBar(iconKey));
        Assert.NotEqual(ListingTileIcon.UriFor(iconKey), ListingTileIcon.UriForCompactBar(iconKey));
    }

    [Fact]
    public void Listing_icon_fills_the_tile_so_opaque_art_can_touch_the_wall()
    {
        Assert.Equal(0, TileLayout.ListingIconInset);
        Assert.Equal(200, TileLayout.ListingIconSize(200));
        Assert.Equal(160, TileLayout.ListingIconSize(160));
    }

    [Fact]
    public void Add_device_tile_keeps_the_previous_icon_size_and_margin()
    {
        Assert.Equal(88, TileLayout.AddDeviceListingIconSize);
        Assert.Equal(12, TileLayout.AddDeviceListingPadding);
        Assert.Equal(18, TileLayout.AddDeviceListingContentOffset);
    }
}
