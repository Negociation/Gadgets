using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryToastFactoryTests
{
    [Fact]
    public void Connect_toast_uses_the_listing_icon_as_the_app_logo()
    {
        var xml = AccessoryToastFactory.Xml(
            "Nokia BH-121",
            "Nokia BH-121 conectado.",
            ListingTileIcon.UriForList("guru"),
            "device=11:22:33:44:55:66");

        Assert.Contains("template=\"ToastGeneric\"", xml);
        Assert.Contains("<text>Nokia BH-121</text>", xml);
        Assert.Contains("<text>Nokia BH-121 conectado.</text>", xml);
        Assert.Contains("placement=\"appLogoOverride\"", xml);
        Assert.Contains("src=\"ms-appx:///Assets/Devices/List/guru.png\"", xml);
        Assert.Contains("launch=\"device=11:22:33:44:55:66\"", xml);
    }

    [Fact]
    public void Charger_toast_uses_the_myrsky_listing_icon()
    {
        var xml = AccessoryToastFactory.Xml(
            "Carregador sem fio",
            "Carregador sem fio conectado.",
            ListingTileIcon.UriForList("myrsky"),
            "device=5C:31:3E:3B:95:9D");

        Assert.Contains("src=\"ms-appx:///Assets/Devices/List/myrsky.png\"", xml);
    }

    [Fact]
    public void Toast_text_escapes_xml_characters()
    {
        var xml = AccessoryToastFactory.Xml(
            "Tag & \"Plus\"",
            "Bateria <fraca>",
            ListingTileIcon.UriForList("valora"),
            "device=AA:BB:CC:DD:EE:FF");

        Assert.Contains("<text>Tag &amp; &quot;Plus&quot;</text>", xml);
        Assert.Contains("<text>Bateria &lt;fraca&gt;</text>", xml);
    }

    [Fact]
    public void Find_phone_toast_plays_the_packaged_precious_phone_sound()
    {
        var xml = AccessoryToastFactory.Xml(
            "Treasure Tag",
            "Tocando de Treasure Tag.",
            ListingTileIcon.UriForList("treasure-tag"),
            AccessoryToastFactory.LaunchArguments("AA:BB:CC:DD:EE:01"),
            silent: false,
            audioUri: TreasureTagAlertSoundCatalog.FindPhoneUri);

        Assert.Contains(
            "<audio src=\"ms-appx:///Assets/TreasureTag/Alerts/Precious%20Phone.wav\"/>",
            xml);
        Assert.DoesNotContain("silent=\"true\"", xml);
    }
}
