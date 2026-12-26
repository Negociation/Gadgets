using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class ClassicBatteryRfcomm
{
    public static IReadOnlyList<Guid> VendorServiceIds { get; } = new[]
    {
        NokiaUuids.ReactionRfcomm,
        NokiaUuids.AngelRfcomm,
        NokiaUuids.Md12Rfcomm,
        NokiaUuids.Bh222Rfcomm,
        NokiaUuids.PlayUpRfcomm,
        NokiaUuids.PowerUpRfcomm
    };

    public static IReadOnlyList<Guid> ServiceIdsFor(string? deviceName)
    {
        var preferred = PreferredVendorId(deviceName);
        var ids = new List<Guid>();
        if (preferred is Guid vendor)
        {
            ids.Add(vendor);
            ids.Add(NokiaUuids.SerialPort);
        }
        else
        {
            ids.Add(NokiaUuids.SerialPort);
        }

        foreach (var uuid in VendorServiceIds)
        {
            if (!ids.Contains(uuid))
            {
                ids.Add(uuid);
            }
        }

        return ids;
    }

    public static bool MatchesAdvertisedService(Guid requested, Guid advertised)
    {
        if (requested == advertised)
        {
            return true;
        }

        return ShortId(requested) == ShortId(advertised);
    }

    public static bool ShouldQuery(ConnectedDevice device)
    {
        if (device is null)
        {
            return false;
        }

        var profile = NokiaAccessoryCatalog.Resolve(device);
        if (profile.Transport is AccessoryTransport.Nfc or AccessoryTransport.Wired)
        {
            return false;
        }

        if (profile.Transport == AccessoryTransport.BleGatt
            && profile.Kind != AccessoryKind.GenericAudioBluetooth)
        {
            return false;
        }

        return true;
    }

    private static Guid? PreferredVendorId(string? deviceName)
    {
        var kind = NokiaAccessoryCatalog.Resolve(deviceName).Kind;
        return kind switch
        {
            AccessoryKind.Bh121 => NokiaUuids.ReactionRfcomm,
            AccessoryKind.Bh907 => NokiaUuids.AngelRfcomm,
            AccessoryKind.Md12 => NokiaUuids.Md12Rfcomm,
            AccessoryKind.Bh222 => NokiaUuids.Bh222Rfcomm,
            AccessoryKind.Bh940 => NokiaUuids.PlayUpRfcomm,
            AccessoryKind.JblPlayUp => NokiaUuids.PlayUpRfcomm,
            AccessoryKind.JblPowerUp => NokiaUuids.PowerUpRfcomm,
            _ => null
        };
    }

    private static ushort ShortId(Guid uuid)
    {
        var bytes = uuid.ToByteArray();
        return (ushort)(bytes[0] | (bytes[1] << 8));
    }
}
