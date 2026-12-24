using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class FindMapPinIconTests
{
    [Fact]
    public void Known_nokia_headsets_use_their_original_find_glyphs()
    {
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Guru.png", FindMapPinIcon.UriFor("guru", AccessoryKind.Bh121));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Amanda.png", FindMapPinIcon.UriFor("md12", AccessoryKind.Md12));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Kuikka.png", FindMapPinIcon.UriFor("kuikka", AccessoryKind.Bh907));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Peltori.png", FindMapPinIcon.UriFor("peltori", AccessoryKind.Bh940));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Angel.png", FindMapPinIcon.UriFor("angel", AccessoryKind.Bh222));
    }

    [Fact]
    public void Remaining_named_accessories_keep_the_device_hub_find_art()
    {
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_JPBPlayUp.png", FindMapPinIcon.UriFor("jbl-playup", AccessoryKind.JblPlayUp));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_JPBPowerUp.png", FindMapPinIcon.UriFor("jbl-powerup", AccessoryKind.JblPowerUp));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_JBL.png", FindMapPinIcon.UriFor("jbl", AccessoryKind.Unknown));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Myrsky.png", FindMapPinIcon.UriFor("myrsky", AccessoryKind.WirelessCharger));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_TreasureTag.png", FindMapPinIcon.UriFor("treasure-tag", AccessoryKind.TreasureTag));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_TreasureTagMini.png", FindMapPinIcon.UriFor("treasure-tag-mini", AccessoryKind.TreasureTagMini));
        Assert.Equal("ms-appx:///Assets/Devices/Find/Find_Valora.png", FindMapPinIcon.UriFor("valora", AccessoryKind.Valora));
    }

    [Fact]
    public void Devices_without_find_art_fall_back_to_the_generic_audio_or_bluetooth_glyph()
    {
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_AudioWithMic.png",
            FindMapPinIcon.UriFor("w820bt", AccessoryKind.W820Bt));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_Bluetooth.png",
            FindMapPinIcon.UriFor("dt910", AccessoryKind.Dt910));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_Bluetooth.png",
            FindMapPinIcon.UriFor("cr200", AccessoryKind.Cr200));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_Bluetooth.png",
            FindMapPinIcon.UriFor("generic-bluetooth", AccessoryKind.Unknown));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_Bluetooth.png",
            FindMapPinIcon.UriFor("slim-pen-2", AccessoryKind.SurfaceSlimPen2));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_Bluetooth.png",
            FindMapPinIcon.UriFor("slim-pen", AccessoryKind.SurfaceSlimPen));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_AudioNoMic.png",
            FindMapPinIcon.UriFor("unknown-speaker", AccessoryKind.Md12));
    }
}
