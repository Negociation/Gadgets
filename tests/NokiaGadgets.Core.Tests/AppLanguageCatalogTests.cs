using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class AppLanguageCatalogTests
{
    [Fact]
    public void Catalog_exposes_the_seven_packaged_languages()
    {
        var tags = AppLanguageCatalog.Supported.Select(option => option.Tag).ToArray();

        Assert.Equal(
            new[] { "pt-BR", "en-US", "es-ES", "nl-NL", "id-ID", "it-IT", "pl-PL" },
            tags);
    }

    [Fact]
    public void Empty_or_unknown_tag_falls_back_to_the_system_language()
    {
        Assert.Equal(string.Empty, AppLanguageCatalog.Normalize(null));
        Assert.Equal(string.Empty, AppLanguageCatalog.Normalize(""));
        Assert.Equal(string.Empty, AppLanguageCatalog.Normalize("fr-FR"));
        Assert.Equal("en-US", AppLanguageCatalog.Normalize("en-US"));
    }

    [Fact]
    public void Native_names_stay_in_the_language_they_represent()
    {
        Assert.Equal("Português (Brasil)", AppLanguageCatalog.DisplayName("pt-BR"));
        Assert.Equal("English", AppLanguageCatalog.DisplayName("en-US"));
        Assert.Equal(AppLanguageCatalog.SystemDisplayName, AppLanguageCatalog.DisplayName(null));
    }
}
