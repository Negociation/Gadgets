namespace NokiaGadgets.Core;

public sealed class DeviceNotificationOption
{
    public DeviceNotificationOption(
        string id,
        string title,
        string description,
        DeviceNotificationControlKind controlKind,
        bool isParentOption,
        IReadOnlyList<string>? choices = null,
        Guid? serviceUuid = null,
        Guid? characteristicUuid = null)
    {
        Id = id;
        Title = title;
        Description = description;
        ControlKind = controlKind;
        IsParentOption = isParentOption;
        Choices = choices ?? Array.Empty<string>();
        ServiceUuid = serviceUuid;
        CharacteristicUuid = characteristicUuid;
    }

    public string Id { get; }

    public string Title { get; }

    public string Description { get; }

    public DeviceNotificationControlKind ControlKind { get; }

    public bool IsParentOption { get; }

    public IReadOnlyList<string> Choices { get; }

    public Guid? ServiceUuid { get; }

    public Guid? CharacteristicUuid { get; }
}
