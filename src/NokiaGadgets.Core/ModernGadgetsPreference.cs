namespace NokiaGadgets.Core;

public static class ModernGadgetsPreference
{
    public const bool DefaultEnabled = false;
    public const string Title = "Usar Gadgets moderno";
    public const string Description = "No telefone, lê bateria e estado gravados pelo serviço Nokia e deixa o Gadgets legado de lado. O serviço muda imediatamente; feche e abra o app para aplicar a alteração em todas as telas.";
    public const string DropFolderName = "devicehub-drop";
    public const string LegacyPackageFamilyName = "NokiaCorporation.DeviceHub";
    public const string ModernPackageFamilyName = "NokiaGadgets.Uwp_x0pjpdht0k6c4";
    public const string ModernAumid = ModernPackageFamilyName + "!App";

    public static bool IsEnabled(object? storedValue)
    {
        if (storedValue is bool flag)
        {
            return flag;
        }

        if (storedValue is string text && bool.TryParse(text, out var parsed))
        {
            return parsed;
        }

        return DefaultEnabled;
    }

    public static bool UsesModernClient(bool isDesktop, object? storedValue)
    {
        return !isDesktop && IsEnabled(storedValue);
    }
}
