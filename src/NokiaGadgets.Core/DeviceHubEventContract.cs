namespace NokiaGadgets.Core;

public static class DeviceHubEventContract
{
    public const string TaskName = "NokiaGadgetsDeviceHubEvents";
    public const string TaskEntryPoint = "NokiaGadgets.Background.DeviceHubEventTask";
    public const string TriggerQualifier = TaskEntryPoint;
}
