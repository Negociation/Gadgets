using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class BluetoothMockGattCatalog
{
    public static byte? ReadByte(
        IReadOnlyList<ConnectedDevice> mocks,
        string? bluetoothAddress,
        Guid serviceUuid,
        Guid characteristicUuid)
    {
        var device = FindBleMock(mocks, bluetoothAddress);
        if (device is null)
        {
            return null;
        }

        if (serviceUuid == NokiaUuids.Battery
            && characteristicUuid == NokiaUuids.BatteryLevel
            && device.BatteryPercent is int percent)
        {
            if (percent < 0)
            {
                return 0;
            }

            if (percent > 100)
            {
                return 100;
            }

            return (byte)percent;
        }

        return null;
    }

    public static byte[]? ReadBytes(
        IReadOnlyList<ConnectedDevice> mocks,
        string? bluetoothAddress,
        Guid serviceUuid,
        Guid characteristicUuid)
    {
        var device = FindBleMock(mocks, bluetoothAddress);
        if (device is null)
        {
            return null;
        }

        var kind = NokiaAccessoryCatalog.Resolve(device).Kind;
        if (serviceUuid == NokiaUuids.DeviceInformation && characteristicUuid == NokiaUuids.PnpId)
        {
            var productId = ProductIdFor(kind);
            if (productId is null)
            {
                return null;
            }

            return new byte[]
            {
                0x02,
                0x5E,
                0x04,
                (byte)(productId.Value & 0xFF),
                (byte)((productId.Value >> 8) & 0xFF),
                0x00,
                0x01
            };
        }

        if (serviceUuid == NokiaUuids.Battery
            && characteristicUuid == NokiaUuids.BatteryHealthStatus
            && kind == AccessoryKind.SurfaceSlimPen2)
        {
            return new byte[] { 0x02, 0x2C, 0x01 };
        }

        return null;
    }

    public static string? ReadString(
        IReadOnlyList<ConnectedDevice> mocks,
        string? bluetoothAddress,
        Guid characteristicUuid)
    {
        var device = FindBleMock(mocks, bluetoothAddress);
        if (device is null)
        {
            return null;
        }

        if (characteristicUuid == NokiaUuids.SerialNumber)
        {
            return SerialFor(device);
        }

        if (characteristicUuid == NokiaUuids.FirmwareRevision || characteristicUuid == NokiaUuids.SoftwareRevision)
        {
            return VersionFor(device);
        }

        return null;
    }

    private static ConnectedDevice? FindBleMock(IReadOnlyList<ConnectedDevice> mocks, string? bluetoothAddress)
    {
        if (mocks is null || string.IsNullOrWhiteSpace(bluetoothAddress))
        {
            return null;
        }

        var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress!);
        var device = mocks.FirstOrDefault(item =>
            string.Equals(item.BluetoothAddress, normalized, StringComparison.OrdinalIgnoreCase));
        if (device is null)
        {
            return null;
        }

        return NokiaAccessoryCatalog.Resolve(device).Transport == AccessoryTransport.BleGatt
            ? device
            : null;
    }

    private static string SerialFor(ConnectedDevice device)
    {
        var kind = NokiaAccessoryCatalog.Resolve(device).Kind;
        if (kind == AccessoryKind.SurfaceSlimPen2)
        {
            return "0F3DG3B261300D";
        }

        var suffix = device.BluetoothAddress.Replace(":", string.Empty);
        suffix = suffix.Length >= 4 ? suffix.Substring(suffix.Length - 4) : suffix;
        return PrefixFor(kind) + suffix;
    }

    private static string VersionFor(ConnectedDevice device)
    {
        return NokiaAccessoryCatalog.Resolve(device).Kind == AccessoryKind.SurfaceSlimPen2
            ? "5.150.139"
            : "4.12.8";
    }

    private static string PrefixFor(AccessoryKind kind)
    {
        return kind switch
        {
            AccessoryKind.SurfaceSlimPen => "SLIM-PEN-",
            AccessoryKind.SurfaceArcMouse => "ARC-MOUSE-",
            AccessoryKind.SurfacePrecisionMouse => "PREC-MOUSE-",
            AccessoryKind.SurfaceMobileMouse => "MOB-MOUSE-",
            AccessoryKind.SurfaceMouse => "SURF-MOUSE-",
            AccessoryKind.SurfaceKeyboard => "SURF-KBD-",
            AccessoryKind.SurfaceErgonomicKeyboard => "ERGO-KBD-",
            AccessoryKind.SurfaceKeyboardFingerprint => "FP-KBD-",
            _ => "MOCK-"
        };
    }

    private static ushort? ProductIdFor(AccessoryKind kind)
    {
        return kind switch
        {
            AccessoryKind.SurfaceSlimPen2 => 3087,
            AccessoryKind.SurfaceSlimPen => 2387,
            AccessoryKind.SurfaceArcMouse => SurfaceHidCatalog.MouseArcProductId,
            AccessoryKind.SurfacePrecisionMouse => SurfaceHidCatalog.MouseBtPrecisionProductId,
            AccessoryKind.SurfaceMobileMouse => SurfaceHidCatalog.MouseMobileProductId,
            AccessoryKind.SurfaceMouse => SurfaceHidCatalog.Mouse2022ProductId,
            AccessoryKind.SurfaceKeyboard => SurfaceHidCatalog.Keyboard2022ProductId,
            AccessoryKind.SurfaceErgonomicKeyboard => SurfaceHidCatalog.KeyboardErgonomicProductId,
            AccessoryKind.SurfaceKeyboardFingerprint => SurfaceHidCatalog.KeyboardWithFingerprintProductId,
            _ => null
        };
    }
}
