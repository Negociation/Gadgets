using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class CustomizeLocalizationTests
{
    [Fact]
    public void Customize_cards_read_title_and_description_from_localized_copy()
    {
        var source = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "CustomizeOptionViewModel.cs"));

        Assert.Contains("UiDeviceCopy.CustomizeTitle(option.Id, option.Title)", source);
        Assert.Contains("UiDeviceCopy.CustomizeDescription(option.Id, option.Description)", source);
        Assert.DoesNotContain("Title = option.Title;", source);
        Assert.DoesNotContain("Description = option.Description;", source);
    }

    [Fact]
    public void Customize_gatt_tooltip_uses_localized_copy()
    {
        var source = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "CustomizeOptionViewModel.cs"));

        Assert.Contains("UiGattCopy.Tooltip(option.ServiceUuid, option.CharacteristicUuid)", source);
        Assert.Contains("UiStringKeys.GattNoneSummary", source);
        Assert.DoesNotContain("GattFeatureInfo.Tooltip(", source);
        Assert.DoesNotContain("\"Sem comando GATT\"", source);
    }

    [Fact]
    public void Every_catalog_customize_option_has_a_localized_title_mapping()
    {
        var copy = File.ReadAllText(Path.Combine(FindUwpRoot(), "Helpers", "UiDeviceCopy.cs"));
        var optionIds = Enum.GetValues<AccessoryKind>()
            .SelectMany(kind => AccessoryPivotCatalog.For(kind).CustomizeOptions)
            .Concat(AccessoryPivotCatalog.For(AccessoryKind.SurfaceMouse, SurfaceHidCatalog.Mouse2022ProductId).CustomizeOptions)
            .Concat(AccessoryPivotCatalog.For(AccessoryKind.SurfaceMouse, SurfaceHidCatalog.Mouse895OroProductId).CustomizeOptions)
            .Concat(AccessoryPivotCatalog.For(AccessoryKind.SurfaceKeyboard, SurfaceHidCatalog.Keyboard2022ProductId).CustomizeOptions)
            .Select(option => option.Id)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal);

        foreach (var optionId in optionIds)
        {
            Assert.Contains("case \"" + optionId + "\":", copy);
        }
    }

    [Fact]
    public void Every_packaged_language_translates_customize_titles_and_descriptions()
    {
        var stringsRoot = FindStringsRoot();
        var languages = new[] { "pt-BR", "en-US", "es-ES", "nl-NL", "id-ID", "it-IT", "pl-PL" };
        var keys = UiStringKeys.All.Where(key => key.StartsWith("Customize_", StringComparison.Ordinal)).ToArray();

        Assert.NotEmpty(keys);
        foreach (var language in languages)
        {
            var xml = File.ReadAllText(Path.Combine(stringsRoot, language, "Resources.resw"));
            foreach (var key in keys)
            {
                Assert.Contains("<data name=\"" + key + "\"", xml);
            }
        }
    }

    private static string FindUwpRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp folder was not found.");
    }

    private static string FindStringsRoot()
    {
        return Path.Combine(FindUwpRoot(), "Strings");
    }
}
