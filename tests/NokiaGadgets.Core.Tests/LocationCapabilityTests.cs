namespace NokiaGadgets.Core.Tests;

public sealed class LocationCapabilityTests
{
    [Fact]
    public void Package_declares_the_location_device_capability()
    {
        var manifest = File.ReadAllText(Path.Combine(FindUwpRoot(), "Package.appxmanifest"));
        Assert.Contains("DeviceCapability Name=\"location\"", manifest);
    }

    [Fact]
    public void Find_section_hosts_a_cropped_last_location_map_preview()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.xaml"));
        Assert.Contains("x:Name=\"FindLocationMap\"", xaml);
        Assert.Contains("x:Name=\"FindLocationTiles\"", xaml);
        Assert.Contains("x:Name=\"FindLocationPlace\"", xaml);
        Assert.Contains("x:Name=\"FindLocationPanel\"", xaml);
        Assert.Contains("Tapped=\"FindLocationMap_Tapped\"", xaml);
    }

    [Fact]
    public void Settings_page_offers_a_tile_location_preview_toggle()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "AboutPage.xaml"));
        Assert.Contains("IsOn=\"{x:Bind ViewModel.TileLocationPreviewEnabled, Mode=TwoWay}\"", xaml);
        Assert.Contains("Text=\"{x:Bind ViewModel.TileLocationPreviewTitle, Mode=OneWay}\"", xaml);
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
}
