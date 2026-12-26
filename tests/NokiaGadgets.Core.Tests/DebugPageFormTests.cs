namespace NokiaGadgets.Core.Tests;

public sealed class DebugPageFormTests
{
    [Fact]
    public void Shell_declares_a_debug_item_in_the_pane_footer_like_unison()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml"));
        var footerIndex = xaml.IndexOf("FooterMenuItems", StringComparison.Ordinal);
        var debugIndex = xaml.IndexOf("x:Name=\"DebugNavItem\"", StringComparison.Ordinal);
        Assert.True(footerIndex >= 0, "NavigationView footer is missing.");
        Assert.True(debugIndex > footerIndex, "Debug should be declared in the pane footer.");
        Assert.Contains("Tag=\"debug\"", xaml);
        Assert.Contains("Icon=\"Repair\"", xaml);
    }

    [Fact]
    public void Debug_page_shows_a_saveable_live_stream_with_clear()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DebugPage.xaml"));
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DebugPage.xaml.cs"));
        var viewModel = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DebugViewModel.cs"));

        Assert.Contains("<ScrollViewer", xaml);
        Assert.Contains("FontFamily=\"Consolas\"", xaml);
        Assert.Contains("IsTextSelectionEnabled=\"True\"", xaml);
        Assert.Contains("SaveLogCommand", xaml);
        Assert.Contains("ClearLogCommand", xaml);
        Assert.Contains("FileSavePicker", code);
        Assert.Contains("DocumentsLibrary", code);
        Assert.Contains("RuntimeDiagnosticLog", viewModel);
        Assert.Contains("LogText", viewModel);
    }

    [Fact]
    public void Battery_readers_write_scan_gatt_rfcomm_and_oem_merge_into_the_debug_log()
    {
        var scanner = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtBluetoothScanner.cs"));
        var gatt = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtSharedGattBatteryReader.cs"));
        var rfcomm = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtClassicBatteryReader.cs"));
        var drop = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtDeviceHubDropReader.cs"));

        Assert.Contains("RuntimeDiagnosticLog.Write", scanner);
        Assert.Contains("RuntimeDiagnosticLog.Write", gatt);
        Assert.Contains("RuntimeDiagnosticLog.Write", rfcomm);
        Assert.Contains("RuntimeDiagnosticLog.Write", drop);
        Assert.Contains("FormatBytes", rfcomm);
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
