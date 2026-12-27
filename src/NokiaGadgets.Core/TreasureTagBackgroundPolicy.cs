using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagBackgroundPolicy
{
    public const string TaskPrefix = "NokiaGadgets.TreasureTag.";
    public const string TaskEntryPoint = "NokiaGadgets.Background.TreasureTagGattTask";

    public static bool IsEnabled(MonitoringPlatform platform, bool backgroundEnabled)
    {
        return platform != MonitoringPlatform.Desktop && backgroundEnabled;
    }

    public static bool CanListen(string folder, ConnectedDevice device)
    {
        if (!ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
        {
            return false;
        }

        return TreasureTagConnectionPolicy.ShouldMaintain(
            NokiaAccessoryCatalog.Resolve(device).Kind,
            BluetoothManualDisconnectStore.Contains(folder, device.BluetoothAddress),
            BluetoothDisconnectHoldStore.Contains(folder, device.BluetoothAddress));
    }

    public static IReadOnlyList<TreasureTagBackgroundTrigger> TriggersFor(ConnectedDevice device)
    {
        var kind = NokiaAccessoryCatalog.Resolve(device).Kind;
        var triggers = new List<TreasureTagBackgroundTrigger>();
        if (TreasureTagAlertPolicy.AppliesToFindPhone(kind))
        {
            triggers.Add(new TreasureTagBackgroundTrigger(device.BluetoothAddress, TreasureTagAlertKind.KeyPress));
        }

        if (TreasureTagAlertPolicy.AppliesToMotion(kind))
        {
            triggers.Add(new TreasureTagBackgroundTrigger(device.BluetoothAddress, TreasureTagAlertKind.Motion));
        }

        return triggers;
    }

    public static ConnectedDevice? FindDevice(IEnumerable<ConnectedDevice> devices, string address)
    {
        return devices.FirstOrDefault(device =>
            string.Equals(
                ConnectedDevice.NormalizeAddress(device.BluetoothAddress),
                ConnectedDevice.NormalizeAddress(address),
                StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class TreasureTagBackgroundTrigger
{
    private const char Separator = '.';
    private const int AddressLength = 12;

    public TreasureTagBackgroundTrigger(string address, TreasureTagAlertKind kind)
    {
        Address = ConnectedDevice.NormalizeAddress(address);
        Kind = kind;
    }

    public string Address { get; }

    public TreasureTagAlertKind Kind { get; }

    public string TaskName => NameFor(Address, Kind);

    public Guid CharacteristicUuid =>
        Kind == TreasureTagAlertKind.Motion ? NokiaUuids.MotionSensorAlert : NokiaUuids.KeyPress;

    public static string DevicePrefix(string address)
    {
        return TreasureTagBackgroundPolicy.TaskPrefix
            + ConnectedDevice.NormalizeAddress(address).Replace(":", string.Empty)
            + Separator;
    }

    public static string NameFor(string address, TreasureTagAlertKind kind)
    {
        return DevicePrefix(address) + kind;
    }

    public static bool IsTreasureTagTask(string? name)
    {
        return name != null && name.StartsWith(TreasureTagBackgroundPolicy.TaskPrefix, StringComparison.Ordinal);
    }

    private const string ConnectionSuffix = "Connection";
    public const string ConnectionTaskEntryPoint = "NokiaGadgets.Background.TreasureTagConnectionTask";

    public static string ConnectionNameFor(string address)
    {
        return DevicePrefix(address) + ConnectionSuffix;
    }

    public static string? ParseConnectionAddress(string? name)
    {
        if (!IsTreasureTagTask(name))
        {
            return null;
        }

        var parts = name!.Substring(TreasureTagBackgroundPolicy.TaskPrefix.Length).Split(Separator);
        if (parts.Length != 2 || parts[1] != ConnectionSuffix
            || parts[0].Length != AddressLength || !ConnectedDevice.IsBluetoothAddress(parts[0]))
        {
            return null;
        }

        return ConnectedDevice.NormalizeAddress(parts[0]);
    }

    public static TreasureTagBackgroundTrigger? Parse(string? name)
    {
        if (!IsTreasureTagTask(name))
        {
            return null;
        }

        var parts = name!.Substring(TreasureTagBackgroundPolicy.TaskPrefix.Length).Split(Separator);
        if (parts.Length != 2
            || parts[0].Length != AddressLength
            || !ConnectedDevice.IsBluetoothAddress(parts[0])
            || !Enum.TryParse(parts[1], out TreasureTagAlertKind kind)
            || !Enum.IsDefined(typeof(TreasureTagAlertKind), kind))
        {
            return null;
        }

        return new TreasureTagBackgroundTrigger(parts[0], kind);
    }
}
