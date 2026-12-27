namespace NokiaGadgets.Core.Tests;

public sealed class DeviceOptionCompactLayoutTests
{
    [Fact]
    public void Device_overview_option_boxes_stack_and_stretch_controls_below_the_desktop_minimum()
    {
        var page = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DeviceDetailPage.xaml"));
        var card = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Controls", "DeviceOverviewOptionCard.xaml.cs"));
        var cardXaml = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Controls", "DeviceOverviewOptionCard.xaml"));

        Assert.Contains("DeviceOverviewOptionCard", page);
        Assert.Contains("ConnectClicked=\"InlineConnectButton_Click\"", page);
        Assert.Contains("PlayClicked=\"InlinePlayAlertButton_Click\"", page);
        Assert.Contains("PinToggled=\"InlinePinToggle_Toggled\"", page);
        Assert.Contains("SettingsLayout.StacksControlBelowCopy", card);
        Assert.Contains("CompactOptionChrome.StackControlBelowCopy", card);
        Assert.Contains("HorizontalAlignment=\"Stretch\"", cardXaml);
        var chrome = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Helpers", "CompactOptionChrome.cs"));
        Assert.Contains("HorizontalAlignment.Stretch", chrome);
    }

    [Fact]
    public void Device_section_boxes_stack_play_customize_and_equalizer_buttons_when_compact()
    {
        var page = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DeviceDetailPage.xaml"));
        var detail = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DeviceDetailPage.xaml.cs"));
        var customize = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Controls", "CustomizeOptionCard.xaml.cs"));
        var equalizer = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Views", "DeviceDetailPage.Customize.cs"));

        Assert.Contains("FindPlaySoundDescription", page);
        Assert.Contains("FindPlaySoundButton", page);
        Assert.Contains("CompactOptionChrome.StackControlBelowCopy", detail);
        Assert.Contains("FindPlaySoundDescription", detail);
        Assert.Contains("SettingsLayout.StacksControlBelowCopy", customize);
        Assert.Contains("ActionButton", customize);
        Assert.Contains("ApplyButton", customize);
        Assert.Contains("HorizontalAlignment.Stretch", customize);
        Assert.Contains("HorizontalAlignment.Stretch", equalizer);
        Assert.Contains("StacksControlBelowCopy", equalizer);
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
