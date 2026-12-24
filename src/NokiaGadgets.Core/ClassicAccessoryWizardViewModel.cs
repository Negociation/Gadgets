using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class ClassicAccessoryWizardViewModel : DeviceWizardViewModel
{
    public ClassicAccessoryWizardViewModel(ConnectedDevice device, string accessoryName, string imageKey)
        : base(
            device,
            "Você emparelhou com um " + accessoryName + ".",
            string.IsNullOrWhiteSpace(device.Name) ? accessoryName : device.Name,
            "#0078D4",
            Bh121WizardViewModel.NameOnlySteps(imageKey))
    {
    }
}
