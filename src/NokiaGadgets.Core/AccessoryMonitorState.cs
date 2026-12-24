namespace NokiaGadgets.Core;

public sealed class AccessoryMonitorState
{
    public AccessoryMonitorState(bool hasBaseline, IReadOnlyDictionary<string, AccessoryDeviceSnapshot> devices)
    {
        HasBaseline = hasBaseline;
        Devices = devices ?? throw new ArgumentNullException(nameof(devices));
    }

    public static AccessoryMonitorState Empty { get; } = new(
        hasBaseline: false,
        new Dictionary<string, AccessoryDeviceSnapshot>(StringComparer.OrdinalIgnoreCase));

    public bool HasBaseline { get; }

    public IReadOnlyDictionary<string, AccessoryDeviceSnapshot> Devices { get; }
}
