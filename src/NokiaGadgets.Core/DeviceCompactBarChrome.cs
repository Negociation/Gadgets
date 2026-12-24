namespace NokiaGadgets.Core;

public enum DeviceCompactBarSurface
{
    Solid,
    DesktopAcrylic
}

public readonly struct DeviceCompactBarChrome
{
    private DeviceCompactBarChrome(bool showsBottomShadow, DeviceCompactBarSurface surface)
    {
        ShowsBottomShadow = showsBottomShadow;
        Surface = surface;
    }

    public bool ShowsBottomShadow { get; }

    public DeviceCompactBarSurface Surface { get; }

    public bool UsesDesktopAcrylic => Surface == DeviceCompactBarSurface.DesktopAcrylic;

    public static DeviceCompactBarChrome ForOverview()
    {
        return new DeviceCompactBarChrome(true, DeviceCompactBarSurface.DesktopAcrylic);
    }

    public static DeviceCompactBarChrome ForSection()
    {
        return new DeviceCompactBarChrome(true, DeviceCompactBarSurface.DesktopAcrylic);
    }

    public static bool ShowsIcon(string? iconKey)
    {
        return true;
    }

    public static bool ShowsReminderOverlay(string? iconKey)
    {
        return false;
    }
}
