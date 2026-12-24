namespace NokiaGadgets.Core.Tests;

public sealed class JblEqualizerUiTests
{
    [Fact]
    public void Jbl_equalizer_advanced_graph_uses_the_expandable_box()
    {
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.Customize.cs"));
        Assert.Contains("CreateJblEqualizerAdvancedBox", code);
        Assert.Contains("NativeEqualizerGraph.MaxGraphWidth", code);
        Assert.Contains("NativeEqualizerGraph.LayoutForFamily", code);
        Assert.Contains("NativeEqualizerGraph.BandIndexFromX", code);
        Assert.Contains("new Viewbox", code);
        Assert.Contains("Stretch.Uniform", code);
        Assert.Contains("CustomizeJblEqualizerAdvanced", code);
        Assert.Contains("ExpandableBox", code);

        var detail = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "JblControlDetailViewModel.cs"));
        Assert.Contains("StartPartyBoxHeartbeat", detail);
        Assert.Contains("JblPartyBoxProtocol.Heartbeat", detail);
    }

    [Fact]
    public void Manifest_allows_the_jbl_control_gatt_service()
    {
        var manifest = File.ReadAllText(Path.Combine(FindUwpRoot(), "Package.appxmanifest"));
        Assert.Contains("65786365-6C70-6F69-6E74-2E636F6D0000", manifest, StringComparison.OrdinalIgnoreCase);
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
