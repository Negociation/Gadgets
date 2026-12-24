namespace NokiaGadgets.Core;

public sealed class DeviceTileNames
{
    public DeviceTileNames(string displayName, string hardwareName, string hardwareStatusText)
    {
        DisplayName = displayName;
        HardwareName = hardwareName;
        HardwareStatusText = hardwareStatusText;
    }

    public string DisplayName { get; }

    public string HardwareName { get; }

    public string HardwareStatusText { get; }
}
