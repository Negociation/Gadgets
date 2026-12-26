using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class RootShellNavigationTests
{
    [Fact]
    public void Side_menu_shell_is_separate_from_pre_wizard_and_full_screen_wizard()
    {
        Assert.True(RootShellNavigation.IsRootShell(NavigationRouteNames.AppShell));
        Assert.True(RootShellNavigation.IsRootShell(NavigationRouteNames.PreWizard));
        Assert.True(RootShellNavigation.IsRootShell(NavigationRouteNames.Wizard));
        Assert.False(RootShellNavigation.IsAppShellContent(NavigationRouteNames.PreWizard));
        Assert.False(RootShellNavigation.IsAppShellContent(NavigationRouteNames.Wizard));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.Devices));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.Settings));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.Device));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.AddDevice));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.PairingError));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.PairingReset));
        Assert.True(RootShellNavigation.IsAppShellContent(NavigationRouteNames.Debug));
    }

    [Fact]
    public void Cold_start_with_wizard_arguments_opens_the_pre_wizard_shell()
    {
        Assert.Equal(
            NavigationRouteNames.PreWizard,
            RootShellNavigation.InitialRootRoute("wizard=60:F4:3A:B4:9A:6F"));
    }

    [Fact]
    public void Cold_start_without_wizard_arguments_opens_the_side_menu_shell()
    {
        Assert.Equal(NavigationRouteNames.AppShell, RootShellNavigation.InitialRootRoute(null));
        Assert.Equal(NavigationRouteNames.AppShell, RootShellNavigation.InitialRootRoute(""));
        Assert.Equal(
            NavigationRouteNames.AppShell,
            RootShellNavigation.InitialRootRoute("device=60:F4:3A:B4:9A:6F"));
    }

    [Fact]
    public void Pre_wizard_hands_off_to_the_full_screen_wizard_shell()
    {
        Assert.Equal(NavigationRouteNames.Wizard, RootShellNavigation.AfterPreWizard());
    }

    [Fact]
    public void Leaving_or_completing_the_wizard_returns_to_the_side_menu_shell()
    {
        Assert.Equal(NavigationRouteNames.AppShell, RootShellNavigation.AfterLeavingWizard());
    }
}
