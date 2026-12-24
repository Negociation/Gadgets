namespace NokiaGadgets.Core;

public sealed class DeviceRelatedSupportLink
{
    public DeviceRelatedSupportLink(string id, string titleKey)
    {
        Id = id;
        TitleKey = titleKey;
    }

    public string Id { get; }

    public string TitleKey { get; }
}
