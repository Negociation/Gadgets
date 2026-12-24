namespace NokiaGadgets.Core;

public static class TreasureTagInclusionChrome
{
    public static bool CanEditApps(bool alertEnabled)
    {
        return alertEnabled;
    }

    public static bool DisplayedAlert(bool alertEnabled, bool included)
    {
        return alertEnabled && included;
    }

    public static string HelpKey(bool alertEnabled)
    {
        return alertEnabled ? UiStringKeys.DeviceInclusionHelp : UiStringKeys.DeviceInclusionDisabledHelp;
    }
}
