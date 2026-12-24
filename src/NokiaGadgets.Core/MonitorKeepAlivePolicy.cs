namespace NokiaGadgets.Core;

public static class MonitorKeepAlivePolicy
{
    public static bool ShouldKeepRunning(bool backgroundEnabled, bool autoWizardEnabled, bool uiOpen = false)
    {
        return backgroundEnabled || autoWizardEnabled || uiOpen;
    }

    public static bool ShouldLaunchDesktopMonitor(
        bool backgroundEnabled,
        bool backgroundAllowed,
        bool autoWizardEnabled,
        bool uiOpen)
    {
        if (!ShouldKeepRunning(backgroundEnabled, autoWizardEnabled, uiOpen))
        {
            return false;
        }

        if (backgroundEnabled && !backgroundAllowed && !autoWizardEnabled && !uiOpen)
        {
            return false;
        }

        return true;
    }
}
