using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ShellLaunchNavigationTests
{
    [Fact]
    public void Cold_start_with_wizard_arguments_opens_the_pre_wizard_first()
    {
        Assert.Equal(
            NavigationRouteNames.PreWizard,
            RootShellNavigation.InitialRootRoute("wizard=60:F4:3A:B4:9A:6F"));
        Assert.True(ShellLaunchNavigation.OpensPreWizard("wizard=60:F4:3A:B4:9A:6F"));
    }

    [Fact]
    public void Cold_start_without_wizard_arguments_opens_the_home_listing_inside_the_side_menu_shell()
    {
        Assert.Equal(NavigationRouteNames.AppShell, RootShellNavigation.InitialRootRoute(null));
        Assert.Equal(NavigationRouteNames.Devices, ShellLaunchNavigation.InitialContentRoute(null));
        Assert.Equal(NavigationRouteNames.Devices, ShellLaunchNavigation.InitialContentRoute(""));
        Assert.Equal(NavigationRouteNames.Devices, ShellLaunchNavigation.InitialContentRoute("device=60:F4:3A:B4:9A:6F"));
        Assert.False(ShellLaunchNavigation.OpensPreWizard("device=60:F4:3A:B4:9A:6F"));
    }
}
