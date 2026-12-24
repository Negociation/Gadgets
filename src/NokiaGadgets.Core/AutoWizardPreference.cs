namespace NokiaGadgets.Core;

public static class AutoWizardPreference
{
    public const bool DefaultEnabled = true;
    public const string Title = "Iniciar Device Wizard automaticamente";
    public const string Description = "Quando um acessório compatível se conectar, o app abre o assistente de configuração.";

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
}
