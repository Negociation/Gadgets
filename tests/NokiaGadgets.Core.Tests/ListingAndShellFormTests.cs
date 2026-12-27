namespace NokiaGadgets.Core.Tests;

public sealed class ListingAndShellFormTests
{
    [Fact]
    public void Minimal_device_listing_uses_a_vertical_stack_panel()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml"));
        Assert.Contains("ItemsStackPanel Orientation=\"Vertical\"", xaml);
        Assert.Contains("x:Name=\"ConnectedDeviceRows\"", xaml);
    }

    [Fact]
    public void Large_device_tiles_keep_zero_container_margin_and_three_pixel_corners()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml"));
        Assert.Contains("x:Key=\"TileItemContainerStyle\"", xaml);
        Assert.Contains("TargetType=\"GridViewItem\"", xaml);
        Assert.Contains("CornerRadius=\"{Binding CornerRadius}\"", xaml);
        var styleStart = xaml.IndexOf("x:Key=\"TileItemContainerStyle\"", StringComparison.Ordinal);
        var styleEnd = xaml.IndexOf("</Style>", styleStart, StringComparison.Ordinal);
        var style = xaml.Substring(styleStart, styleEnd - styleStart);
        Assert.Contains("Property=\"Margin\" Value=\"0\"", style);
        Assert.Contains("Property=\"Padding\" Value=\"0\"", style);
    }

    [Fact]
    public void Large_device_tiles_fade_identity_text_and_show_last_location()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml"));
        Assert.Contains("Opacity=\"{Binding IdentityOpacity}\"", xaml);
        Assert.Contains("Opacity=\"{Binding LocationOpacity}\"", xaml);
        Assert.Contains("Text=\"{Binding LastLocationText}\"", xaml);
        Assert.Contains("Text=\"{Binding LastLocationCaption}\"", xaml);
    }

    [Fact]
    public void Windows_ink_settings_row_uses_segoe_fluent_icons()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.xaml"));
        var start = xaml.IndexOf("x:Key=\"SettingsLaunchOverviewTemplate\"", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var end = xaml.IndexOf("</DataTemplate>", start, StringComparison.Ordinal);
        var template = xaml.Substring(start, end - start);

        Assert.Contains("FontFamily=\"{StaticResource IconFont}\"", template);
        Assert.DoesNotContain("Segoe MDL2 Assets", template);
        Assert.Contains("&#xE713;", template);
        Assert.Contains("{Binding ActionGlyph}", template);
    }

    [Fact]
    public void Surface_pen_advanced_pressure_graph_uses_the_expandable_box()
    {
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.Customize.cs"));
        Assert.Contains("ExpandableBox", code);
        Assert.Contains("SurfacePenPressureCurve.MaxGraphWidth", code);
        Assert.Contains("Stretch.Uniform", code);
        Assert.Contains("CustomizePenPressureAdvanced", code);
        Assert.Contains("HorizontalAlignment.Stretch", code);
        Assert.DoesNotContain("Height = 120", code);
    }

    [Fact]
    public void Surface_identity_falls_back_to_cached_gatt_strings()
    {
        var gatt = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtGattAccessoryClient.cs"));
        var payloadStart = gatt.IndexOf("private static async Task<byte[]?> ReadStringPayloadAsync", StringComparison.Ordinal);
        var payloadEnd = gatt.IndexOf("private static async Task WithCharacteristicAsync", payloadStart, StringComparison.Ordinal);
        var readString = gatt.Substring(payloadStart, payloadEnd - payloadStart);
        Assert.Contains("BluetoothCacheMode.Uncached", readString);
        Assert.Contains("BluetoothCacheMode.Cached", readString);

        var detail = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DeviceDetailViewModel.cs"));
        var loadStart = detail.IndexOf("protected async Task LoadSurfaceIdentityAsync", StringComparison.Ordinal);
        var loadEnd = detail.IndexOf("protected void ApplyCachedSurfaceIdentity", loadStart, StringComparison.Ordinal);
        var load = detail.Substring(loadStart, loadEnd - loadStart);
        var cachedApply = load.IndexOf("ApplyCachedSurfaceIdentity", StringComparison.Ordinal);
        var firstRead = load.IndexOf("ReadSurfaceStringAsync", StringComparison.Ordinal);
        Assert.True(cachedApply >= 0 && firstRead >= 0 && cachedApply < firstRead);
    }

    [Fact]
    public void Surface_pen_pressure_curve_assets_are_packaged()
    {
        for (var level = 1; level <= 12; level++)
        {
            var path = Path.Combine(FindUwpRoot(), "Assets", "Devices", "PenPressure", "PressureCurve" + level + ".png");
            Assert.True(File.Exists(path), path);
            var header = File.ReadAllBytes(path);
            Assert.True(header.Length > 24, path);
            var width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
            Assert.True(width >= 800, path);
        }
    }

    [Fact]
    public void Playup_and_powerup_keep_distinct_original_product_art()
    {
        var devices = Path.Combine(FindUwpRoot(), "Assets", "Devices");
        foreach (var relative in new[]
        {
            "jbl-playup.png",
            "jbl-powerup.png",
            Path.Combine("List", "jbl-playup.png"),
            Path.Combine("List", "jbl-powerup.png"),
            Path.Combine("Tiles", "jbl-playup.png"),
            Path.Combine("Tiles", "jbl-powerup.png"),
            Path.Combine("Find", "Find_JPBPlayUp.png"),
            Path.Combine("Find", "Find_JPBPowerUp.png")
        })
        {
            var path = Path.Combine(devices, relative);
            Assert.True(File.Exists(path), path);
        }

        Assert.NotEqual(
            File.ReadAllBytes(Path.Combine(devices, "jbl-playup.png")),
            File.ReadAllBytes(Path.Combine(devices, "jbl-powerup.png")));
        Assert.NotEqual(
            File.ReadAllBytes(Path.Combine(devices, "Tiles", "jbl-playup.png")),
            File.ReadAllBytes(Path.Combine(devices, "Tiles", "jbl-powerup.png")));
        Assert.NotEqual(
            File.ReadAllBytes(Path.Combine(devices, "List", "jbl-playup.png")),
            File.ReadAllBytes(Path.Combine(devices, "List", "jbl-powerup.png")));
        Assert.NotEqual(
            File.ReadAllBytes(Path.Combine(devices, "Find", "Find_JPBPlayUp.png")),
            File.ReadAllBytes(Path.Combine(devices, "Find", "Find_JPBPowerUp.png")));
    }

    [Fact]
    public void Unmapped_jbl_accessories_use_the_new_jbl_wordmark_assets()
    {
        var devices = Path.Combine(FindUwpRoot(), "Assets", "Devices");
        var playupTile = File.ReadAllBytes(Path.Combine(devices, "Tiles", "jbl-playup.png"));
        foreach (var relative in new[]
        {
            "jbl.png",
            Path.Combine("List", "jbl.png"),
            Path.Combine("Tiles", "jbl.png"),
            Path.Combine("Find", "Find_JBL.png")
        })
        {
            var path = Path.Combine(devices, relative);
            Assert.True(File.Exists(path), path);
        }

        Assert.NotEqual(playupTile, File.ReadAllBytes(Path.Combine(devices, "Tiles", "jbl.png")));
        Assert.NotEqual(
            File.ReadAllBytes(Path.Combine(devices, "Tiles", "jbl-powerup.png")),
            File.ReadAllBytes(Path.Combine(devices, "Tiles", "jbl.png")));
    }

    [Fact]
    public void Surface_slim_pen_2_large_tile_asset_is_packaged()
    {
        var slimPen2Tile = Path.Combine(FindUwpRoot(), "Assets", "Devices", "Tiles", "slim-pen-2.png");
        var slimPenTile = Path.Combine(FindUwpRoot(), "Assets", "Devices", "Tiles", "slim-pen.png");
        Assert.True(File.Exists(slimPen2Tile), "Surface Slim Pen 2 large tile art is missing.");
        Assert.True(File.Exists(slimPenTile), "Surface Slim Pen large tile art is missing.");
        Assert.NotEqual(File.ReadAllBytes(slimPen2Tile), File.ReadAllBytes(slimPenTile));
        Assert.False(File.Exists(Path.Combine(FindUwpRoot(), "Assets", "Devices", "Tiles", "pen2.png")));
        var xbox = Path.Combine(FindUwpRoot(), "Assets", "Devices", "Tiles", "xbox-bt.png");
        Assert.True(File.Exists(xbox), "Xbox Bluetooth tile art is missing.");
        var xboxHero = Path.Combine(FindUwpRoot(), "Assets", "Devices", "xbox-bt.png");
        Assert.True(File.Exists(xboxHero), "Xbox Bluetooth hero art is missing.");
        var xboxList = Path.Combine(FindUwpRoot(), "Assets", "Devices", "List", "xbox-bt.png");
        Assert.True(File.Exists(xboxList), "Xbox Bluetooth list art is missing.");
        Assert.NotEqual(File.ReadAllBytes(xbox), File.ReadAllBytes(xboxHero));
        var guruTile = Path.Combine(FindUwpRoot(), "Assets", "Devices", "Tiles", "guru.png");
        Assert.Equal(ReadPngSize(guruTile), ReadPngSize(xbox));
        Assert.Equal((536, 536), ReadPngSize(xbox));
        Assert.Equal(
            "5fa5779d3a70",
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(xbox)))[..12].ToLowerInvariant());
        var guruList = Path.Combine(FindUwpRoot(), "Assets", "Devices", "List", "guru.png");
        Assert.Equal(ReadPngSize(guruList), ReadPngSize(xboxList));
        Assert.Equal((81, 81), ReadPngSize(xboxList));
        Assert.Equal(
            "dbb8e438d83f",
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(xboxList)))[..12].ToLowerInvariant());
        var detail = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DevicePageViewModel.cs"));
        Assert.Contains("ListingTileIcon.UriForHero(model.IconKey)", detail);
    }

    private static (int Width, int Height) ReadPngSize(string path)
    {
        var bytes = File.ReadAllBytes(path);
        Assert.True(bytes.Length >= 24, path);
        var width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        var height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        return (width, height);
    }

    [Fact]
    public void Home_listing_scroll_applies_the_shared_bottom_padding()
    {
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml.cs"));
        Assert.Contains("ListingLayout.ScrollBottomPadding", code);
        Assert.DoesNotContain("inset, ListingLayout.ListPadding, inset, ListingLayout.ListPadding", code);
        Assert.DoesNotContain("inset, 0, inset, 24", code);
    }

    [Fact]
    public void Listing_tile_icon_opacity_comes_from_tile_appearance()
    {
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DeviceTileViewModel.cs"));
        Assert.Contains("IconOpacity = appearance.IconOpacity", code);
        Assert.DoesNotContain("0.72", code);
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml"));
        Assert.Contains("Opacity=\"{Binding IconOpacity}\"", xaml);
    }

    [Fact]
    public void Settings_navigation_item_is_declared_in_the_pane_footer()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml"));
        var footerIndex = xaml.IndexOf("FooterMenuItems", StringComparison.Ordinal);
        var settingsIndex = xaml.IndexOf("x:Name=\"SettingsNavItem\"", StringComparison.Ordinal);
        var menuItemsIndex = xaml.IndexOf("NavigationView.MenuItems", StringComparison.Ordinal);
        Assert.True(footerIndex >= 0, "NavigationView footer is missing.");
        Assert.True(settingsIndex > footerIndex, "Settings should be declared in the pane footer.");
        Assert.DoesNotContain("SettingsNavItem", xaml.Substring(menuItemsIndex, footerIndex - menuItemsIndex));
    }

    [Fact]
    public void Compact_shell_uses_compact_overlay_pane()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml"));
        var compactStart = xaml.IndexOf("x:Name=\"CompactPane\"", StringComparison.Ordinal);
        Assert.True(compactStart >= 0, "CompactPane visual state is missing.");
        var compactEnd = xaml.IndexOf("</VisualState>", compactStart, StringComparison.Ordinal);
        var compact = xaml.Substring(compactStart, compactEnd - compactStart);
        Assert.Contains("MinWindowWidth=\"500\"", compact);
        Assert.Contains("Value=\"LeftCompact\"", compact);
        Assert.Contains("NavigationView.AutoSuggestBox", xaml);
        Assert.Contains("x:Name=\"PaneQuerySearch\"", xaml);
        Assert.DoesNotContain("x:Name=\"PaneSearchItem\"", xaml);
        Assert.DoesNotContain("x:Name=\"PaneSearchHost\"", xaml);
    }

    [Fact]
    public void Minimal_shell_hides_the_pane_and_shows_a_title_bar_menu_button()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml"));
        var minimalStart = xaml.IndexOf("x:Name=\"MinimalPane\"", StringComparison.Ordinal);
        Assert.True(minimalStart >= 0, "MinimalPane visual state is missing.");
        var minimalEnd = xaml.IndexOf("</VisualState>", minimalStart, StringComparison.Ordinal);
        var minimal = xaml.Substring(minimalStart, minimalEnd - minimalStart);
        Assert.Contains("Value=\"LeftMinimal\"", minimal);
        Assert.Contains("x:Name=\"MenuButton\"", xaml);
        Assert.Contains("IsTitleBarAutoPaddingEnabled=\"False\"", xaml);
        var menuIndex = xaml.IndexOf("x:Name=\"MenuButton\"", StringComparison.Ordinal);
        var searchIndex = xaml.IndexOf("x:Name=\"TitleBarSearchButton\"", StringComparison.Ordinal);
        var backIndex = xaml.IndexOf("x:Name=\"BackButton\"", StringComparison.Ordinal);
        var titleIndex = xaml.IndexOf("x:Name=\"AppTitleText\"", StringComparison.Ordinal);
        Assert.True(menuIndex >= 0 && backIndex > menuIndex, "The menu button must sit before the back button.");
        Assert.True(titleIndex > backIndex, "The app title must stay in the left title-bar cluster.");
        Assert.True(searchIndex > titleIndex, "The title-bar search button must sit on the right corner of the bar.");
        var searchBlock = xaml.Substring(searchIndex, Math.Min(280, xaml.Length - searchIndex));
        Assert.Contains("Grid.Column=\"2\"", searchBlock);
        Assert.Contains("NavigationViewMinimalContentMargin", xaml);
        Assert.Contains("0,0,0,0", xaml);
        Assert.Contains("x:Name=\"AppTitleText\"", xaml);
        Assert.Contains("TextTrimming=\"CharacterEllipsis\"", xaml);
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml.cs"));
        Assert.Contains("ShowsTitleBarLogo", code);
        Assert.Contains("TitleBarLeftColumn.Width", code);
        Assert.Contains("TitleBarMiddleColumn.Width", code);
    }

    [Fact]
    public void Shell_applies_minimal_and_compact_pane_modes_from_window_width()
    {
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml.cs"));
        Assert.Contains("UsesMinimalPane(windowWidth)", code);
        Assert.Contains("UsesCompactPane(windowWidth)", code);
        Assert.Contains("NavigationViewPaneDisplayMode.LeftMinimal", code);
        Assert.Contains("NavigationViewPaneDisplayMode.LeftCompact", code);
        Assert.Contains("NavigationViewPaneDisplayMode.Left", code);
        Assert.Contains("ShowsTitleBarMenuButton", code);
        Assert.Contains("ShowsPaneSearch", code);
        Assert.Contains("NavView.AutoSuggestBox", code);
        Assert.DoesNotContain("AppTitleText.Visibility = ShellLayout.UsesMinimalPane", code);
        Assert.DoesNotContain("PaneSearchItem", code);
        Assert.DoesNotContain("MoveSearchHost", code);
    }

    [Fact]
    public void Mobile_shell_pulls_content_up_by_twenty_pixels_for_the_winui_gap()
    {
        Assert.Equal(-20, ShellLayout.MobileContentTopMargin);
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml.cs"));
        Assert.Contains("DevicePlatform.IsDesktop", code);
        Assert.Contains("ShellLayout.MobileContentTopMargin", code);
        Assert.Contains("ContentFrame.Margin", code);
        Assert.DoesNotContain("ContentHost.Margin", code);
    }

    [Fact]
    public void Compact_option_cards_hide_toggle_labels_and_stack_combo_boxes_below_copy()
    {
        var toggle = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "NotificationToggleOption.xaml.cs"));
        var choice = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "NotificationChoiceOption.xaml.cs"));
        var pin = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "LabeledToggleSwitch.xaml.cs"));
        var customize = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "CustomizeOptionCard.xaml.cs"));
        var navigate = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "NotificationNavigateOption.xaml"));

        Assert.Contains("SettingsLayout.HidesToggleLabels", toggle);
        Assert.Contains("SettingsLayout.StacksControlBelowCopy", toggle);
        Assert.Contains("SettingsLayout.StacksChoiceBelowCopy", choice);
        Assert.Contains("SettingsLayout.HidesToggleLabels", pin);
        Assert.Contains("SettingsLayout.HidesToggleLabels", customize);
        Assert.DoesNotContain("SettingsLayout", navigate);
    }

    [Fact]
    public void Mobile_add_device_opens_windows_bluetooth_settings()
    {
        Assert.True(AddDeviceLaunch.OpensWindowsBluetoothSettings(isDesktop: false));
        Assert.False(AddDeviceLaunch.OpensWindowsBluetoothSettings(isDesktop: true));
        var devices = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DevicesViewModel.cs"));
        Assert.Contains("AddDeviceLaunch.OpensWindowsBluetoothSettings", devices);
        Assert.Contains("WindowsBluetoothSettingsLauncher.OpenAsync", devices);
    }

    [Fact]
    public void Dialogs_center_on_mobile_with_capped_width_and_without_dialog_minmax()
    {
        var chrome = File.ReadAllText(Path.Combine(FindUwpRoot(), "Helpers", "GadgetDialogChrome.cs"));
        var dialogXaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "GadgetContentDialog.xaml"));
        var dialogService = File.ReadAllText(Path.Combine(FindUwpRoot(), "Services", "DialogService.cs"));
        var devices = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml.cs"));

        Assert.Contains("FullSizeDesired=\"False\"", dialogXaml);
        Assert.Contains("VerticalAlignment=\"Center\"", dialogXaml);
        Assert.Contains("HorizontalAlignment=\"Center\"", dialogXaml);
        Assert.Contains("ContentDialogMaxWidth", dialogXaml);
        Assert.Contains("ContentDialogMinWidth", dialogXaml);
        Assert.Contains("DialogLayout.ResolveMaxWidth", chrome);
        Assert.Contains("DialogLayout.ResolveMinWidth", chrome);
        Assert.Contains("DevicePlatform.IsDesktop", chrome);
        Assert.DoesNotContain(".MinWidth", chrome);
        Assert.DoesNotContain(".MaxWidth", chrome);
        Assert.DoesNotContain(".Width =", chrome);
        Assert.Contains("GadgetContentDialog", dialogService);
        Assert.Contains("GadgetDialogChrome.PrepareForShow", dialogService);
        Assert.Contains("GadgetContentDialog", devices);
        Assert.Contains("GadgetDialogChrome.PrepareForShow", devices);
        Assert.DoesNotContain("new ContentDialog", dialogService);
        Assert.DoesNotContain("new ContentDialog", devices);
    }

    [Fact]
    public void Settings_page_scrolls_and_compacts_below_the_desktop_minimum_width()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "AboutPage.xaml"));
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "AboutPage.xaml.cs"));
        var chrome = File.ReadAllText(Path.Combine(FindUwpRoot(), "Helpers", "CompactOptionChrome.cs"));
        Assert.Contains("<ScrollViewer", xaml);
        Assert.Contains("SettingsLayout.HidesToggleLabels", code);
        Assert.Contains("SettingsLayout.StacksChoiceBelowCopy", code);
        Assert.Contains("SettingsLayout.StacksControlBelowCopy", code);
        Assert.Contains("OnContent", code);
        Assert.Contains("HorizontalAlignment.Stretch", chrome);
        Assert.Contains("BackgroundToggle", code);
        Assert.Contains("StackControlBelowCopy", code);
    }

    [Fact]
    public void Home_listing_chains_header_scroll_when_the_viewport_is_short_or_minimal_width()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml"));
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml.cs"));
        var layout = File.ReadAllText(Path.Combine(FindUwpRoot(), "..", "NokiaGadgets.Core", "ListingLayout.cs"));
        Assert.Contains("x:Name=\"ListingPageScroll\"", xaml);
        Assert.Contains("ChainsHeaderWithListing", code);
        Assert.Contains("windowWidth < DeviceListBreakpoint", layout);
        Assert.Contains("ShortListingViewport", xaml);
        Assert.Contains("TallListingViewport", xaml);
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

    private static string FindRuntimeRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp.Runtime");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp.Runtime folder was not found.");
    }
}
