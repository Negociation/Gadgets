using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceOptionCatalog
{
    public static IReadOnlyList<DeviceOption> For(AccessoryKind kind, bool isConnected = false)
    {
        var experience = AccessoryPivotCatalog.For(kind);
        var use = DeviceUseSection.For(isConnected);
        var useOption = kind == AccessoryKind.Dt910 || kind == AccessoryKind.Cr200
            ? new DeviceOption("usar", "Usar", "Este acessório entra no aplicativo quando a tag NFC é lida.", DeviceOptionActionKind.None)
            : kind == AccessoryKind.GenericAudioWired
                ? new DeviceOption(
                    "usar",
                    "Usar",
                    isConnected
                        ? "Este áudio com fio está conectado ao computador."
                        : "Conecte o cabo ou o USB deste áudio para usá-lo.",
                    DeviceOptionActionKind.None)
                : new DeviceOption("usar", "Usar", use.Description, DeviceOptionActionKind.InlineConnect, use.ActionTitle);
        var options = new List<DeviceOption> { useOption };
        if (TreasureTagCustomizeChrome.ShowsPlaySound(kind))
        {
            options.Add(new DeviceOption(
                "play-sound",
                "Reproduzir som",
                "Toque o alerta do sensor para encontrá-lo ou o telefone.",
                DeviceOptionActionKind.InlinePlayAlert,
                "Reproduzir som"));
        }

        options.Add(new DeviceOption("fixar", "Fixar no Início", "Fixa ou desafixa a Live Tile deste gadget na tela Inicial.", DeviceOptionActionKind.InlinePin));
        options.Add(new DeviceOption("encontrar", "Encontrar", DescriptionForFind(experience)));
        options.Add(new DeviceOption("personalizar", "Personalizar", DescriptionForCustomize(experience)));
        return options;
    }

    private static string DescriptionForFind(AccessoryExperience experience)
    {
        return experience.FindActions.Count == 0
            ? "Última conexão conhecida deste aparelho."
            : "Localize o aparelho e toque o alerta quando ele estiver conectado.";
    }

    private static string DescriptionForCustomize(AccessoryExperience experience)
    {
        return experience.CustomizeOptions.Count == 0
            ? "Ajustes disponíveis para este aparelho."
            : "Nome, alertas e demais ajustes deste aparelho.";
    }
}
