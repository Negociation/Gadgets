using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class AddDeviceLaunchTests
{
    [Fact]
    public void Mobile_add_device_opens_the_system_bluetooth_settings()
    {
        Assert.True(AddDeviceLaunch.OpensWindowsBluetoothSettings(isDesktop: false));
    }

    [Fact]
    public void Desktop_add_device_keeps_the_in_app_pairing_page()
    {
        Assert.False(AddDeviceLaunch.OpensWindowsBluetoothSettings(isDesktop: true));
    }
}
