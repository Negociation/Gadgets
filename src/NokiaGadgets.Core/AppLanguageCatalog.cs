namespace NokiaGadgets.Core;

public static class AppLanguageCatalog
{
    public const string SystemDisplayName = "Padrão do sistema";

    public static IReadOnlyList<AppLanguageOption> Supported { get; } = new[]
    {
        new AppLanguageOption("pt-BR", "Português (Brasil)"),
        new AppLanguageOption("en-US", "English"),
        new AppLanguageOption("es-ES", "Español"),
        new AppLanguageOption("nl-NL", "Nederlands"),
        new AppLanguageOption("id-ID", "Bahasa Indonesia"),
        new AppLanguageOption("it-IT", "Italiano"),
        new AppLanguageOption("pl-PL", "Polski")
    };

    public static string Normalize(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return string.Empty;
        }

        var value = tag!.Trim();
        return Supported.Any(option => option.Tag.Equals(value, StringComparison.OrdinalIgnoreCase))
            ? Supported.First(option => option.Tag.Equals(value, StringComparison.OrdinalIgnoreCase)).Tag
            : string.Empty;
    }

    public static string DisplayName(string? tag)
    {
        var normalized = Normalize(tag);
        if (string.IsNullOrEmpty(normalized))
        {
            return SystemDisplayName;
        }

        return Supported.First(option => option.Tag == normalized).DisplayName;
    }
}
