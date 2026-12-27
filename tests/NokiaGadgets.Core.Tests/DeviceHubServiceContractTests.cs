using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHubServiceContractTests
{
    [Fact]
    public void Legacy_service_accepts_device_hub_and_rejects_our_aumid()
    {
        Assert.True(DeviceHubServiceContract.AcceptsClient(
            "NokiaCorporation.DeviceHub_8wekyb3d8bbwe!App",
            modernEnabled: false));
        Assert.False(DeviceHubServiceContract.AcceptsClient(
            ModernGadgetsPreference.ModernAumid,
            modernEnabled: false));
    }

    [Fact]
    public void Modern_toggle_accepts_our_aumid_and_leaves_device_hub_behind()
    {
        Assert.True(DeviceHubServiceContract.AcceptsClient(
            ModernGadgetsPreference.ModernAumid,
            modernEnabled: true));
        Assert.False(DeviceHubServiceContract.AcceptsClient(
            "NokiaCorporation.DeviceHub_8wekyb3d8bbwe!App",
            modernEnabled: true));
    }

    [Fact]
    public void Empty_client_id_is_rejected_on_either_side()
    {
        Assert.False(DeviceHubServiceContract.AcceptsClient(null, modernEnabled: false));
        Assert.False(DeviceHubServiceContract.AcceptsClient(" ", modernEnabled: true));
    }

    [Fact]
    public void Toggle_on_publishes_battery_and_state_into_the_app_drop_folder()
    {
        Assert.False(DeviceHubServiceContract.ShouldPublishDrop(modernEnabled: false));
        Assert.True(DeviceHubServiceContract.ShouldPublishDrop(modernEnabled: true));
        Assert.Equal(ModernGadgetsPreference.DropFolderName, DeviceHubServiceContract.DropFolderName);
        Assert.Equal(LocalSettingsConstants.ModernGadgetsEnabledFileName, DeviceHubServiceContract.ToggleFileName);
    }

    [Fact]
    public void Formatted_device_file_round_trips_battery_charging_and_connected_state()
    {
        var payload = DeviceHubServiceContract.FormatDeviceFile(
            bluetoothAddress: "F0:65:DD:8F:EE:F5",
            name: "Nokia BH-121",
            isConnected: true,
            batteryPercent: 40,
            isCharging: true);

        var parsed = DeviceHubDeviceFile.TryParse(payload);

        Assert.NotNull(parsed);
        Assert.Equal("F0:65:DD:8F:EE:F5", parsed!.BluetoothAddress);
        Assert.Equal("Nokia BH-121", parsed.Name);
        Assert.True(parsed.IsConnected);
        Assert.Equal(40, parsed.BatteryPercent);
        Assert.True(parsed.IsCharging);
    }

    [Fact]
    public void Modern_toggle_resolves_launch_to_our_aumid()
    {
        Assert.Equal(
            "NokiaCorporation.DeviceHub_8wekyb3d8bbwe!App",
            DeviceHubServiceContract.ResolveLaunchAumid(
                modernEnabled: false,
                discoveredLegacyAumid: "NokiaCorporation.DeviceHub_8wekyb3d8bbwe!App"));
        Assert.Equal(
            ModernGadgetsPreference.ModernAumid,
            DeviceHubServiceContract.ResolveLaunchAumid(
                modernEnabled: true,
                discoveredLegacyAumid: "NokiaCorporation.DeviceHub_8wekyb3d8bbwe!App"));
    }

    [Fact]
    public void Phone_paths_point_at_the_live_oem_service_and_our_local_state()
    {
        Assert.Equal(
            @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\Service\update2\NokCgSvc.dll",
            DeviceHubServiceContract.OemServiceDllPath);
        Assert.Equal(
            @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\Devices\",
            DeviceHubServiceContract.OemDevicesFolder);
        Assert.Equal(
            @"C:\Data\Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState",
            DeviceHubServiceContract.ModernLocalStateFolder);
        Assert.Equal(
            @"C:\Data\Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState\modern-gadgets.txt",
            DeviceHubServiceContract.ModernTogglePath);
        Assert.Equal(
            @"C:\Data\Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState\devicehub-drop",
            DeviceHubServiceContract.ModernDropFolder);
        Assert.Equal(
            @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets",
            DeviceHubServiceContract.MailboxFolder);
        Assert.Equal(
            @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets\modern-gadgets.txt",
            DeviceHubServiceContract.MailboxTogglePath);
        Assert.Equal(
            @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets\devicehub-drop",
            DeviceHubServiceContract.MailboxDropFolder);
        Assert.Equal(
            @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\nokia-gadgets-patch.log",
            DeviceHubServiceContract.PatchLogPath);
        Assert.DoesNotContain(@"\\", DeviceHubServiceContract.ModernTogglePath.Substring(2));
        Assert.DoesNotContain(@"\\", DeviceHubServiceContract.ModernDropFolder.Substring(2));
        Assert.DoesNotContain(@"\\", DeviceHubServiceContract.MailboxTogglePath.Substring(2));
    }

    [Fact]
    public void Drop_reader_uses_the_mailbox_when_local_state_has_no_files()
    {
        var root = Path.Combine(Path.GetTempPath(), "nokia-gadgets-mailbox-" + Guid.NewGuid().ToString("N"));
        var local = Path.Combine(root, "local");
        var mailbox = Path.Combine(root, "mailbox");
        Directory.CreateDirectory(mailbox);
        File.WriteAllText(
            Path.Combine(mailbox, "264320299560693"),
            "eventname|btdeviceevent\nname|Nokia BH-121\nbtaddress|F0:65:DD:8F:EE:F5\nstate|BDS_CONNECTED\nbatterylevel|81\nchargingstatus|0\n");

        try
        {
            var files = DeviceHubDropCopy.ReadParsed(local, mailbox);
            Assert.Single(files);
            Assert.Equal("F0:65:DD:8F:EE:F5", files[0].BluetoothAddress);
            Assert.Equal(81, files[0].BatteryPercent);
            Assert.True(files[0].IsConnected);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void Drop_copy_runs_only_when_the_modern_toggle_is_on()
    {
        var root = Path.Combine(Path.GetTempPath(), "nokia-gadgets-drop-" + Guid.NewGuid().ToString("N"));
        var oem = Path.Combine(root, "oem");
        var drop = Path.Combine(root, "drop");
        Directory.CreateDirectory(oem);
        File.WriteAllText(
            Path.Combine(oem, "264320299560693"),
            "eventname|btdeviceevent\nname|Nokia BH-121\nbtaddress|F0:65:DD:8F:EE:F5\nstate|BDS_CONNECTED\nbatterylevel|40\nchargingstatus|1\n");

        try
        {
            Assert.Equal(0, DeviceHubDropCopy.CopyIfModern(oem, drop, modernEnabled: false));
            Assert.False(Directory.Exists(drop));

            Assert.Equal(1, DeviceHubDropCopy.CopyIfModern(oem, drop, modernEnabled: true));
            var parsed = DeviceHubDeviceFile.TryParse(File.ReadAllText(Path.Combine(drop, "264320299560693")));
            Assert.NotNull(parsed);
            Assert.Equal(40, parsed!.BatteryPercent);
            Assert.True(parsed.IsConnected);
            Assert.True(parsed.IsCharging);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
