namespace NokiaGadgets.Domain;

public sealed class MappedUuid
{
    public MappedUuid(Guid uuid, string role)
    {
        Uuid = uuid;
        Role = role;
    }

    public Guid Uuid { get; }

    public string Role { get; }
}
