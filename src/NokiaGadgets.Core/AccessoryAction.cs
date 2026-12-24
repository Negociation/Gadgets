namespace NokiaGadgets.Core;

public sealed class AccessoryAction
{
    public AccessoryAction(
        string id,
        string title,
        Guid? serviceUuid,
        Guid? characteristicUuid,
        byte? writeValue,
        bool writeWithoutResponse,
        bool requiresConfirmation)
    {
        Id = id;
        Title = title;
        ServiceUuid = serviceUuid;
        CharacteristicUuid = characteristicUuid;
        WriteValue = writeValue;
        WriteWithoutResponse = writeWithoutResponse;
        RequiresConfirmation = requiresConfirmation;
    }

    public string Id { get; }

    public string Title { get; }

    public Guid? ServiceUuid { get; }

    public Guid? CharacteristicUuid { get; }

    public byte? WriteValue { get; }

    public bool WriteWithoutResponse { get; }

    public bool RequiresConfirmation { get; }
}
