using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceNotificationCatalog
{
    public const string CategoryTitle = "Notificações";
    public const string CategoryId = "notificacoes";
    public const string ConnectOptionId = "notify-on-connect";
    public const string BatteryLowOptionId = "notify-on-battery-low";
    public const string MuteOptionId = "mute-alert";
    public const string LedOptionId = "notification-blink";
    public const string ExclusionOptionId = "notification-exclusions";
    public const string TagAlertOptionId = "notification-tag-alert";
    public const string InclusionOptionId = "notification-inclusions";
    public const string FocusOptionId = "notification-focus";
    public const string NoActionChoice = DeviceChoiceIds.None;
    public const string ShowNotificationChoice = DeviceChoiceIds.Show;

    public static IReadOnlyList<int> LowBatterySteps { get; } = new[] { 5, 10, 15, 20 };

    private static readonly string[] ActionChoices =
    {
        NoActionChoice,
        ShowNotificationChoice
    };

    public static DeviceNotificationOption ParentConnectOption { get; } = new(
        ConnectOptionId,
        "Quando eu conectar ou desconectar este acessório",
        "Escolha o que o aplicativo faz quando este acessório se conectar ou desconectar.",
        DeviceNotificationControlKind.Choice,
        isParentOption: true,
        ActionChoices);

    public static IReadOnlyList<DeviceNotificationOption> For(AccessoryKind kind)
    {
        var options = new List<DeviceNotificationOption> { ParentConnectOption };

        if (AccessoryBatteryCatalog.HasAccessoryBattery(kind))
        {
            options.Add(new DeviceNotificationOption(
                BatteryLowOptionId,
                "Quando a bateria deste acessório estiver fraca",
                "Escolha o que o aplicativo faz quando a bateria deste acessório estiver baixa.",
                DeviceNotificationControlKind.Choice,
                isParentOption: false,
                ActionChoices));
        }

        if (TreasureTagMuteChrome.AppliesTo(kind))
        {
            options.Add(new DeviceNotificationOption(
                MuteOptionId,
                "Silenciar o alerta de afastamento",
                "Quando ligado, o Treasure Tag não toca se a conexão cair.",
                DeviceNotificationControlKind.Toggle,
                isParentOption: false));
        }

        if (kind == AccessoryKind.WirelessCharger)
        {
            options.Add(new DeviceNotificationOption(
                LedOptionId,
                "Ativar Notificação LED no dispositivo",
                "Liga o pisca do carregador para notificações.",
                DeviceNotificationControlKind.Toggle,
                isParentOption: false));
            options.Add(new DeviceNotificationOption(
                ExclusionOptionId,
                "Exclusões",
                "Escolha quais aplicativos não devem piscar o carregador.",
                DeviceNotificationControlKind.Navigate,
                isParentOption: false));
            options.Add(FocusOption());
        }

        if (TreasureTagCustomizeChrome.ShowsPlaySound(kind))
        {
            options.Add(new DeviceNotificationOption(
                TagAlertOptionId,
                "Ativar alerta na tag para notificações",
                "Liga o toque do Treasure Tag para as notificações do Windows.",
                DeviceNotificationControlKind.Toggle,
                isParentOption: false));
            options.Add(new DeviceNotificationOption(
                InclusionOptionId,
                "Aplicativos",
                "Os aplicativos começam desligados. Ative só os que devem tocar a tag.",
                DeviceNotificationControlKind.Navigate,
                isParentOption: false));
            options.Add(FocusOption());
        }

        return options;
    }

    public static string DefaultToggleValue(string? optionId)
    {
        return string.Equals(optionId, FocusOptionId, StringComparison.Ordinal) ? "1" : "0";
    }

    public static bool IsAppListOption(string? optionId)
    {
        return string.Equals(optionId, ExclusionOptionId, StringComparison.Ordinal)
            || string.Equals(optionId, InclusionOptionId, StringComparison.Ordinal);
    }

    private static DeviceNotificationOption FocusOption()
    {
        return new DeviceNotificationOption(
            FocusOptionId,
            "Considerar o modo Foco",
            "Quando ligado, o acessório fica quieto enquanto o Foco ou as Quiet Hours do Windows estiverem ativos.",
            DeviceNotificationControlKind.Toggle,
            isParentOption: false);
    }
}
