using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AccessoryMediaCatalog
{
    public static AccessoryMediaCapability For(AccessoryKind kind)
    {
        switch (kind)
        {
            case AccessoryKind.Bh121:
            case AccessoryKind.Bh907:
            case AccessoryKind.Bh940:
            case AccessoryKind.Bh222:
            case AccessoryKind.W820Bt:
                return new AccessoryMediaCapability(hasAudio: true, hasMicrophone: true);
            case AccessoryKind.Md12:
            case AccessoryKind.JblPlayUp:
            case AccessoryKind.JblPowerUp:
            case AccessoryKind.JblPortable:
            case AccessoryKind.JblPartyBox:
                return new AccessoryMediaCapability(hasAudio: true, hasMicrophone: false);
            case AccessoryKind.JblHeadphones:
            case AccessoryKind.PairFreeHeadset:
                return new AccessoryMediaCapability(hasAudio: true, hasMicrophone: true);
            case AccessoryKind.GenericAudioBluetooth:
            case AccessoryKind.GenericAudioWired:
                return new AccessoryMediaCapability(hasAudio: true, hasMicrophone: false);
            default:
                return new AccessoryMediaCapability(hasAudio: false, hasMicrophone: false);
        }
    }
}
