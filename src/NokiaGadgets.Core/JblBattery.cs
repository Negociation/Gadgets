using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class JblBattery
{
    private const byte DeviceInfoCommand = 0x12;

    public static bool Supports(string? name)
    {
        var kind = NokiaAccessoryCatalog.Resolve(name).Kind;
        if (kind is AccessoryKind.JblPartyBox or AccessoryKind.JblHeadphones or AccessoryKind.JblPortable)
        {
            return true;
        }

        return kind == AccessoryKind.Unknown
            && name != null
            && name.IndexOf("JBL", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static byte[] RequestFor(string? name)
    {
        return NokiaAccessoryCatalog.Resolve(name).Kind switch
        {
            AccessoryKind.JblPartyBox => JblPartyBoxProtocol.RequestInfo,
            AccessoryKind.JblHeadphones => JblHeadphonesProtocol.RequestInfo,
            _ => JblPortableInfo.Request
        };
    }

    public static JblDeviceInfo? ReadInfo(string? name, byte[]? reply)
    {
        foreach (var frame in JblAaFrame.Decode(reply))
        {
            if (frame.Command != DeviceInfoCommand || frame.Payload == null)
            {
                continue;
            }

            return NokiaAccessoryCatalog.Resolve(name).Kind switch
            {
                AccessoryKind.JblPartyBox => JblPartyBoxProtocol.ParseDeviceInfo(frame.Payload),
                AccessoryKind.JblHeadphones => JblHeadphonesProtocol.ParseDeviceInfo(frame.Payload),
                _ => JblPortableInfo.Parse(frame.Payload)
            };
        }

        return null;
    }

    public static SharedGattBatterySnapshot Parse(string? name, byte[]? reply)
    {
        var info = ReadInfo(name, reply);
        return info?.BatteryPercent == null
            ? SharedGattBatterySnapshot.Empty
            : new SharedGattBatterySnapshot(info.BatteryPercent, info.IsCharging);
    }
}
