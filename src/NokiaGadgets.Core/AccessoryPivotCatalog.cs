using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AccessoryPivotCatalog
{
    private static readonly AccessoryPivot[] Pivots =
    {
        new("Usar"),
        new("Encontrar"),
        new("Personalizar")
    };

    public static AccessoryExperience For(AccessoryKind kind, ushort? productId = null)
    {
        switch (kind)
        {
            case AccessoryKind.TreasureTag:
                return Treasure(includeAlert: true, includeMotion: false);
            case AccessoryKind.Valora:
                return Treasure(includeAlert: true, includeMotion: true);
            case AccessoryKind.TreasureTagMini:
                return Treasure(includeAlert: false, includeMotion: false);
            case AccessoryKind.WirelessCharger:
                return WirelessCharger();
            case AccessoryKind.Bh121:
            case AccessoryKind.Md12:
            case AccessoryKind.Bh907:
            case AccessoryKind.Bh940:
            case AccessoryKind.Bh222:
            case AccessoryKind.JblPlayUp:
            case AccessoryKind.JblPowerUp:
            case AccessoryKind.W820Bt:
                return ClassicAudio(kind);
            case AccessoryKind.SurfaceSlimPen2:
            case AccessoryKind.SurfaceSlimPen:
            case AccessoryKind.SurfacePen:
            case AccessoryKind.SurfaceHub2Pen:
                return SurfacePen();
            case AccessoryKind.SurfaceMouse:
                return SurfaceMouse(productId);
            case AccessoryKind.SurfaceArcMouse:
            case AccessoryKind.SurfacePrecisionMouse:
            case AccessoryKind.SurfaceMobileMouse:
                return Generic();
            case AccessoryKind.SurfaceKeyboard:
                return SurfaceKeyboard(productId);
            case AccessoryKind.SurfaceErgonomicKeyboard:
            case AccessoryKind.SurfaceKeyboardFingerprint:
                return Generic();
            case AccessoryKind.JblPortable:
                return JblPortable();
            case AccessoryKind.JblPartyBox:
                return JblPartyBox();
            case AccessoryKind.JblHeadphones:
                return JblHeadphones();
            case AccessoryKind.PairFreeHeadset:
                return PairFreeHeadset();
            case AccessoryKind.GenericAudioBluetooth:
            case AccessoryKind.GenericAudioWired:
                return Generic();
            default:
                return Generic();
        }
    }

    private static AccessoryExperience Treasure(bool includeAlert, bool includeMotion)
    {
        var useActions = new List<AccessoryAction>();
        var findActions = new List<AccessoryAction>();
        if (includeAlert)
        {
            useActions.Add(PlayAlert());
            useActions.Add(StopAlert());
            findActions.Add(PlayAlert());
            findActions.Add(StopAlert());
        }

        var customize = new List<CustomizeOption>
        {
            LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
            LocalChoice("reminder-icon", "Ícone do lembrete", "Ícone local usado para identificar o tag."),
            LocalToggle("quiet-zone", "Zonas de silêncio", "Desativa os alertas quando o PC estiver ligado a redes Wi-Fi selecionadas."),
            LocalToggle(QuietTimePolicy.EnabledOptionId, "Quiet Time", "Silencia os alertas da tag no horário programado."),
            LocalTime(QuietTimePolicy.StartOptionId, "Início do Quiet Time", "Horário em que o Quiet Time passa a valer."),
            LocalTime(QuietTimePolicy.EndOptionId, "Fim do Quiet Time", "Horário em que os alertas da tag voltam a valer."),
            GattToggle(
                "link-loss-alert",
                "Alerta de perda de conexão",
                "Grava o nível de alerta no serviço Link Loss.",
                NokiaUuids.LinkLoss,
                NokiaUuids.AlertLevel),
            GattSlider(
                "rssi-threshold",
                "Distância do alerta",
                "Limiar RSSI usado pelo Device Hub para o alerta de afastamento.",
                NokiaUuids.NokiaConfig,
                NokiaUuids.RssiThreshold,
                0,
                100),
            GattToggle(
                "proximity-audio",
                "Áudio de proximidade",
                "Liga ou desliga o áudio de proximidade do Treasure Tag.",
                NokiaUuids.NokiaConfig,
                NokiaUuids.ProximityAudio)
        };

        if (includeMotion)
        {
            customize.Add(GattToggle(
                "motion-detection",
                "Detecção de movimento",
                "Altera o bit 8 da característica Valora Settings.",
                NokiaUuids.NokiaConfig,
                NokiaUuids.ValoraSettings));
            customize.Add(GattSlider(
                "motion-threshold",
                "Sensibilidade do movimento",
                "Limiar do sensor de movimento do Treasure Tag Plus.",
                NokiaUuids.NokiaConfig,
                NokiaUuids.MotionSensorThreshold,
                0,
                100));
        }

        return new AccessoryExperience(Pivots, useActions, findActions, customize);
    }

    private static AccessoryExperience WirelessCharger()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
                GattToggle(
                    "battery-low-blink",
                    "Piscar com bateria fraca",
                    "Liga o pisca do carregador quando a bateria do aparelho estiver baixa.",
                    NokiaUuids.MyrskyService,
                    NokiaUuids.MyrskyBatteryLow),
                GattChoice(
                    "day-brightness",
                    "Brilho de luz diurno",
                    "Intervalos do carregador: desligado, baixo, médio ou alto.",
                    NokiaUuids.MyrskyService,
                    NokiaUuids.MyrskyLightIntensity),
                GattChoice(
                    "night-brightness",
                    "Brilho de luz noturno",
                    "Nível usado no intervalo noturno. O hardware tem uma única luz; o app troca o valor pelo horário.",
                    NokiaUuids.MyrskyService,
                    NokiaUuids.MyrskyLightIntensity),
                LocalTime("night-start", "Início da noite", "Horário em que o brilho noturno passa a valer."),
                LocalTime("night-end", "Fim da noite", "Horário em que o brilho diurno volta a valer.")
            });
    }

    private static AccessoryExperience ClassicAudio(AccessoryKind kind)
    {
        var options = new List<CustomizeOption>
        {
            LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo.")
        };

        if (kind == AccessoryKind.Bh121 || kind == AccessoryKind.Bh907 || kind == AccessoryKind.Bh222)
        {
            options.Add(LocalChoice(
                "voice-language",
                "Idioma da orientação por voz",
                "Opção do Device Hub enviada por RFCOMM/GAIA, sem comando GATT."));
            options.Add(LocalToggle(
                "multi-connection",
                "Conexão múltipla",
                "Permite parear o acessório com mais de um aparelho. No Device Hub isso ia por RPC."));
            options.Add(LocalChoice(
                "send-double-press",
                "Toque duplo no botão enviar",
                "Ação configurada no Device Hub para o botão de envio."));
            options.Add(LocalChoice(
                "send-long-press",
                "Toque longo no botão enviar",
                "Ação configurada no Device Hub para o botão de envio."));
            options.Add(LocalChoice(
                "menu-double-press",
                "Toque duplo no botão menu",
                "Ação configurada no Device Hub para o botão de menu."));
            options.Add(LocalChoice(
                "menu-long-press",
                "Toque longo no botão menu",
                "Ação configurada no Device Hub para o botão de menu."));
        }

        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            options);
    }

    private static AccessoryExperience SurfacePen()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
                LocalSlider(
                    SurfacePenPressureCurve.OptionId,
                    "Sensibilidade à pressão",
                    "Baixa exige mais força para uma linha espessa; alta exige menos força.",
                    SurfacePenPressureCurve.Minimum,
                    SurfacePenPressureCurve.Maximum)
            });
    }

    private static AccessoryExperience SurfaceMouse(ushort? productId)
    {
        var options = new List<CustomizeOption>
        {
            LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo.")
        };
        if (SurfaceHidCatalog.IsConfigurableMouse(productId))
        {
            options.Add(LocalSlider(
                SurfaceMouseSettings.DpiOptionId,
                "DPI",
                "Sensibilidade do ponteiro. O valor vai de 400 a 2400, em passos de 200.",
                SurfaceMouse2022Hid.MinimumDpi,
                SurfaceMouse2022Hid.MaximumDpi));
            options.Add(LocalToggle(
                SurfaceMouseSettings.ReverseWheelOptionId,
                "Inverter a roda",
                "Inverte a direção da rolagem."));
            if (productId == SurfaceHidCatalog.Mouse895OroProductId)
            {
                options.Add(LocalChoice(
                    SurfaceMouseSettings.ButtonAssignmentOptionId,
                    "Botão de ação",
                    "Ação do botão extra deste mouse."));
            }

            options.Add(LocalAction(
                SurfaceMouseSettings.ResetOptionId,
                "Restaurar padrões",
                "Restaura DPI, roda e botões deste mouse."));
        }

        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            options);
    }

    private static AccessoryExperience SurfaceKeyboard(ushort? productId)
    {
        var options = new List<CustomizeOption>
        {
            LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo.")
        };
        if (SurfaceHidCatalog.IsConfigurableKeyboard(productId))
        {
            options.Add(LocalChoice(
                SurfaceKeyboardSettings.EmojiKeyOptionId,
                "Tecla de emoji",
                "Escolhe se a tecla abre o painel de emoji ou o menu Iniciar."));
            options.Add(LocalAction(
                SurfaceKeyboardSettings.ResetOptionId,
                "Restaurar padrões",
                "Restaura a tecla de emoji deste teclado."));
        }

        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            options);
    }

    private static AccessoryExperience JblPortable()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
                LocalInfo("jbl-equalizer", "Equalizador", "Curva enviada ao alto-falante pelo protocolo JBL Portable.")
            });
    }

    private static AccessoryExperience JblPartyBox()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
                LocalSlider("jbl-volume", "Volume", "Volume do PartyBox de 0 a 32.", 0, 32),
                LocalToggle("jbl-mute", "Mudo", "Silencia o PartyBox."),
                LocalChoice("jbl-bass-boost", "Bass boost", "Desligado, nível 1 ou nível 2."),
                LocalToggle("jbl-feedback-tone", "Tons de feedback", "Liga ou desliga os tons do alto-falante."),
                LocalToggle("jbl-volume-boost", "Volume boost", "Aumenta o volume máximo do PartyBox."),
                LocalToggle("jbl-lock-panel", "Travar painel", "Trava os botões do painel superior."),
                LocalToggle("jbl-lights", "Luzes", "Liga ou desliga o show de luzes."),
                LocalChoice("jbl-light-pattern", "Padrão de luz", "Padrão do show de luzes."),
                LocalInfo("jbl-equalizer", "Equalizador", "Graves, médios e agudos do PartyBox.")
            });
    }

    private static AccessoryExperience JblHeadphones()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
                LocalChoice("jbl-noise-control", "Controle de ruído", "Desligado, cancelamento, Ambient Aware ou TalkThru nos modelos Harman.")
            });
    }

    private static AccessoryExperience PairFreeHeadset()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo."),
                LocalInfo("pairfree-status", "Protocolo da marca", "Ícone genérico por enquanto. Bateria BLE padrão quando o aparelho expõe 0x180F. ANC e equalizer da marca ainda não foram portados.")
            });
    }

    private static AccessoryExperience Generic()
    {
        return new AccessoryExperience(
            Pivots,
            Array.Empty<AccessoryAction>(),
            Array.Empty<AccessoryAction>(),
            new[]
            {
                LocalText("accessory-name", "Nome do acessório", "Nome exibido neste aplicativo.")
            });
    }

    private static AccessoryAction PlayAlert()
    {
        return new AccessoryAction(
            "play-alert",
            "Tocar alerta",
            NokiaUuids.ImmediateAlert,
            NokiaUuids.AlertLevel,
            1,
            true,
            true);
    }

    private static AccessoryAction StopAlert()
    {
        return new AccessoryAction(
            "stop-alert",
            "Parar alerta",
            NokiaUuids.ImmediateAlert,
            NokiaUuids.AlertLevel,
            0,
            true,
            true);
    }

    private static CustomizeOption LocalInfo(string id, string title, string description)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Info, null, null, false);
    }

    private static CustomizeOption LocalText(string id, string title, string description)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Text, null, null, false);
    }

    private static CustomizeOption LocalToggle(string id, string title, string description)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Toggle, null, null, false);
    }

    private static CustomizeOption LocalChoice(string id, string title, string description)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Choice, null, null, false);
    }

    private static CustomizeOption GattToggle(string id, string title, string description, Guid serviceUuid, Guid characteristicUuid)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Toggle, serviceUuid, characteristicUuid, true);
    }

    private static CustomizeOption GattChoice(
        string id,
        string title,
        string description,
        Guid serviceUuid,
        Guid characteristicUuid)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Choice, serviceUuid, characteristicUuid, true);
    }

    private static CustomizeOption LocalSlider(string id, string title, string description, int minimum, int maximum)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Slider, null, null, false, minimum, maximum);
    }

    private static CustomizeOption LocalTime(string id, string title, string description)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Time, null, null, false);
    }

    private static CustomizeOption LocalAction(string id, string title, string description)
    {
        return new CustomizeOption(id, title, description, CustomizeControlKind.Action, null, null, false);
    }

    private static CustomizeOption GattSlider(
        string id,
        string title,
        string description,
        Guid serviceUuid,
        Guid characteristicUuid,
        int minimum,
        int maximum)
    {
        return new CustomizeOption(
            id,
            title,
            description,
            CustomizeControlKind.Slider,
            serviceUuid,
            characteristicUuid,
            true,
            minimum,
            maximum);
    }
}
