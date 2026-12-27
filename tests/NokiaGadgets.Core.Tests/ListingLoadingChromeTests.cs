namespace NokiaGadgets.Core.Tests;

public sealed class ListingLoadingChromeTests
{
    [Fact]
    public void Home_listing_shows_a_spinner_while_refresh_is_running()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DevicesPage.xaml"));
        var viewModel = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DevicesViewModel.cs"));

        Assert.Contains("x:Name=\"ListingRefreshRing\"", xaml);
        Assert.Contains("ViewModel.IsRefreshing", xaml);
        Assert.Contains("ProgressRing", xaml);
        Assert.Contains("IsRefreshing", viewModel);
        Assert.Contains("ScrollViewer.VerticalScrollMode=\"Enabled\"", xaml);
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
