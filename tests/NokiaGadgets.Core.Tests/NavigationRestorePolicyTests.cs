using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NavigationRestorePolicyTests
{
    [Fact]
    public void Terminated_launch_restores_the_last_device_page()
    {
        Assert.True(NavigationRestorePolicy.ShouldRestore(NavigationRestorePolicy.Terminated));
        Assert.False(NavigationRestorePolicy.ShouldRestore(NavigationRestorePolicy.ClosedByUser));
        Assert.False(NavigationRestorePolicy.ShouldRestore(NavigationRestorePolicy.NotRunning));
    }

    [Fact]
    public void Fresh_launch_clears_the_saved_navigation_state()
    {
        Assert.True(NavigationRestorePolicy.ShouldClear(NavigationRestorePolicy.ClosedByUser));
        Assert.True(NavigationRestorePolicy.ShouldClear(NavigationRestorePolicy.NotRunning));
        Assert.False(NavigationRestorePolicy.ShouldClear(NavigationRestorePolicy.Terminated));
        Assert.False(NavigationRestorePolicy.ShouldClear(NavigationRestorePolicy.Running));
    }
}
