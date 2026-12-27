using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class RfcommCapabilityTests
{
    [Fact]
    public void Mobile_package_declares_the_nokia_vendor_rfcomm_services_used_for_battery()
    {
        var manifest = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));
        var rfcommStart = manifest.IndexOf("bluetooth.rfcomm", StringComparison.Ordinal);
        var rfcommEnd = manifest.IndexOf("bluetooth.genericAttributeProfile", StringComparison.Ordinal);

        Assert.True(rfcommStart >= 0 && rfcommEnd > rfcommStart, "Manifest must declare bluetooth.rfcomm.");
        var rfcomm = manifest.Substring(rfcommStart, rfcommEnd - rfcommStart);

        Assert.Contains("name:serialPort", rfcomm);
        foreach (var uuid in ClassicBatteryRfcomm.VendorServiceIds)
        {
            Assert.Contains("serviceId:" + uuid.ToString().ToUpperInvariant(), rfcomm, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains(
            "serviceId:" + NokiaUuids.HandsFree.ToString().ToUpperInvariant(),
            rfcomm,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Classic_reader_enumerates_advertised_rfcomm_services_before_giving_up()
    {
        var reader = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp.Runtime", "Services", "WinRtClassicBatteryReader.cs"));

        Assert.Contains("GetRfcommServicesAsync", reader);
        Assert.Contains("MatchesAdvertisedService", reader);
        Assert.Contains("BluetoothEncryptionAllowNullAuthentication", reader);
        Assert.Contains("TimeSpan.FromSeconds(8)", reader);
        Assert.DoesNotContain("TimeSpan.FromSeconds(2)", reader);
    }

    [Fact]
    public void Scanner_reads_classic_rfcomm_battery_once_after_the_oem_merge()
    {
        var scanner = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp.Runtime", "Services", "WinRtBluetoothScanner.cs"));
        var collectStart = scanner.IndexOf("private async Task CollectPairedClassicAsync", StringComparison.Ordinal);
        var collectEnd = scanner.IndexOf("private async Task CollectPairedLowEnergyAsync", StringComparison.Ordinal);

        Assert.True(collectStart >= 0 && collectEnd > collectStart);
        var collect = scanner.Substring(collectStart, collectEnd - collectStart);

        Assert.DoesNotContain("ReadPercentAsync", collect);
        Assert.Contains("ReadPercentAsync(device.BluetoothAddress, device.Name)", scanner);
    }

    [Fact]
    public void Hands_free_reader_logs_the_pnp_battery_lookup()
    {
        var reader = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp.Runtime", "Services", "WinRtHandsFreeBatteryReader.cs"));

        Assert.Contains("RuntimeDiagnosticLog.Write", reader);
        Assert.Contains("hands-free", reader);
    }

    private static string RepoFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
