using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class Bh121WizardViewModel : DeviceWizardViewModel
{
    public Bh121WizardViewModel(ConnectedDevice device)
        : base(
            device,
            "Você emparelhou com um Nokia BH-121.",
            string.IsNullOrWhiteSpace(device.Name) ? "Nokia BH-121" : device.Name,
            "#0078D4",
            NameOnlySteps("FTU_Guru"))
    {
    }

    internal static DeviceWizardStep[] NameOnlySteps(string imageKey)
    {
        return new[]
        {
            new DeviceWizardStep(
                "Comece nomeando seu sensor para identificá-lo com mais facilidade.",
                imageKey,
                true)
        };
    }
}
