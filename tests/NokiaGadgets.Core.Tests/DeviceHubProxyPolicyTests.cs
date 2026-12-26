using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHubProxyPolicyTests
{
    [Fact]
    public void Modern_mobile_never_opens_an_exclusive_gaia_serial_socket()
    {
        Assert.True(DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient: true));
    }

    [Fact]
    public void Legacy_toggle_keeps_the_local_radio_read()
    {
        Assert.False(DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient: false));
    }

    [Fact]
    public void Scanner_skips_gaia_and_reads_shared_gatt_when_the_modern_mobile_client_is_on()
    {
        var scanner = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtBluetoothScanner.cs"));

        var dropIndex = scanner.IndexOf("WinRtDeviceHubDropReader.ReadAsync", StringComparison.Ordinal);
        var classicIndex = scanner.IndexOf("CollectClassicAsync", StringComparison.Ordinal);
        var ownedGattIndex = scanner.IndexOf("await ReadGattBatteryAsync", StringComparison.Ordinal);
        var sharedGattIndex = scanner.IndexOf("ReadSharedGattBatteryAsync", StringComparison.Ordinal);
        var fallbackIndex = scanner.IndexOf("ShouldFallbackClassicRfcomm", StringComparison.Ordinal);

        Assert.True(dropIndex >= 0, "Scanner must read the Device Hub drop.");
        Assert.True(classicIndex > dropIndex, "Drop must be read before the classic scan.");
        Assert.Contains("DeviceHubProxyPolicy.ShouldSkipLocalRadioRead", scanner);
        Assert.Contains("DeviceHubProxyPolicy.ShouldAttachOpenGatt", scanner);
        Assert.True(ownedGattIndex >= 0 && sharedGattIndex >= 0 && fallbackIndex >= 0);
        Assert.Contains("skipLocalRadio", scanner.Substring(Math.Max(0, ownedGattIndex - 220), 220));
        Assert.Contains("connected && !skipLocalRadio", scanner);
        Assert.DoesNotContain("ShouldSkipLocalRadioRead(useModernClient, address, dropFiles)", scanner);
        Assert.DoesNotContain("await _classicBattery.ReadPercentAsync(address)", scanner);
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
