using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class SharedGattAttachPolicyTests
{
    [Fact]
    public void Modern_mobile_reads_battery_from_the_gatt_session_windows_already_holds()
    {
        Assert.True(DeviceHubProxyPolicy.ShouldAttachOpenGatt(
            useModernClient: true,
            isConnected: true,
            currentBattery: null));
    }

    [Fact]
    public void Shared_gatt_attach_stays_off_when_the_device_is_disconnected()
    {
        Assert.False(DeviceHubProxyPolicy.ShouldAttachOpenGatt(
            useModernClient: true,
            isConnected: false,
            currentBattery: null));
    }

    [Fact]
    public void Shared_gatt_attach_skips_a_device_that_already_has_battery()
    {
        Assert.False(DeviceHubProxyPolicy.ShouldAttachOpenGatt(
            useModernClient: true,
            isConnected: true,
            currentBattery: 64));
    }

    [Fact]
    public void Legacy_toggle_keeps_the_owned_gatt_read()
    {
        Assert.False(DeviceHubProxyPolicy.ShouldAttachOpenGatt(
            useModernClient: false,
            isConnected: true,
            currentBattery: null));
        Assert.False(DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient: false));
    }

    [Fact]
    public void Modern_mobile_still_skips_the_exclusive_gaia_serial_socket()
    {
        Assert.True(DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient: true));
    }

    [Fact]
    public void Scanner_attaches_the_open_gatt_on_modern_mobile_without_holding_the_session()
    {
        var scanner = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtBluetoothScanner.cs"));
        var reader = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtSharedGattBatteryReader.cs"));

        Assert.Contains("ShouldAttachOpenGatt", scanner);
        Assert.Contains("WinRtSharedGattBatteryReader", scanner);
        Assert.Contains("shared.Percent", scanner);
        Assert.Contains("BluetoothConnectionStatus.Connected", reader);
        Assert.Contains("BluetoothCacheMode.Cached", reader);
        Assert.DoesNotContain("MaintainConnection", reader);
        Assert.DoesNotContain("HoldConnectionAsync", reader);
        Assert.DoesNotContain("GattSession", reader);
    }

    private static string FindRuntimeRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp.Runtime");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp.Runtime");
    }
}
