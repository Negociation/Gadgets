using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NotificationAppCatalogTests
{
    [Fact]
    public void Catalog_keeps_app_id_and_display_name_after_reload()
    {
        var encoded = NotificationAppCatalog.Encode(new Dictionary<string, string>
        {
            ["Microsoft.Outlook_8wekyb3d8bbwe!App"] = "Outlook"
        });

        var decoded = NotificationAppCatalog.Decode(encoded);

        Assert.Equal("Outlook", decoded["Microsoft.Outlook_8wekyb3d8bbwe!App"]);
    }

    [Fact]
    public void Missing_display_name_falls_back_to_the_app_id()
    {
        Assert.Equal(
            "Microsoft.Outlook_8wekyb3d8bbwe!App",
            NotificationAppCatalog.ResolveDisplayName("Microsoft.Outlook_8wekyb3d8bbwe!App", " "));
        Assert.Equal(
            "Outlook",
            NotificationAppCatalog.ResolveDisplayName("Microsoft.Outlook_8wekyb3d8bbwe!App", "Outlook"));
    }

    [Fact]
    public void Exclusion_file_blocks_only_the_listed_app_ids()
    {
        var encoded = NotificationExclusionList.Encode(new[] { "Microsoft.Outlook_8wekyb3d8bbwe!App" });
        var decoded = NotificationExclusionList.Decode(encoded);

        Assert.True(NotificationExclusionList.Contains(decoded, "Microsoft.Outlook_8wekyb3d8bbwe!App"));
        Assert.False(NotificationExclusionList.Contains(decoded, "Microsoft.SkypeApp_kzf8qxf38zg5c!App"));
    }
}
