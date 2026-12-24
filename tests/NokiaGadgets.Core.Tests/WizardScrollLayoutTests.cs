using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class WizardScrollLayoutTests
{
    [Fact]
    public void Extended_wizard_form_on_the_right_scrolls_when_the_window_is_short()
    {
        var xaml = ReadWizardXaml("DeviceWizardPage.xaml");

        Assert.Contains("x:Name=\"ExtendedFormScroll\"", xaml);
        Assert.Contains("VerticalScrollBarVisibility=\"Auto\"", Slice(xaml, "ExtendedFormScroll", "ExtendedBusyRing"));
        Assert.Contains("VerticalScrollMode=\"Enabled\"", Slice(xaml, "ExtendedFormScroll", "ExtendedBusyRing"));
        Assert.True(
            IndexOf(xaml, "ExtendedFormScroll") < IndexOf(xaml, "ExtendedTextPanel"),
            "The right-hand form must live inside the scroll viewer.");
        Assert.True(
            IndexOf(xaml, "ExtendedButtonRow") > IndexOf(xaml, "ExtendedFormScroll"),
            "Wizard actions stay outside the form scroll so they remain reachable.");
    }

    [Fact]
    public void Compact_wizard_body_scrolls_when_the_window_is_short()
    {
        var xaml = ReadWizardXaml("DeviceWizardPage.xaml");

        Assert.Contains("x:Name=\"CompactContentScroll\"", xaml);
        Assert.Contains("VerticalScrollBarVisibility=\"Auto\"", Slice(xaml, "CompactContentScroll", "CompactButtonRow"));
        Assert.Contains("VerticalScrollMode=\"Enabled\"", Slice(xaml, "CompactContentScroll", "CompactButtonRow"));
        Assert.True(IndexOf(xaml, "CompactContentScroll") < IndexOf(xaml, "CompactImage"));
        Assert.True(IndexOf(xaml, "CompactIconPickerHost") < IndexOf(xaml, "CompactButtonRow"));
        Assert.True(
            IndexOf(xaml, "CompactButtonRow") > IndexOf(xaml, "CompactContentScroll"),
            "Compact actions stay outside the body scroll.");
    }

    [Fact]
    public void Pre_wizard_landing_scrolls_when_the_window_is_short()
    {
        var xaml = ReadWizardXaml("PreWizardPage.xaml");

        Assert.Contains("x:Name=\"LandingScroll\"", xaml);
        Assert.Contains("VerticalScrollBarVisibility=\"Auto\"", xaml);
        Assert.Contains("VerticalScrollMode=\"Enabled\"", xaml);
        Assert.True(IndexOf(xaml, "LandingScroll") < IndexOf(xaml, "LandingImage"));
    }

    [Fact]
    public void Shared_device_wizard_page_covers_every_accessory_wizard()
    {
        Assert.True(WizardLayout.ScrollsFormWhenViewportIsShort);
        Assert.Contains("DeviceWizardPage", File.ReadAllText(Path.Combine(FindUwpRoot(), "Services", "NavigatorService.cs")));
    }

    private static string Slice(string xaml, string startName, string endName)
    {
        var start = IndexOf(xaml, startName);
        var end = IndexOf(xaml, endName);
        Assert.True(end > start, startName + " -> " + endName);
        return xaml.Substring(start, end - start);
    }

    private static int IndexOf(string xaml, string value)
    {
        var index = xaml.IndexOf(value, StringComparison.Ordinal);
        Assert.True(index >= 0, value);
        return index;
    }

    private static string ReadWizardXaml(string fileName)
    {
        return File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", fileName));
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

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp");
    }
}
