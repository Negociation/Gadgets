using System.Globalization;
using System.Text;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceHubServiceContract
{
    public const string OemServiceDllPath =
        @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\Service\update2\NokCgSvc.dll";

    public const string OemDevicesFolder =
        @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\Devices\";

    public const string MailboxFolder =
        @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets";

    public const string PatchLogPath =
        @"C:\Data\SharedData\OEM\Public\Nokia\DeviceHub\nokia-gadgets-patch.log";

    public const string PhonePackagesRoot =
        @"C:\Data\Users\DefApps\APPDATA\Local\Packages";

    public const string HandsFreeFolderName = "handsfree";

    public static string HandsFreeBatteryFolder =>
        Path.Combine(MailboxFolder, HandsFreeFolderName);

    public static string DropFolderName => ModernGadgetsPreference.DropFolderName;

    public static string ToggleFileName => LocalSettingsConstants.ModernGadgetsEnabledFileName;

    public static string ModernLocalStateFolder =>
        Path.Combine(PhonePackagesRoot, ModernGadgetsPreference.ModernPackageFamilyName, "LocalState");

    public static string ModernTogglePath =>
        Path.Combine(ModernLocalStateFolder, ToggleFileName);

    public static string ModernDropFolder =>
        Path.Combine(ModernLocalStateFolder, DropFolderName);

    public static string MailboxTogglePath =>
        Path.Combine(MailboxFolder, ToggleFileName);

    public static string MailboxDropFolder =>
        Path.Combine(MailboxFolder, DropFolderName);

    public static bool AcceptsClient(string? clientId, bool modernEnabled)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return false;
        }

        var needle = modernEnabled
            ? ModernGadgetsPreference.ModernPackageFamilyName
            : ModernGadgetsPreference.LegacyPackageFamilyName;
        return clientId!.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool ShouldPublishDrop(bool modernEnabled)
    {
        return modernEnabled;
    }

    public static string ResolveLaunchAumid(bool modernEnabled, string? discoveredLegacyAumid)
    {
        if (modernEnabled)
        {
            return ModernGadgetsPreference.ModernAumid;
        }

        return discoveredLegacyAumid ?? string.Empty;
    }

    public static string FormatDeviceFile(
        string bluetoothAddress,
        string name,
        bool isConnected,
        int? batteryPercent,
        bool isCharging)
    {
        if (!ConnectedDevice.IsBluetoothAddress(bluetoothAddress))
        {
            throw new ArgumentException("A valid Bluetooth address is required.", nameof(bluetoothAddress));
        }

        var builder = new StringBuilder();
        builder.Append("eventname|btdeviceevent\n");
        builder.Append("name|").Append(name ?? string.Empty).Append('\n');
        builder.Append("btaddress|").Append(ConnectedDevice.NormalizeAddress(bluetoothAddress)).Append('\n');
        builder.Append("state|").Append(isConnected ? DeviceHubDeviceFile.ConnectedState : "BDS_PAIRED").Append('\n');
        if (batteryPercent is >= 0 and <= 100)
        {
            builder.Append(DeviceHubDeviceFile.BatteryLevelKey)
                .Append('|')
                .Append(batteryPercent.Value.ToString(CultureInfo.InvariantCulture))
                .Append('\n');
        }

        builder.Append(DeviceHubDeviceFile.ChargingStatusKey)
            .Append('|')
            .Append(isCharging ? '1' : '0')
            .Append('\n');
        return builder.ToString();
    }
}
