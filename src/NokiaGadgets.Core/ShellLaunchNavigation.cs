namespace NokiaGadgets.Core;

public static class ShellLaunchNavigation
{
    public static bool OpensPreWizard(string? arguments)
    {
        return !string.IsNullOrWhiteSpace(WizardLaunchUri.DeviceIdFromPending(arguments));
    }

    public static string InitialContentRoute(string? arguments)
    {
        return NavigationRouteNames.Devices;
    }
}
