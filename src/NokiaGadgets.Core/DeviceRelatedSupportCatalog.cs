namespace NokiaGadgets.Core;

public static class DeviceRelatedSupportCatalog
{
    public const string CategoryId = "suporte-relacionado";
    public const string CategoryTitleKey = "RelatedSupport_CategoryTitle";
    public const string SectionId = "ajuda-com-dispositivos";
    public const string SectionTitleKey = "RelatedSupport_HelpWithDevices";
    public const string SearchSuffixKey = "RelatedSupport_SearchSuffix";

    public static IReadOnlyList<DeviceRelatedSupportLink> Links { get; } =
    [
        new DeviceRelatedSupportLink("pair-headphones", "RelatedSupport_Link_PairHeadphones"),
        new DeviceRelatedSupportLink("miracast", "RelatedSupport_Link_Miracast"),
        new DeviceRelatedSupportLink("toggle-bluetooth", "RelatedSupport_Link_ToggleBluetooth"),
        new DeviceRelatedSupportLink("reinstall-drivers", "RelatedSupport_Link_ReinstallDrivers")
    ];
}
