using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class TreasureTagWizardViewModel : DeviceWizardViewModel
{
    public const string OrangeAccentHex = "#ED6950";

    public TreasureTagWizardViewModel(ConnectedDevice device, AccessoryKind kind)
        : base(
            device,
            "Você tem um novo Treasure Tag. Vamos configurá-lo e aprender mais sobre ele.",
            DefaultNameFor(device, kind),
            AccentFor(kind),
            StepsFor(kind))
    {
    }

    private static string AccentFor(AccessoryKind kind)
    {
        return kind == AccessoryKind.TreasureTag || kind == AccessoryKind.TreasureTagMini
            ? OrangeAccentHex
            : "#00B294";
    }

    private static string DefaultNameFor(ConnectedDevice device, AccessoryKind kind)
    {
        var label = kind == AccessoryKind.TreasureTagMini
            ? "Treasure Tag Mini"
            : kind == AccessoryKind.Valora
                ? "Treasure Tag Plus"
                : "Treasure Tag";
        if (!string.IsNullOrWhiteSpace(device.Name)
            && device.Name.IndexOf("Treasure", StringComparison.OrdinalIgnoreCase) < 0
            && device.Name.IndexOf("Nokia Tag", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return device.Name;
        }

        return "Meu sensor " + label;
    }

    private static DeviceWizardStep[] StepsFor(AccessoryKind kind)
    {
        var name = new DeviceWizardStep(
            "Comece nomeando seu sensor para identificá-lo com mais facilidade.",
            ImageFor(kind),
            true);
        var icon = new DeviceWizardStep(
            "Em seguida, escolha um ícone para representar o item ao qual seu sensor está fixado.",
            ImageFor(kind),
            false,
            true);

        if (kind == AccessoryKind.TreasureTagMini)
        {
            return new[]
            {
                name,
                icon,
                new DeviceWizardStep(
                    "Você será notificado se esquecer o seu sensor.",
                    ImageFor(kind),
                    false,
                    false,
                    TreasureTagWizardAnimation.Proximity)
            };
        }

        return new[]
        {
            name,
            icon,
            new DeviceWizardStep(
                "Você será notificado se esquecer seu sensor ou seu telefone.",
                ImageFor(kind),
                false,
                false,
                TreasureTagWizardAnimation.Proximity),
            new DeviceWizardStep(
                "Se você perder seu telefone, pressione o botão no sensor para ajudá-lo a encontrar.",
                ImageFor(kind),
                false,
                false,
                TreasureTagWizardAnimation.Button)
        };
    }

    private static string ImageFor(AccessoryKind kind)
    {
        return kind == AccessoryKind.TreasureTagMini
            ? "Tutorial_TreasureTagMini_Medium"
            : kind == AccessoryKind.Valora
                ? "FTU_Valora"
                : kind == AccessoryKind.TreasureTag
                    ? "Tutorial_TreasureTag_Medium"
                    : "FTU_TreasureTag";
    }
}
