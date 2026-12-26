using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class NokiaAccessoryCatalog
{
    private static readonly MappedUuid[] ClassicRfcomm =
    {
        new(NokiaUuids.SerialPort, "CSR GAIA"),
        new(NokiaUuids.HandsFree, "Hands-Free"),
        new(NokiaUuids.Headset, "Headset")
    };

    private static readonly MappedUuid[] TreasureGattServices =
    {
        new(NokiaUuids.ImmediateAlert, "Immediate Alert"),
        new(NokiaUuids.LinkLoss, "Link Loss"),
        new(NokiaUuids.TxPower, "Tx Power"),
        new(NokiaUuids.DeviceInformation, "Device Information"),
        new(NokiaUuids.Battery, "Battery"),
        new(NokiaUuids.NokiaConfig, "Nokia Config")
    };

    private static readonly MappedUuid[] TreasureGattCharacteristics =
    {
        new(NokiaUuids.AlertLevel, "Alert Level"),
        new(NokiaUuids.TxPowerLevel, "Tx Power Level"),
        new(NokiaUuids.BatteryLevel, "Battery Level"),
        new(NokiaUuids.BatteryPowerState, "Battery Power State"),
        new(NokiaUuids.AccessoryColor, "Accessory Color"),
        new(NokiaUuids.PreciousApplication, "Precious Application"),
        new(NokiaUuids.SoftwareReset, "Software Reset"),
        new(NokiaUuids.ProximityAudio, "Proximity Audio"),
        new(NokiaUuids.AudioState, "Audio State"),
        new(NokiaUuids.GearAccessory, "Gear Accessory"),
        new(NokiaUuids.KeyPress, "Key Press"),
        new(NokiaUuids.ValoraSettings, "Valora Settings"),
        new(NokiaUuids.MotionSensorThreshold, "Motion Sensor Threshold"),
        new(NokiaUuids.MotionSensorAlert, "Motion Sensor Alert"),
        new(NokiaUuids.LinkLossAlert, "Link Loss Alert"),
        new(NokiaUuids.RssiThreshold, "RSSI Threshold")
    };

    public static IReadOnlyList<AccessoryProfile> All { get; } = new[]
    {
        Classic("Nokia BH-121", AccessoryKind.Bh121, "guru", NokiaUuids.Bh121Detect, NokiaUuids.ReactionRfcomm, "Reaction"),
        Classic("Nokia MD-12", AccessoryKind.Md12, "md12", extraRfcomm: NokiaUuids.Md12Rfcomm, extraRole: "MD-12"),
        Classic("Nokia BH-907", AccessoryKind.Bh907, "kuikka", extraRfcomm: NokiaUuids.AngelRfcomm, extraRole: "Angel"),
        Classic("JBL PlayUp", AccessoryKind.JblPlayUp, "jbl-playup", extraRfcomm: NokiaUuids.PlayUpRfcomm, extraRole: "PlayUp"),
        Classic("Nokia BH-222", AccessoryKind.Bh222, "angel", NokiaUuids.AngelRfcomm, NokiaUuids.Bh222Rfcomm, "BH-222"),
        Classic("Nokia BH-940", AccessoryKind.Bh940, "peltori", extraRfcomm: NokiaUuids.PlayUpRfcomm, extraRole: "PlayUp"),
        Classic("JBL PowerUp", AccessoryKind.JblPowerUp, "jbl-powerup", extraRfcomm: NokiaUuids.PowerUpRfcomm, extraRole: "PowerUp"),
        ClassicAudio("Edifier W820BT", AccessoryKind.W820Bt, "w820bt"),
        Treasure("Treasure Tag", AccessoryKind.TreasureTag, "treasure-tag"),
        Treasure("Nokia Treasure Tag Mini", AccessoryKind.TreasureTagMini, "treasure-tag-mini"),
        Treasure("Treasure Tag Plus", AccessoryKind.Valora, "valora"),
        WirelessCharger(),
        Other("Nokia DT-910", AccessoryKind.Dt910, "dt910", AccessoryTransport.Nfc),
        Other("Nokia CR-200", AccessoryKind.Cr200, "cr200", AccessoryTransport.Nfc),
        SlimPen2(),
        SurfaceBle("Surface Slim Pen", AccessoryKind.SurfaceSlimPen, "slim-pen"),
        SurfaceClassicPen("Surface Pen", AccessoryKind.SurfacePen, "slim-pen-2"),
        SurfaceClassicPen("Surface Hub 2 Pen", AccessoryKind.SurfaceHub2Pen, "slim-pen-2"),
        SurfaceBle("Surface Arc Mouse", AccessoryKind.SurfaceArcMouse, "generic-bluetooth"),
        SurfaceBle("Surface Precision Mouse", AccessoryKind.SurfacePrecisionMouse, "generic-bluetooth"),
        SurfaceBle("Surface Mobile Mouse", AccessoryKind.SurfaceMobileMouse, "generic-bluetooth"),
        SurfaceBle("Surface Mouse", AccessoryKind.SurfaceMouse, "generic-bluetooth"),
        SurfaceBle("Surface Keyboard", AccessoryKind.SurfaceKeyboard, "generic-bluetooth"),
        SurfaceBle("Surface Ergonomic Keyboard", AccessoryKind.SurfaceErgonomicKeyboard, "generic-bluetooth"),
        SurfaceBle("Surface Keyboard with Fingerprint", AccessoryKind.SurfaceKeyboardFingerprint, "generic-bluetooth")
    };

    public static AccessoryProfile Resolve(ConnectedDevice device)
    {
        if (device is null)
        {
            return Resolve((string?)null);
        }

        var mapped = Resolve(device.Name);
        if (mapped.Kind != AccessoryKind.Unknown)
        {
            return mapped;
        }

        var audioDevice = device;
        if (GenericAudioDiscovery.IsWiredIdentity(device.BluetoothAddress) && device.AudioLink != AudioLink.Wired)
        {
            audioDevice = device.WithAudio(AudioLink.Wired, device.HasMicrophone);
        }

        if (audioDevice.AudioLink is AudioLink.Bluetooth or AudioLink.Wired)
        {
            return GenericAudioCatalog.ProfileFor(audioDevice, mapped.IconKey);
        }

        return mapped;
    }

    public static AccessoryProfile Resolve(string? deviceName)
    {
        var name = deviceName ?? string.Empty;

        if (Contains(name, "Treasure Tag Mini") || Contains(name, "Nokia Treasure Tag Mini"))
        {
            return Find(AccessoryKind.TreasureTagMini);
        }

        if (Contains(name, "Treasure Tag Plus"))
        {
            return Find(AccessoryKind.Valora);
        }

        if (Contains(name, "Treasure Tag") || Contains(name, "Nokia Tag"))
        {
            return Find(AccessoryKind.TreasureTag);
        }

        if (Contains(name, "Wireless Charger") || Contains(name, "Myrsky") || Contains(name, "DT-903") || Contains(name, "DT903"))
        {
            return Find(AccessoryKind.WirelessCharger);
        }

        if (Contains(name, "BH-121"))
        {
            return Find(AccessoryKind.Bh121);
        }

        if (Contains(name, "MD-12"))
        {
            return Find(AccessoryKind.Md12);
        }

        if (Contains(name, "BH-907"))
        {
            return Find(AccessoryKind.Bh907);
        }

        if (Contains(name, "BH-940") || Contains(name, "Purity"))
        {
            return Find(AccessoryKind.Bh940);
        }

        if (Contains(name, "BH-222"))
        {
            return Find(AccessoryKind.Bh222);
        }

        if (Contains(name, "JBL PlayUp"))
        {
            return Find(AccessoryKind.JblPlayUp);
        }

        if (Contains(name, "JBL PowerUp"))
        {
            return Find(AccessoryKind.JblPowerUp);
        }

        if (JblPartyBoxCatalog.Matches(name) || (Contains(name, "JBL") && JblSpeakerCatalog.LooksLikePartyBox(name)))
        {
            return JblControl("jbl", AccessoryKind.JblPartyBox, name);
        }

        if (JblPortableCatalog.Matches(name) || (Contains(name, "JBL") && JblSpeakerCatalog.LooksLikePortable(name)))
        {
            return JblControl("jbl", AccessoryKind.JblPortable, name);
        }

        if (JblHeadphoneCatalog.Matches(name) || (Contains(name, "JBL") && JblSpeakerCatalog.LooksLikeHeadphones(name)))
        {
            return JblControl("jbl", AccessoryKind.JblHeadphones, name);
        }

        if (Contains(name, "JBL"))
        {
            return new AccessoryProfile(
                AccessoryKind.Unknown,
                name,
                "jbl",
                AccessoryTransport.Unknown,
                Array.Empty<MappedUuid>(),
                Array.Empty<MappedUuid>(),
                Array.Empty<MappedUuid>(),
                Array.Empty<Guid>());
        }

        var pairFree = PairFreeDeviceCatalog.Find(name);
        if (pairFree is not null)
        {
            return PairFreeHeadset(name, pairFree.Value.IconKey);
        }

        var pairFreeBrand = PairFreeBrandCatalog.IconKeyFor(name);
        if (pairFreeBrand is not null)
        {
            return PairFreeHeadset(name, pairFreeBrand);
        }

        if (Contains(name, "W820BT") || Contains(name, "W820-BT") || Contains(name, "W820 BT"))
        {
            return Find(AccessoryKind.W820Bt);
        }

        if (Contains(name, "DT-910") || Contains(name, "DT910"))
        {
            return Find(AccessoryKind.Dt910);
        }

        if (Contains(name, "CR-200") || Contains(name, "CR200"))
        {
            return Find(AccessoryKind.Cr200);
        }

        if (Contains(name, "Surface Slim Pen 2") || Contains(name, "Slim Pen 2"))
        {
            return Find(AccessoryKind.SurfaceSlimPen2);
        }

        if (Contains(name, "Surface Slim Pen") || Contains(name, "Slim Pen"))
        {
            return Find(AccessoryKind.SurfaceSlimPen);
        }

        if (Contains(name, "Surface Hub 2 Pen") || Contains(name, "Hub 2 Pen"))
        {
            return Find(AccessoryKind.SurfaceHub2Pen);
        }

        if (Contains(name, "Surface Pen"))
        {
            return Find(AccessoryKind.SurfacePen);
        }

        if (Contains(name, "Surface Arc Mouse") || Contains(name, "Arc Mouse"))
        {
            return Find(AccessoryKind.SurfaceArcMouse);
        }

        if (Contains(name, "Surface Precision Mouse") || Contains(name, "Precision Mouse"))
        {
            return Find(AccessoryKind.SurfacePrecisionMouse);
        }

        if (Contains(name, "Surface Mobile Mouse") || Contains(name, "Mobile Mouse"))
        {
            return Find(AccessoryKind.SurfaceMobileMouse);
        }

        if (Contains(name, "Surface Mouse"))
        {
            return Find(AccessoryKind.SurfaceMouse);
        }

        if (Contains(name, "Surface Keyboard with Fingerprint")
            || Contains(name, "Keyboard with Fingerprint")
            || Contains(name, "Surface Keyboard Fingerprint"))
        {
            return Find(AccessoryKind.SurfaceKeyboardFingerprint);
        }

        if (Contains(name, "Surface Ergonomic Keyboard") || Contains(name, "Ergonomic Keyboard"))
        {
            return Find(AccessoryKind.SurfaceErgonomicKeyboard);
        }

        if (Contains(name, "Surface Keyboard") || Contains(name, "Teclado para Surface"))
        {
            return Find(AccessoryKind.SurfaceKeyboard);
        }

        if (Contains(name, "Xbox"))
        {
            return new AccessoryProfile(
                AccessoryKind.Unknown,
                string.IsNullOrWhiteSpace(name) ? "Xbox" : name,
                "xbox-bt",
                AccessoryTransport.Unknown,
                Array.Empty<MappedUuid>(),
                Array.Empty<MappedUuid>(),
                Array.Empty<MappedUuid>(),
                Array.Empty<Guid>());
        }

        return new AccessoryProfile(
            AccessoryKind.Unknown,
            string.IsNullOrWhiteSpace(name) ? "Bluetooth" : name,
            "generic-bluetooth",
            AccessoryTransport.Unknown,
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile Find(AccessoryKind kind)
    {
        return All.First(profile => profile.Kind == kind);
    }

    private static bool Contains(string name, string token)
    {
        return name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static AccessoryProfile Classic(
        string displayName,
        AccessoryKind kind,
        string iconKey,
        Guid? detectUuid = null,
        Guid? extraRfcomm = null,
        string? extraRole = null)
    {
        var rfcomm = ClassicRfcomm.ToList();
        if (extraRfcomm is Guid uuid && extraRole is not null && rfcomm.All(item => item.Uuid != uuid))
        {
            rfcomm.Insert(1, new MappedUuid(uuid, extraRole));
        }

        var detect = detectUuid is Guid sdp ? new[] { sdp } : Array.Empty<Guid>();
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            AccessoryTransport.ClassicRfcomm,
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            rfcomm,
            detect);
    }

    private static AccessoryProfile ClassicAudio(string displayName, AccessoryKind kind, string iconKey)
    {
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            AccessoryTransport.ClassicRfcomm,
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            new[]
            {
                new MappedUuid(NokiaUuids.HandsFree, "Hands-Free"),
                new MappedUuid(NokiaUuids.Headset, "Headset")
            },
            Array.Empty<Guid>());
    }

    private static AccessoryProfile Treasure(string displayName, AccessoryKind kind, string iconKey)
    {
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            AccessoryTransport.BleGatt,
            TreasureGattServices,
            TreasureGattCharacteristics,
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile WirelessCharger()
    {
        return new AccessoryProfile(
            AccessoryKind.WirelessCharger,
            "Wireless Charger",
            "myrsky",
            AccessoryTransport.BleGatt,
            new[] { new MappedUuid(NokiaUuids.MyrskyService, "Myrsky") },
            new[]
            {
                new MappedUuid(NokiaUuids.MyrskyProductId, "Product Id"),
                new MappedUuid(NokiaUuids.MyrskyLightIntensity, "Light Intensity"),
                new MappedUuid(NokiaUuids.MyrskyBatteryLow, "Battery Low"),
                new MappedUuid(NokiaUuids.MyrskyDoubleBlink, "Double Blink"),
                new MappedUuid(NokiaUuids.MyrskyRestoreFactory, "Restore Factory")
            },
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile SlimPen2()
    {
        return SurfaceBle("Surface Slim Pen 2", AccessoryKind.SurfaceSlimPen2, "slim-pen-2");
    }

    private static AccessoryProfile SurfaceBle(string displayName, AccessoryKind kind, string iconKey)
    {
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            AccessoryTransport.BleGatt,
            new[]
            {
                new MappedUuid(NokiaUuids.DeviceInformation, "Device Information"),
                new MappedUuid(NokiaUuids.Battery, "Battery")
            },
            new[]
            {
                new MappedUuid(NokiaUuids.SerialNumber, "Serial Number"),
                new MappedUuid(NokiaUuids.FirmwareRevision, "Firmware Revision"),
                new MappedUuid(NokiaUuids.SoftwareRevision, "Software Revision"),
                new MappedUuid(NokiaUuids.BatteryLevel, "Battery Level")
            },
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile SurfaceClassicPen(string displayName, AccessoryKind kind, string iconKey)
    {
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            AccessoryTransport.ClassicRfcomm,
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile PairFreeHeadset(string displayName, string iconKey)
    {
        return new AccessoryProfile(
            AccessoryKind.PairFreeHeadset,
            displayName,
            iconKey,
            AccessoryTransport.BleGatt,
            new[]
            {
                new MappedUuid(NokiaUuids.DeviceInformation, "Device Information"),
                new MappedUuid(NokiaUuids.Battery, "Battery")
            },
            new[]
            {
                new MappedUuid(NokiaUuids.SerialNumber, "Serial Number"),
                new MappedUuid(NokiaUuids.FirmwareRevision, "Firmware Revision"),
                new MappedUuid(NokiaUuids.BatteryLevel, "Battery Level")
            },
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile JblControl(string iconKey, AccessoryKind kind, string displayName)
    {
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            AccessoryTransport.BleGatt,
            new[]
            {
                new MappedUuid(JblUuids.ControlService, "JBL Control"),
                new MappedUuid(NokiaUuids.Battery, "Battery")
            },
            new[]
            {
                new MappedUuid(JblUuids.Notify, "JBL Notify"),
                new MappedUuid(JblUuids.Write, "JBL Write"),
                new MappedUuid(NokiaUuids.BatteryLevel, "Battery Level")
            },
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    private static AccessoryProfile Other(
        string displayName,
        AccessoryKind kind,
        string iconKey,
        AccessoryTransport transport = AccessoryTransport.Unknown)
    {
        return new AccessoryProfile(
            kind,
            displayName,
            iconKey,
            transport,
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }
}
