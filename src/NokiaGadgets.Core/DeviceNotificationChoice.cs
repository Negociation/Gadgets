namespace NokiaGadgets.Core;

public static class DeviceNotificationChoice
{
    public static string ResolveSavedChoice(string? selectedChoice, string? boundChoice)
    {
        return ResolveSavedChoice(selectedChoice, comboChoice: null, boundChoice);
    }

    public static string ResolveSavedChoice(string? selectedChoice, string? comboChoice, string? boundChoice)
    {
        if (!string.IsNullOrWhiteSpace(selectedChoice))
        {
            return selectedChoice!.Trim();
        }

        if (!string.IsNullOrWhiteSpace(comboChoice))
        {
            return comboChoice!.Trim();
        }

        return boundChoice ?? string.Empty;
    }

    public static string ResolveDisplayedChoice(string? storedChoice, IReadOnlyList<string>? choices)
    {
        var migrated = DeviceChoiceIds.Migrate(storedChoice);
        if (choices != null
            && !string.IsNullOrWhiteSpace(migrated)
            && choices.Contains(migrated))
        {
            return migrated;
        }

        return DeviceNotificationCatalog.NoActionChoice;
    }

    public static bool ShouldSaveChoice(string? selectedChoice, string? storedChoice, bool isUserChange)
    {
        if (!isUserChange || string.IsNullOrWhiteSpace(selectedChoice))
        {
            return false;
        }

        return !string.Equals(selectedChoice!.Trim(), storedChoice, StringComparison.Ordinal);
    }
}
