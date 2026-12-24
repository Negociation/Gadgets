namespace NokiaGadgets.Core;

public static class DeviceChoiceIds
{
    public const string None = "none";
    public const string Show = "show";
    public const string Off = "off";
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";
    public const string English = "english";
    public const string Chinese = "chinese";
    public const string Call = "call";
    public const string DialLast = "dial-last";
    public const string VoiceCommand = "voice-command";
    public const string Keys = "keys";
    public const string Bag = "bag";
    public const string Wallet = "wallet";
    public const string Backpack = "backpack";
    public const string Other = "other";
    public const string Default = "default";

    public static string Migrate(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return stored ?? string.Empty;
        }

        var value = stored.Trim();
        if (IsKnownId(value))
        {
            return value;
        }

        return LegacyToId(value) ?? value;
    }

    public static bool IsShow(string? stored)
    {
        return string.Equals(Migrate(stored), Show, StringComparison.Ordinal);
    }

    public static bool NeedsMigration(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return false;
        }

        var migrated = Migrate(stored);
        return !string.Equals(stored.Trim(), migrated, StringComparison.Ordinal);
    }

    private static bool IsKnownId(string value)
    {
        return value is None or Show or Off or Low or Medium or High
            or English or Chinese or Call or DialLast or VoiceCommand
            or Keys or Bag or Wallet or Backpack or Other or Default;
    }

    private static string? LegacyToId(string value)
    {
        if (EqualsLegacy(value, "Nenhuma Ação")) return None;
        if (EqualsLegacy(value, "Mostrar Notificação")) return Show;
        if (EqualsLegacy(value, "Desligado")) return Off;
        if (EqualsLegacy(value, "Baixo")) return Low;
        if (EqualsLegacy(value, "Médio")) return Medium;
        if (EqualsLegacy(value, "Alto")) return High;
        if (EqualsLegacy(value, "Inglês")) return English;
        if (EqualsLegacy(value, "Chinês")) return Chinese;
        if (EqualsLegacy(value, "Chamar")) return Call;
        if (EqualsLegacy(value, "Discar último número")) return DialLast;
        if (EqualsLegacy(value, "Comando de voz")) return VoiceCommand;
        if (EqualsLegacy(value, "Chaves")) return Keys;
        if (EqualsLegacy(value, "Bolsa")) return Bag;
        if (EqualsLegacy(value, "Carteira")) return Wallet;
        if (EqualsLegacy(value, "Mochila")) return Backpack;
        if (EqualsLegacy(value, "Outro")) return Other;
        if (EqualsLegacy(value, "Padrão")) return Default;
        return null;
    }

    private static bool EqualsLegacy(string value, string legacy)
    {
        return string.Equals(value, legacy, StringComparison.OrdinalIgnoreCase);
    }
}
