using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class RelatedSupportSearchLinkTests
{
    [Fact]
    public void Portuguese_headphone_title_builds_the_settings_bing_search_link()
    {
        var link = RelatedSupportSearchLink.Create(
            "Emparelhar novamente fones de ouvido Bluetooth para som estéreo no Windows",
            "pt-BR");

        Assert.Equal(
            "https://www.bing.com/search?q=Emparelhar%20novamente%20fones%20de%20ouvido%20Bluetooth%20para%20som%20est%C3%A9reo%20no%20Windows&form=B00032&ocid=SettingsHAQ-BingIA&pageId=SettingsPageDevices&mkt=pt-BR",
            link);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("es-ES")]
    [InlineData("it-IT")]
    public void Search_link_keeps_the_requested_language_as_the_bing_market(string language)
    {
        var link = RelatedSupportSearchLink.Create("Help with devices", language);

        Assert.Contains("&mkt=" + language, link);
    }

    [Fact]
    public void Empty_language_falls_back_to_the_brazilian_market()
    {
        var link = RelatedSupportSearchLink.Create("Ajuda com dispositivos", " ");

        Assert.EndsWith("&mkt=pt-BR", link);
    }

    [Fact]
    public void Query_uses_the_localized_hyperlink_title_and_the_windows_suffix()
    {
        var query = RelatedSupportSearchLink.ComposeQuery(
            "Emparelhar novamente fones de ouvido Bluetooth para som estéreo",
            " no Windows");

        Assert.Equal(
            "Emparelhar novamente fones de ouvido Bluetooth para som estéreo no Windows",
            query);
    }
}
