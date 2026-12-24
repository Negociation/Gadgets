using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceWizardCatalog
{
    public static DeviceWizardViewModel For(AccessoryKind kind, ConnectedDevice device)
    {
        switch (kind)
        {
            case AccessoryKind.WirelessCharger:
                return new Dt903WizardViewModel(device);
            case AccessoryKind.Bh121:
                return new Bh121WizardViewModel(device);
            case AccessoryKind.TreasureTag:
            case AccessoryKind.TreasureTagMini:
            case AccessoryKind.Valora:
                return new TreasureTagWizardViewModel(device, kind);
            case AccessoryKind.Md12:
                return new ClassicAccessoryWizardViewModel(device, "Nokia MD-12", "FTU_Amanda");
            case AccessoryKind.Bh907:
                return new ClassicAccessoryWizardViewModel(device, "Nokia BH-907", "FTU_Kuikka");
            case AccessoryKind.Bh940:
                return new ClassicAccessoryWizardViewModel(device, "Nokia BH-940", "FTU_Peltori");
            case AccessoryKind.Bh222:
                return new ClassicAccessoryWizardViewModel(device, "Nokia BH-222", "FTU_Angel");
            case AccessoryKind.JblPlayUp:
                return new ClassicAccessoryWizardViewModel(device, "JBL PlayUp", "FTU_JBLPlayUp");
            case AccessoryKind.JblPowerUp:
                return new ClassicAccessoryWizardViewModel(device, "JBL PowerUp", "FTU_JBLPowerUp");
            case AccessoryKind.W820Bt:
                return new ClassicAccessoryWizardViewModel(device, "Edifier W820BT", "FTU_W820BT");
            case AccessoryKind.GenericAudioBluetooth:
            case AccessoryKind.GenericAudioWired:
                return new ClassicAccessoryWizardViewModel(
                    device,
                    string.IsNullOrWhiteSpace(device.Name) ? "áudio" : device.Name,
                    device.HasMicrophone || kind == AccessoryKind.GenericAudioBluetooth
                        ? "FTU_Generic_AudioWithMic"
                        : "FTU_Generic_AudioNoMic");
            default:
                return new ClassicAccessoryWizardViewModel(
                    device,
                    string.IsNullOrWhiteSpace(device.Name) ? "acessório Bluetooth" : device.Name,
                    "FTU_Generic_Bluetooth");
        }
    }

    public static DeviceWizardViewModel For(ConnectedDevice device)
    {
        return For(NokiaAccessoryCatalog.Resolve(device).Kind, device);
    }
}
