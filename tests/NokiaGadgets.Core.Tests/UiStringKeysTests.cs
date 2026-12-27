using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class UiStringKeysTests
{
    [Fact]
    public void Catalog_lists_unique_non_empty_keys()
    {
        Assert.NotEmpty(UiStringKeys.All);
        Assert.Equal(UiStringKeys.All.Length, UiStringKeys.All.Distinct(StringComparer.Ordinal).Count());
        Assert.All(UiStringKeys.All, key => Assert.False(string.IsNullOrWhiteSpace(key)));
    }

    [Fact]
    public void Catalog_covers_shell_listing_settings_device_and_wizard_copy()
    {
        Assert.Contains(UiStringKeys.ShellDevices, UiStringKeys.All);
        Assert.Contains(UiStringKeys.ListingAddDevice, UiStringKeys.All);
        Assert.Contains(UiStringKeys.SettingsLanguageTitle, UiStringKeys.All);
        Assert.Contains(UiStringKeys.DeviceUse, UiStringKeys.All);
        Assert.Contains(UiStringKeys.WizardTitle, UiStringKeys.All);
        Assert.Contains(UiStringKeys.NotificationsShow, UiStringKeys.All);
        Assert.Contains(UiStringKeys.ToastConnected, UiStringKeys.All);
        Assert.Contains(UiStringKeys.PairingErrorChargerSomeonePaired, UiStringKeys.All);
        Assert.Contains(UiStringKeys.AddDeviceTitle, UiStringKeys.All);
        Assert.Contains(UiStringKeys.ShellDebug, UiStringKeys.All);
        Assert.Contains(UiStringKeys.DebugSaveLog, UiStringKeys.All);
    }

    [Fact]
    public void Every_packaged_language_file_contains_every_ui_key()
    {
        var stringsRoot = FindStringsRoot();
        var languages = new[] { "pt-BR", "en-US", "es-ES", "nl-NL", "id-ID", "it-IT", "pl-PL" };

        foreach (var language in languages)
        {
            var path = Path.Combine(stringsRoot, language, "Resources.resw");
            Assert.True(File.Exists(path), path);
            var xml = File.ReadAllText(path);
            foreach (var key in UiStringKeys.All)
            {
                Assert.Contains("<data name=\"" + key + "\"", xml);
            }
        }
    }

    private static string FindStringsRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp", "Strings");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp Strings folder was not found.");
    }
}
