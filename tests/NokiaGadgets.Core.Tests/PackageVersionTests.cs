namespace NokiaGadgets.Core.Tests;

public sealed class PackageVersionTests
{
    [Fact]
    public void Package_identity_is_bumped_past_the_build_that_dropped_settings_brushes()
    {
        var manifest = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));

        Assert.Contains(@"Version=""1.0.19.0""", manifest);
        Assert.DoesNotContain(@"Version=""1.0.11.0""", manifest);
        Assert.Equal("1.0.19.0", AppPackageVersion.Package);
        Assert.Equal("1.0.19", AppPackageVersion.Display);
    }

    [Fact]
    public void Settings_page_shows_the_same_display_version_as_the_package()
    {
        var settings = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "ViewModels", "SettingsViewModel.cs"));

        Assert.Contains("AppPackageVersion.Display", settings);
        Assert.DoesNotContain(@"SettingsVersion, ""1.0.0""", settings);
    }

    [Fact]
    public void Settings_page_keeps_the_mobile_modern_gadgets_toggle()
    {
        var about = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "AboutPage.xaml"));

        Assert.Contains("ModernGadgetsCard", about);
        Assert.Contains("ModernGadgetsToggle", about);
        Assert.Contains("ShowsModernGadgetsToggle", about);
    }

    [Fact]
    public void Mobile_package_registers_the_accessory_monitor_background_task()
    {
        var manifest = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));
        var project = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "NokiaGadgets.Uwp.csproj"));
        var host = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "AccessoryMonitorHost.cs"));

        Assert.Contains("NokiaGadgets.Background.AccessoryMonitorTask", manifest);
        Assert.Contains("windows.backgroundTasks", manifest);
        Assert.Contains("NokiaGadgets.Background.csproj", project);
        Assert.Contains("TimeTrigger", host);
        Assert.Contains("NokiaGadgets.Background.DeviceHubEventTask", manifest);
        Assert.Contains("DeviceManufacturerNotificationTrigger", host);
        var composition = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "MonitoringCompositionRoot.cs"));
        Assert.Contains("DesktopAccessoryMonitorLifecycle", composition);
        Assert.Contains("ModernMobileAccessoryMonitorLifecycle", composition);
    }

    private static string RepoFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
