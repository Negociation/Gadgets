namespace NokiaGadgets.Core;

public static class AccessoryNotificationPolicy
{
    public static bool ShouldShowConnectToast(bool wasConnected, bool isConnected, string? choice)
    {
        return !wasConnected
            && isConnected
            && DeviceChoiceIds.IsShow(choice);
    }

    public static bool ShouldShowDisconnectToast(bool wasConnected, bool isConnected, string? choice)
    {
        return wasConnected
            && !isConnected
            && DeviceChoiceIds.IsShow(choice);
    }

    public static bool ShouldShowLowBatteryToast(
        int? previousPercent,
        int? currentPercent,
        bool isConnected,
        string? choice)
    {
        if (!isConnected
            || currentPercent is null
            || !DeviceChoiceIds.IsShow(choice))
        {
            return false;
        }

        var previousStep = previousPercent is int previous
            ? LowBatteryStepFor(previous)
            : int.MaxValue;
        return LowBatteryStepFor(currentPercent.Value) < previousStep;
    }

    public static bool IsLowBattery(int? percent)
    {
        return percent is int value && LowBatteryStepFor(value) != int.MaxValue;
    }

    private static int LowBatteryStepFor(int percent)
    {
        foreach (var step in DeviceNotificationCatalog.LowBatterySteps)
        {
            if (percent <= step)
            {
                return step;
            }
        }

        return int.MaxValue;
    }
}
