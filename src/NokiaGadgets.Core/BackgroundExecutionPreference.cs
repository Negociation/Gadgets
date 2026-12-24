namespace NokiaGadgets.Core;

public static class BackgroundExecutionPreference
{
    public const bool DefaultEnabled = false;
    public const string Title = "Executar em segundo plano";
    public const string Description = "Mantém a extensão desktop escutando os gadgets e o aplicativo dispara as notificações mesmo fechado.";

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
