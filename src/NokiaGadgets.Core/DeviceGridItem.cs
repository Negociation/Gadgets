using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class DeviceGridItem
{
    private DeviceGridItem(bool isAddDevice, DeviceTile? device)
    {
        IsAddDevice = isAddDevice;
        Device = device;
    }

    public static DeviceGridItem AddDevice { get; } = new(true, null);

    public bool IsAddDevice { get; }

    public DeviceTile? Device { get; }

    public string DisplayName => IsAddDevice ? "Adicionar Dispositivo" : Device!.DisplayName;

    public string HardwareName => IsAddDevice ? string.Empty : Device!.HardwareName;

    public string IconKey => IsAddDevice ? "add-device" : Device!.IconKey;

    public string BluetoothAddress => Device?.BluetoothAddress ?? string.Empty;

    public bool IsConnected => Device?.IsConnected ?? false;

    public int? BatteryPercent => Device?.BatteryPercent;

    public bool IsCharging => Device?.IsCharging ?? false;

    public AccessoryKind Kind => Device?.Kind ?? AccessoryKind.Unknown;

    public static DeviceGridItem FromDevice(DeviceTile tile)
    {
        if (tile is null)
        {
            throw new ArgumentNullException(nameof(tile));
        }

        return new DeviceGridItem(false, tile);
    }
}
