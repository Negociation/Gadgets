using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NavigationDestinationTests
{
    [Fact]
    public void Root_and_shell_destinations_keep_stable_numeric_ids()
    {
        Assert.Equal(0, (int)NavigationDestination.AppShell);
        Assert.Equal(1, (int)NavigationDestination.PreWizard);
        Assert.Equal(2, (int)NavigationDestination.Wizard);
        Assert.Equal(10, (int)NavigationDestination.Devices);
        Assert.Equal(11, (int)NavigationDestination.Settings);
        Assert.Equal(12, (int)NavigationDestination.Device);
        Assert.Equal(13, (int)NavigationDestination.AddDevice);
        Assert.Equal(14, (int)NavigationDestination.PairingError);
        Assert.Equal(15, (int)NavigationDestination.PairingReset);
        Assert.Equal(16, (int)NavigationDestination.Debug);
    }
}
