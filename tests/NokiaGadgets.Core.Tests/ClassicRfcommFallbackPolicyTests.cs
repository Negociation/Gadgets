using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class ClassicRfcommFallbackPolicyTests
{
    [Fact]
    public void Fallback_runs_when_a_connected_classic_still_has_no_battery()
    {
        Assert.True(DeviceHubProxyPolicy.ShouldFallbackClassicRfcomm(
            isConnected: true,
            currentBattery: null));
    }

    [Fact]
    public void Fallback_skips_a_device_that_already_has_battery()
    {
        Assert.False(DeviceHubProxyPolicy.ShouldFallbackClassicRfcomm(
            isConnected: true,
            currentBattery: 40));
    }

    [Fact]
    public void Fallback_skips_a_disconnected_device()
    {
        Assert.False(DeviceHubProxyPolicy.ShouldFallbackClassicRfcomm(
            isConnected: false,
            currentBattery: null));
    }

    [Fact]
    public void Modern_mobile_still_skips_exclusive_serial_during_the_first_scan()
    {
        Assert.True(DeviceHubProxyPolicy.ShouldSkipLocalRadioRead(useModernClient: true));
    }

    [Fact]
    public void Scanner_fills_classic_battery_after_the_oem_file_merge()
    {
        var scanner = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtBluetoothScanner.cs"));
        var reader = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtClassicBatteryReader.cs"));

        var mergeIndex = scanner.IndexOf("DeviceHubBatteryMerge.Apply", StringComparison.Ordinal);
        var fallbackIndex = scanner.IndexOf("ShouldFallbackClassicRfcomm", StringComparison.Ordinal);

        Assert.True(mergeIndex >= 0, "Scanner must merge Device Hub files.");
        Assert.True(fallbackIndex > mergeIndex, "Classic RFCOMM fallback must run after the OEM merge.");
        Assert.Contains("ClassicBatteryRfcomm.ShouldQuery", scanner);
        Assert.Contains("BtaapBattery.CreateReadRequest", reader);
        Assert.Contains("BtaapBattery.TryReadPercent", reader);
        Assert.Contains("GaiaBattery.CreateReadRequest", reader);
        Assert.Contains("TimeSpan.FromSeconds(8)", reader);
        Assert.Contains("ClassicBatteryRfcomm.ServiceIdsFor", reader);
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
