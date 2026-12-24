using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiWizardCopy
    {
        public static string Title()
        {
            return UiCopy.Get(UiStringKeys.WizardTitle);
        }

        public static string Greeting(DeviceWizardViewModel wizard)
        {
            var kind = NokiaAccessoryCatalog.Resolve(wizard.Device).Kind;
            switch (kind)
            {
                case AccessoryKind.WirelessCharger:
                    return UiCopy.Get(UiStringKeys.WizardChargerGreeting);
                case AccessoryKind.TreasureTag:
                case AccessoryKind.TreasureTagMini:
                case AccessoryKind.Valora:
                    return UiCopy.Get(UiStringKeys.WizardTagGreeting);
                default:
                    return UiCopy.Format(UiStringKeys.WizardClassicGreeting, AccessoryName(wizard, kind));
            }
        }

        public static string DefaultName(DeviceWizardViewModel wizard)
        {
            var kind = NokiaAccessoryCatalog.Resolve(wizard.Device).Kind;
            if (kind == AccessoryKind.WirelessCharger)
            {
                return UiCopy.Get(UiStringKeys.WizardChargerDefaultName);
            }

            if (kind == AccessoryKind.TreasureTag
                || kind == AccessoryKind.TreasureTagMini
                || kind == AccessoryKind.Valora)
            {
                if (!string.IsNullOrWhiteSpace(wizard.Device.Name)
                    && wizard.Device.Name.IndexOf("Treasure", System.StringComparison.OrdinalIgnoreCase) < 0
                    && wizard.Device.Name.IndexOf("Nokia Tag", System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return wizard.Device.Name;
                }

                return UiCopy.Format(UiStringKeys.WizardMySensor, TreasureLabel(kind));
            }

            if (kind == AccessoryKind.Unknown && string.IsNullOrWhiteSpace(wizard.Device.Name))
            {
                return UiCopy.Get(UiStringKeys.WizardBluetoothAccessory);
            }

            return wizard.DefaultName;
        }

        public static string Tip(DeviceWizardViewModel wizard)
        {
            var tip = wizard.CurrentStep.Tip;
            if (tip == "Comece nomeando seu sensor para identificá-lo com mais facilidade.")
            {
                return UiCopy.Get(UiStringKeys.WizardNameTip);
            }

            if (tip == "Dica: você pode configurar seu carregador para piscar quando a bateria do seu dispositivo estiver fraca.")
            {
                return UiCopy.Get(UiStringKeys.WizardChargerTipPulse);
            }

            if (tip == "Dica: personalize as configurações de notificação luminosa aqui no Gadgets.")
            {
                return UiCopy.Get(UiStringKeys.WizardChargerTipConfigure);
            }

            if (tip == "Em seguida, escolha um ícone para representar o item ao qual seu sensor está fixado.")
            {
                return UiCopy.Get(UiStringKeys.WizardTagIconTip);
            }

            if (tip == "Você será notificado se esquecer o seu sensor.")
            {
                return UiCopy.Get(UiStringKeys.WizardTagMiniLost);
            }

            if (tip == "Você será notificado se esquecer seu sensor ou seu telefone.")
            {
                return UiCopy.Get(UiStringKeys.WizardTagLost);
            }

            if (tip == "Se você perder seu telefone, pressione o botão no sensor para ajudá-lo a encontrar.")
            {
                return UiCopy.Get(UiStringKeys.WizardTagFindPhone);
            }

            return tip;
        }

        public static string NextTitle(DeviceWizardViewModel wizard)
        {
            return wizard.IsLastStep
                ? UiCopy.Get(UiStringKeys.WizardDone)
                : UiCopy.Get(UiStringKeys.WizardNext);
        }

        private static string AccessoryName(DeviceWizardViewModel wizard, AccessoryKind kind)
        {
            if (kind == AccessoryKind.Unknown && string.IsNullOrWhiteSpace(wizard.Device.Name))
            {
                return UiCopy.Get(UiStringKeys.WizardBluetoothAccessory);
            }

            return string.IsNullOrWhiteSpace(wizard.Device.Name) ? wizard.DefaultName : wizard.Device.Name;
        }

        private static string TreasureLabel(AccessoryKind kind)
        {
            if (kind == AccessoryKind.TreasureTagMini)
            {
                return "Treasure Tag Mini";
            }

            return kind == AccessoryKind.Valora ? "Treasure Tag Plus" : "Treasure Tag";
        }
    }
}
