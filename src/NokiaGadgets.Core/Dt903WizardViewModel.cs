using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class Dt903WizardViewModel : DeviceWizardViewModel
{
    public Dt903WizardViewModel(ConnectedDevice device)
        : base(
            device,
            "Você tem um novo carregador. Vamos configurá-lo e aprender mais sobre ele agora mesmo.",
            "Carregador sem fio",
            DeviceWizardAccent.System,
            new[]
            {
                new DeviceWizardStep(
                    "Comece nomeando seu sensor para identificá-lo com mais facilidade.",
                    "Tutorial_Myrsky",
                    true),
                new DeviceWizardStep(
                    "Dica: você pode configurar seu carregador para piscar quando a bateria do seu dispositivo estiver fraca.",
                    "Tutorial_Myrsky_Pulse",
                    false),
                new DeviceWizardStep(
                    "Dica: personalize as configurações de notificação luminosa aqui no Gadgets.",
                    "Tutorial_Myrsky_Configure",
                    false)
            })
    {
        if (string.IsNullOrWhiteSpace(device.Name)
            || device.Name.IndexOf("Wireless Charger", StringComparison.OrdinalIgnoreCase) >= 0
            || device.Name.IndexOf("DT-903", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            DeviceName = DefaultName;
        }
    }
}
