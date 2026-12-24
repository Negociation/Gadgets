namespace NokiaGadgets.Core;

public sealed class AccessoryMediaCapability
{
    public AccessoryMediaCapability(bool hasAudio, bool hasMicrophone)
    {
        HasAudio = hasAudio;
        HasMicrophone = hasMicrophone;
    }

    public bool HasAudio { get; }

    public bool HasMicrophone { get; }
}
