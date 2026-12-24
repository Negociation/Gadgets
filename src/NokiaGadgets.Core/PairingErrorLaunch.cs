using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class PairingErrorLaunch
{
    public PairingErrorLaunch(AccessoryKind kind, string deviceName)
    {
        Kind = kind;
        DeviceName = deviceName ?? string.Empty;
    }

    public AccessoryKind Kind { get; }

    public string DeviceName { get; }
}
