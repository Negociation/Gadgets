namespace NokiaGadgets.Domain;

public sealed class AccessoryProfile
{
    public AccessoryProfile(
        AccessoryKind kind,
        string displayName,
        string iconKey,
        AccessoryTransport transport,
        IReadOnlyList<MappedUuid> gattServices,
        IReadOnlyList<MappedUuid> gattCharacteristics,
        IReadOnlyList<MappedUuid> rfcommServices,
        IReadOnlyList<Guid> sdpDetectUuids)
    {
        Kind = kind;
        DisplayName = displayName;
        IconKey = iconKey;
        Transport = transport;
        GattServices = gattServices;
        GattCharacteristics = gattCharacteristics;
        RfcommServices = rfcommServices;
        SdpDetectUuids = sdpDetectUuids;
    }

    public AccessoryKind Kind { get; }

    public string DisplayName { get; }

    public string IconKey { get; }

    public AccessoryTransport Transport { get; }

    public IReadOnlyList<MappedUuid> GattServices { get; }

    public IReadOnlyList<MappedUuid> GattCharacteristics { get; }

    public IReadOnlyList<MappedUuid> RfcommServices { get; }

    public IReadOnlyList<Guid> SdpDetectUuids { get; }
}
