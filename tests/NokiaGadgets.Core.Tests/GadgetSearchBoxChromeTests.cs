using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class GadgetSearchBoxChromeTests
{
    [Fact]
    public void Search_query_box_uses_the_sidebar_chrome_at_ninety_percent_opacity()
    {
        Assert.Equal(0.9, GadgetSearchBoxChrome.Opacity);
        Assert.Equal(32, GadgetSearchBoxChrome.Height);
        Assert.Equal(4, GadgetSearchBoxChrome.CornerRadius);
        Assert.Equal("#33FFFFFF", GadgetSearchBoxChrome.Background);
        Assert.Equal("#55FFFFFF", GadgetSearchBoxChrome.BorderBrush);
        Assert.Equal(1, GadgetSearchBoxChrome.BorderThickness);
        Assert.Equal(320, GadgetSearchBoxChrome.TitleBarWidth);
    }

    [Fact]
    public void Shell_keeps_the_gadget_search_box_in_the_title_bar_and_uses_navigation_view_query_search_in_the_pane()
    {
        var shell = File.ReadAllText(Path.Combine(FindUwpRoot(), "ShellPage.xaml"));
        Assert.Contains("xmlns:controls=\"using:NokiaGadgets.Uwp.Controls\"", shell);
        Assert.Contains("<controls:GadgetSearchBox", shell);
        Assert.Contains("NavigationView.AutoSuggestBox", shell);
        Assert.Contains("<AutoSuggestBox", shell);
        Assert.Contains("x:Name=\"PaneQuerySearch\"", shell);
    }

    [Fact]
    public void Gadget_search_box_control_replicates_the_sidebar_query_layout()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Controls", "GadgetSearchBox.xaml"));
        Assert.Contains("Opacity=\"0.9\"", xaml);
        Assert.Contains("Height=\"32\"", xaml);
        Assert.Contains("CornerRadius=\"4\"", xaml);
        Assert.Contains("Background=\"#33FFFFFF\"", xaml);
        Assert.Contains("BorderBrush=\"#55FFFFFF\"", xaml);
        Assert.Contains("QueryIcon=\"Find\"", xaml);
        Assert.Contains("x:Name=\"QueryBox\"", xaml);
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
