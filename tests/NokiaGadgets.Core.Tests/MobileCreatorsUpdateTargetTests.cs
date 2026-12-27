namespace NokiaGadgets.Core.Tests;

public sealed class MobileCreatorsUpdateTargetTests
{
    [Fact]
    public void Manifest_declares_creators_update_for_universal_and_mobile()
    {
        var manifest = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));

        Assert.Contains(
            @"TargetDeviceFamily Name=""Windows.Universal"" MinVersion=""10.0.15063.0""",
            manifest);
        Assert.Contains(
            @"TargetDeviceFamily Name=""Windows.Mobile"" MinVersion=""10.0.15063.0""",
            manifest);
        Assert.DoesNotContain("Windows.Desktop", manifest);
    }

    [Fact]
    public void Mobile_manifest_omits_vendor_hid_usages_that_w10m_rejects_with_any_device_id()
    {
        var manifest = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));

        Assert.Contains(@"TargetDeviceFamily Name=""Windows.Mobile""", manifest);
        Assert.DoesNotContain("humaninterfacedevice", manifest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("usage:FF0D", manifest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("usage:FF07", manifest, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void App_resources_use_a_solid_shell_brush_without_acrylic_markup()
    {
        var appXaml = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "App.xaml"));

        Assert.Contains("<SolidColorBrush x:Key=\"AppAcrylicBrush\" Color=\"#FF333333\" />", appXaml);
        Assert.DoesNotContain("<AcrylicBrush", appXaml);
        Assert.DoesNotContain("contract5Present:AcrylicBrush", appXaml);
        Assert.DoesNotContain("IsApiContractPresent(Windows.Foundation.UniversalApiContract,5)", appXaml);
    }

    [Fact]
    public void App_resources_keep_the_settings_and_listing_surface_brushes()
    {
        var appXaml = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "App.xaml"));
        var about = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "AboutPage.xaml"));
        var detail = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DeviceDetailPage.xaml"));

        Assert.Contains("<SolidColorBrush x:Key=\"SettingsSurfaceBrush\" Color=\"#FF333333\" />", appXaml);
        Assert.Contains("<SolidColorBrush x:Key=\"DisconnectedTileBrush\" Color=\"#FF333333\" />", appXaml);
        Assert.Contains("<SolidColorBrush x:Key=\"AddDeviceTileBrush\" Color=\"#E63A3A3A\" />", appXaml);
        Assert.Contains("{ThemeResource SettingsSurfaceBrush}", about);
        Assert.Contains("{ThemeResource SettingsSurfaceBrush}", detail);
    }

    [Fact]
    public void Desktop_upgrades_the_shell_brush_to_acrylic_only_when_the_type_exists()
    {
        var appCode = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "App.xaml.cs"));

        Assert.Contains("ApiInformation.IsTypePresent(\"Windows.UI.Xaml.Media.AcrylicBrush\")", appCode);
        Assert.Contains("new AcrylicBrush", appCode);
        Assert.Contains("Resources[\"AppAcrylicBrush\"]", appCode);
    }

    [Fact]
    public void Desktop_applies_acrylic_after_the_window_exists_and_before_the_shell_loads()
    {
        var appCode = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "App.xaml.cs"));

        var constructorStart = appCode.IndexOf("public App()", StringComparison.Ordinal);
        var constructorEnd = appCode.IndexOf("LeavingBackground += OnLeavingBackground;", StringComparison.Ordinal);
        Assert.True(constructorStart >= 0 && constructorEnd > constructorStart, "App constructor is missing.");
        var constructor = appCode.Substring(constructorStart, constructorEnd - constructorStart);
        Assert.DoesNotContain("ApplyHostBackdropSurface", constructor);
        Assert.DoesNotContain("new AcrylicBrush", constructor);

        var ensureRootStart = appCode.IndexOf("internal static void EnsureRoot", StringComparison.Ordinal);
        Assert.True(ensureRootStart >= 0, "EnsureRoot is missing.");
        var ensureRoot = appCode.Substring(ensureRootStart, Math.Min(700, appCode.Length - ensureRootStart));
        var applyIndex = ensureRoot.IndexOf("ApplyHostBackdropSurface", StringComparison.Ordinal);
        var navigateIndex = ensureRoot.IndexOf("NavigateAndClear", StringComparison.Ordinal);
        Assert.True(applyIndex >= 0, "EnsureRoot must upgrade the shell brush.");
        Assert.True(navigateIndex >= 0, "EnsureRoot must navigate.");
        Assert.True(applyIndex < navigateIndex, "Acrylic must be applied before ShellPage resolves AppAcrylicBrush.");
    }

    [Fact]
    public void Desktop_preferred_min_size_is_not_applied_on_mobile()
    {
        var appCode = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "App.xaml.cs"));
        var ensureRootStart = appCode.IndexOf("internal static void EnsureRoot", StringComparison.Ordinal);
        Assert.True(ensureRootStart >= 0, "EnsureRoot is missing.");
        var ensureRoot = appCode.Substring(ensureRootStart, Math.Min(1800, appCode.Length - ensureRootStart));
        Assert.Contains("DevicePlatform.IsDesktop", ensureRoot);
        Assert.Contains("SetPreferredMinSize", ensureRoot);
        var desktopIndex = ensureRoot.IndexOf("DevicePlatform.IsDesktop", StringComparison.Ordinal);
        var minSizeIndex = ensureRoot.IndexOf("SetPreferredMinSize", StringComparison.Ordinal);
        Assert.True(desktopIndex >= 0 && minSizeIndex > desktopIndex, "Preferred min size must stay behind the desktop check.");
    }

    [Fact]
    public void Mobile_hides_the_system_status_bar_so_the_shell_starts_under_the_app_title_bar()
    {
        var chrome = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Helpers", "RootShellChrome.cs"));
        var appCode = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "App.xaml.cs"));
        Assert.Contains("Windows.UI.ViewManagement.StatusBar", chrome);
        Assert.Contains("HideAsync", chrome);
        Assert.Contains("DevicePlatform.IsDesktop", chrome);
        Assert.Contains("HideMobileStatusBar", appCode);
    }

    [Fact]
    public void Mobile_does_not_request_a_desktop_startup_task_missing_from_the_w10m_manifest()
    {
        var host = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "AccessoryMonitorHost.cs"));

        var desktopStart = host.IndexOf("public sealed class DesktopAccessoryMonitorLifecycle", StringComparison.Ordinal);
        var mobileStart = host.IndexOf("public abstract class MobileAccessoryMonitorLifecycle", StringComparison.Ordinal);
        var enableStart = host.IndexOf("private static async Task TryEnableStartupAsync", StringComparison.Ordinal);
        Assert.True(desktopStart >= 0 && mobileStart > desktopStart);
        Assert.True(enableStart > desktopStart && enableStart < mobileStart, "Startup task must belong to the desktop lifecycle.");
        Assert.DoesNotContain("StartupTask", host.Substring(mobileStart));
    }

    [Fact]
    public void Home_listing_header_keeps_the_toolkit_drop_shadow_panel()
    {
        var xaml = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DevicesPage.xaml"));

        Assert.Contains("xmlns:toolkit=\"using:Microsoft.Toolkit.Uwp.UI.Controls\"", xaml);
        Assert.Contains("toolkit:DropShadowPanel", xaml);
        Assert.Contains("x:Name=\"ListingHeaderShadow\"", xaml);
    }

    [Fact]
    public void Mobile_project_uses_the_w10m_toolkit_preview_that_keeps_drop_shadow()
    {
        var project = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "NokiaGadgets.Uwp.csproj"));

        Assert.Contains("Microsoft.Toolkit.Uwp.UI.Controls", project);
        Assert.Contains("5.0.0-preview.gb86cb1c4cb", project);
        Assert.DoesNotContain(">6.1.1<", project);
    }

    [Fact]
    public void Listing_tiles_do_not_require_the_fall_creators_reveal_style()
    {
        var xaml = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DevicesPage.xaml"));
        Assert.DoesNotContain("GridViewItemRevealStyle", xaml);
    }

    [Fact]
    public void Projects_keep_fall_creators_compile_floor_for_netstandard20()
    {
        foreach (var project in new[]
                 {
                     RepoFile("src", "NokiaGadgets.Uwp", "NokiaGadgets.Uwp.csproj"),
                     RepoFile("src", "NokiaGadgets.Uwp.Runtime", "NokiaGadgets.Uwp.Runtime.csproj"),
                     RepoFile("src", "NokiaGadgets.Background", "NokiaGadgets.Background.csproj")
                 })
        {
            var text = File.ReadAllText(project);
            Assert.Contains("<TargetPlatformMinVersion>10.0.16299.0</TargetPlatformMinVersion>", text);
            Assert.Contains("<AppxOSMinVersionReplaceManifestVersion>false</AppxOSMinVersionReplaceManifestVersion>", text);
        }
    }

    [Fact]
    public void Shared_libraries_stay_on_netstandard20_with_polysharp()
    {
        foreach (var project in new[]
                 {
                     RepoFile("src", "NokiaGadgets.Domain", "NokiaGadgets.Domain.csproj"),
                     RepoFile("src", "NokiaGadgets.Core", "NokiaGadgets.Core.csproj"),
                     RepoFile("src", "NokiaGadgets.Persistence", "NokiaGadgets.Persistence.csproj")
                 })
        {
            var text = File.ReadAllText(project);
            Assert.Contains("<TargetFramework>netstandard2.0</TargetFramework>", text);
            Assert.Contains("PolySharp", text);
        }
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

    private static string RepoDirectory(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(string.Join("/", parts));
    }
}
