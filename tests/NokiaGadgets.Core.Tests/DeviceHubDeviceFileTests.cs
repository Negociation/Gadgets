using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHubDeviceFileTests
{
    private const string Bh121Dump =
        "eventname|btdeviceevent\n" +
        "name|Nokia BH-121\n" +
        "btaddress|F0:65:DD:8F:EE:F5\n" +
        "state|BDS_PAIRED\n" +
        "cod|0\n" +
        "kuikkabtdevice|1\n" +
        "batterylevel|40\n" +
        "chargingstatus|0\n";

    [Fact]
    public void Parses_bh121_battery_written_by_the_oem_service()
    {
        var parsed = DeviceHubDeviceFile.TryParse(Bh121Dump);

        Assert.NotNull(parsed);
        Assert.Equal("F0:65:DD:8F:EE:F5", parsed!.BluetoothAddress);
        Assert.Equal("Nokia BH-121", parsed.Name);
        Assert.Equal(40, parsed.BatteryPercent);
        Assert.False(parsed.IsCharging);
        Assert.False(parsed.IsConnected);
    }

    [Fact]
    public void Treats_bds_connected_as_connected()
    {
        var parsed = DeviceHubDeviceFile.TryParse(
            "eventname|btdeviceevent\n" +
            "name|Nokia BH-121\n" +
            "btaddress|F0:65:DD:8F:EE:F5\n" +
            "state|BDS_CONNECTED\n" +
            "batterylevel|72\n" +
            "chargingstatus|1\n");

        Assert.NotNull(parsed);
        Assert.True(parsed!.IsConnected);
        Assert.Equal(72, parsed.BatteryPercent);
        Assert.True(parsed.IsCharging);
    }

    [Fact]
    public void Rejects_payload_without_a_bluetooth_address()
    {
        Assert.Null(DeviceHubDeviceFile.TryParse("eventname|btdeviceevent\nname|Nokia BH-121\n"));
    }
}

public sealed class ModernGadgetsPreferenceTests
{
    [Fact]
    public void Defaults_to_legacy_gadgets()
    {
        Assert.False(ModernGadgetsPreference.IsEnabled(null));
        Assert.False(ModernGadgetsPreference.UsesModernClient(isDesktop: false, storedValue: null));
    }

    [Fact]
    public void Desktop_keeps_the_local_monitor_even_if_the_toggle_is_stored()
    {
        Assert.False(ModernGadgetsPreference.UsesModernClient(isDesktop: true, storedValue: true));
    }

    [Fact]
    public void Mobile_uses_the_modern_client_when_the_toggle_is_on()
    {
        Assert.True(ModernGadgetsPreference.UsesModernClient(isDesktop: false, storedValue: true));
        Assert.True(ModernGadgetsPreference.UsesModernClient(isDesktop: false, storedValue: "true"));
    }
}

public sealed class DeviceHubBatteryMergeTests
{
    [Fact]
    public void Modern_mobile_fills_missing_gatt_battery_from_the_oem_device_file()
    {
        var scanned = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: null);
        var files = new[] { DeviceHubDeviceFile.TryParse(
            "eventname|btdeviceevent\nname|Nokia BH-121\nbtaddress|F0:65:DD:8F:EE:F5\nstate|BDS_CONNECTED\nbatterylevel|40\nchargingstatus|1\n")! };

        var merged = DeviceHubBatteryMerge.Apply(new[] { scanned }, files, useModernClient: true);

        Assert.Equal(40, merged[0].BatteryPercent);
        Assert.True(merged[0].IsCharging);
        Assert.True(merged[0].IsConnected);
    }

    [Fact]
    public void Legacy_gadgets_leaves_the_scanned_battery_untouched()
    {
        var scanned = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: null);
        var files = new[] { DeviceHubDeviceFile.TryParse(
            "btaddress|F0:65:DD:8F:EE:F5\nbatterylevel|40\n")! };

        var merged = DeviceHubBatteryMerge.Apply(new[] { scanned }, files, useModernClient: false);

        Assert.Null(merged[0].BatteryPercent);
    }

    [Fact]
    public void Scanner_reads_the_oem_drop_folder_when_modern_gadgets_is_on()
    {
        var scanner = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtBluetoothScanner.cs"));
        var sources = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "BluetoothScanSources.cs"));
        var composition = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtMonitoringComposition.cs"));
        Assert.Contains("_source.ReadDeviceHubAsync", scanner);
        Assert.Contains("_source.Apply(", scanner);
        Assert.Contains("WinRtDeviceHubDropReader.ReadAsync", sources);
        Assert.Contains("DeviceHubBatteryMerge.ApplyAuthoritative", sources);
        Assert.Contains("new DeviceHubBluetoothScanSource()", composition);
        Assert.DoesNotContain("WinRtModernGadgetsSettings", scanner);
        var drop = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtDeviceHubDropReader.cs"));
        var toggle = File.ReadAllText(Path.Combine(FindRuntimeRoot(), "Services", "WinRtModernGadgetsSettings.cs"));
        Assert.Contains("DeviceHubServiceContract.MailboxDropFolder", drop);
        Assert.Contains("DeviceHubDropSelection.ReadNewest", drop);
        Assert.Contains("DeviceHubServiceContract.MailboxTogglePath", toggle);
    }

    [Fact]
    public void Settings_exposes_the_modern_gadgets_toggle_on_mobile()
    {
        var xaml = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "AboutPage.xaml"));
        Assert.Contains("ModernGadgetsToggle", xaml);
        Assert.Contains("ShowsModernGadgetsToggle", xaml);
    }

    [Fact]
    public void Modern_mobile_takes_connected_battery_from_the_oem_file_when_the_scan_missed_the_link()
    {
        var scanned = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: false, batteryPercent: null);
        var files = new[] { DeviceHubDeviceFile.TryParse(
            "eventname|btdeviceevent\nname|Nokia BH-121\nbtaddress|F0:65:DD:8F:EE:F5\nstate|BDS_CONNECTED\nbatterylevel|40\nchargingstatus|1\n")! };

        var merged = DeviceHubBatteryMerge.Apply(new[] { scanned }, files, useModernClient: true);

        Assert.True(merged[0].IsConnected);
        Assert.Equal(40, merged[0].BatteryPercent);
        Assert.True(merged[0].IsCharging);
    }

    [Fact]
    public void Modern_mobile_keeps_the_shared_gatt_battery_when_the_oem_file_has_none()
    {
        var scanned = ConnectedDevice.Create("AA:BB:CC:DD:EE:01", "Generic BLE", isConnected: true, batteryPercent: 73);
        var files = new[] { DeviceHubDeviceFile.TryParse(
            "btaddress|AA:BB:CC:DD:EE:01\nstate|BDS_CONNECTED\n")! };

        var merged = DeviceHubBatteryMerge.Apply(new[] { scanned }, files, useModernClient: true);

        Assert.Equal(73, merged[0].BatteryPercent);
        Assert.True(merged[0].IsConnected);
    }

    [Fact]
    public void Modern_mobile_prefers_the_oem_file_battery_over_a_local_scan_value()
    {
        var scanned = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 81);
        var files = new[] { DeviceHubDeviceFile.TryParse(
            "btaddress|F0:65:DD:8F:EE:F5\nstate|BDS_CONNECTED\nbatterylevel|40\nchargingstatus|1\n")! };

        var merged = DeviceHubBatteryMerge.Apply(new[] { scanned }, files, useModernClient: true);

        Assert.Equal(40, merged[0].BatteryPercent);
        Assert.True(merged[0].IsCharging);
    }

    [Fact]
    public void Modern_mobile_lists_an_oem_drop_device_that_the_windows_scan_missed()
    {
        var files = new[] { DeviceHubDeviceFile.TryParse(
            "eventname|btdeviceevent\nname|Nokia BH-121\nbtaddress|F0:65:DD:8F:EE:F5\nstate|BDS_CONNECTED\nbatterylevel|40\nchargingstatus|0\n")! };

        var merged = DeviceHubBatteryMerge.Apply(Array.Empty<ConnectedDevice>(), files, useModernClient: true);

        Assert.Single(merged);
        Assert.Equal("F0:65:DD:8F:EE:F5", merged[0].BluetoothAddress);
        Assert.Equal("Nokia BH-121", merged[0].Name);
        Assert.True(merged[0].IsConnected);
        Assert.Equal(40, merged[0].BatteryPercent);
    }

    private static string FindUwpRoot()
    {
        return FindSrcRoot("NokiaGadgets.Uwp");
    }

    private static string FindRuntimeRoot()
    {
        return FindSrcRoot("NokiaGadgets.Uwp.Runtime");
    }

    private static string FindSrcRoot(string projectFolder)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", projectFolder);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(projectFolder);
    }
}
