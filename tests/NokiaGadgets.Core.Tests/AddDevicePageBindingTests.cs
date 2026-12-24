namespace NokiaGadgets.Core.Tests;

public sealed class AddDevicePageBindingTests
{
    [Fact]
    public void Add_device_page_binds_status_busy_and_commands_with_xBind()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "AddDevicePage.xaml"));
        Assert.Contains("Text=\"{x:Bind ViewModel.StatusText, Mode=OneWay}\"", xaml);
        Assert.Contains("IsActive=\"{x:Bind ViewModel.IsBusy, Mode=OneWay}\"", xaml);
        Assert.Contains("Content=\"{x:Bind ViewModel.RefreshTitle, Mode=OneWay}\"", xaml);
        Assert.Contains("Command=\"{x:Bind ViewModel.RefreshCommand}\"", xaml);
        Assert.Contains("ItemsSource=\"{x:Bind ViewModel.Devices, Mode=OneWay}\"", xaml);
        Assert.Contains("Content=\"{x:Bind ViewModel.WindowsSettingsTitle, Mode=OneWay}\"", xaml);
        Assert.Contains("Command=\"{x:Bind ViewModel.OpenWindowsSettingsCommand}\"", xaml);
        Assert.DoesNotContain("Text=\"{Binding StatusText}\"", xaml);
        Assert.DoesNotContain("Command=\"{Binding RefreshCommand}\"", xaml);
        Assert.DoesNotContain("ItemsSource=\"{Binding Devices}\"", xaml);
    }

    [Fact]
    public void Find_map_stays_unloaded_until_the_section_opens()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.xaml"));
        Assert.Contains("x:Name=\"FindLocationMap\"", xaml);
        Assert.Contains("x:Load=\"False\"", xaml);
        var mapIndex = xaml.IndexOf("x:Name=\"FindLocationMap\"", StringComparison.Ordinal);
        var loadIndex = xaml.IndexOf("x:Load=\"False\"", mapIndex, StringComparison.Ordinal);
        Assert.True(loadIndex > mapIndex && loadIndex < mapIndex + 80);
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
