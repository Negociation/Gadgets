namespace NokiaGadgets.Core;

public static class RootShellNavigation
{
    public static bool IsRootShell(string? route)
    {
        return EqualsRoute(route, NavigationRouteNames.AppShell)
            || EqualsRoute(route, NavigationRouteNames.PreWizard)
            || EqualsRoute(route, NavigationRouteNames.Wizard);
    }

    public static bool IsAppShellContent(string? route)
    {
        return EqualsRoute(route, NavigationRouteNames.Devices)
            || EqualsRoute(route, NavigationRouteNames.Settings)
            || EqualsRoute(route, NavigationRouteNames.Device)
            || EqualsRoute(route, NavigationRouteNames.AddDevice)
            || EqualsRoute(route, NavigationRouteNames.PairingError)
            || EqualsRoute(route, NavigationRouteNames.PairingReset)
            || EqualsRoute(route, NavigationRouteNames.Debug);
    }

    public static string InitialRootRoute(string? arguments)
    {
        return ShellLaunchNavigation.OpensPreWizard(arguments)
            ? NavigationRouteNames.PreWizard
            : NavigationRouteNames.AppShell;
    }

    public static string AfterPreWizard()
    {
        return NavigationRouteNames.Wizard;
    }

    public static string AfterLeavingWizard()
    {
        return NavigationRouteNames.AppShell;
    }

    private static bool EqualsRoute(string? route, string expected)
    {
        return string.Equals(route, expected, StringComparison.OrdinalIgnoreCase);
    }
}
