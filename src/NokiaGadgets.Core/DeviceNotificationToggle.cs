namespace NokiaGadgets.Core;

public static class DeviceNotificationToggle
{
    public static string StoredValue(bool isOn)
    {
        return isOn ? "1" : "0";
    }

    public static bool IsOn(string? storedValue)
    {
        return string.Equals(storedValue, "1", StringComparison.Ordinal);
    }

    public static bool ShouldPersist(
        string? optionId,
        string? storedValue,
        string? nextValue,
        bool isUserChange = true)
    {
        if (string.IsNullOrWhiteSpace(optionId) || string.IsNullOrWhiteSpace(nextValue))
        {
            return false;
        }

        if (!isUserChange && IsOn(storedValue) && !IsOn(nextValue))
        {
            return false;
        }

        return !string.Equals(storedValue, nextValue, StringComparison.Ordinal);
    }
}
