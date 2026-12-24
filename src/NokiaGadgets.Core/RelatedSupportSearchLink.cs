namespace NokiaGadgets.Core;

public static class RelatedSupportSearchLink
{
    public const string DefaultMarket = "pt-BR";

    public static string ComposeQuery(string hyperlinkTitle, string windowsSuffix)
    {
        return (hyperlinkTitle ?? string.Empty).Trim() + (windowsSuffix ?? string.Empty);
    }

    public static string Create(string query, string language)
    {
        var market = string.IsNullOrWhiteSpace(language) ? DefaultMarket : language.Trim();
        var encodedQuery = Uri.EscapeDataString(query ?? string.Empty);
        return "https://www.bing.com/search?q="
            + encodedQuery
            + "&form=B00032&ocid=SettingsHAQ-BingIA&pageId=SettingsPageDevices&mkt="
            + market;
    }
}
