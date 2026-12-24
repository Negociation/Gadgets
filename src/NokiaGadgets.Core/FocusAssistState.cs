namespace NokiaGadgets.Core;

public static class FocusAssistState
{
    public const string UnrestrictedProfileToken = "QuietHoursProfile.Unrestricted";

    public static bool IsActive(string? stored)
    {
        return string.Equals(stored?.Trim(), "1", StringComparison.Ordinal);
    }

    public static string Encode(bool active)
    {
        return active ? "1" : "0";
    }

    public static bool IsProfileActive(string? profile)
    {
        if (string.IsNullOrWhiteSpace(profile))
        {
            return false;
        }

        return profile!.IndexOf(UnrestrictedProfileToken, StringComparison.OrdinalIgnoreCase) < 0
            && profile.IndexOf("QuietHoursProfile.", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
