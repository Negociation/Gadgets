namespace NokiaGadgets.Core;

public sealed class CustomizeOption
{
    public CustomizeOption(
        string id,
        string title,
        string description,
        CustomizeControlKind controlKind,
        Guid? serviceUuid,
        Guid? characteristicUuid,
        bool requiresConfirmation,
        int minimum = 0,
        int maximum = 100)
    {
        Id = id;
        Title = title;
        Description = description;
        ControlKind = controlKind;
        ServiceUuid = serviceUuid;
        CharacteristicUuid = characteristicUuid;
        RequiresConfirmation = requiresConfirmation;
        Minimum = minimum;
        Maximum = maximum;
    }

    public string Id { get; }

    public string Title { get; }

    public string Description { get; }

    public CustomizeControlKind ControlKind { get; }

    public Guid? ServiceUuid { get; }

    public Guid? CharacteristicUuid { get; }

    public bool RequiresConfirmation { get; }

    public int Minimum { get; }

    public int Maximum { get; }
}
