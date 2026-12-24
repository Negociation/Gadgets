using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceExtraSectionCatalog
{
    public const string ChargingSectionId = "carga";
    public const string WindowsInkSettingsSectionId = "configuracoes-windows-ink";
    public const string InsertAfterConnectOptionId = "usar";
    public const string InsertAfterCustomizeOptionId = "personalizar";
    public const string PhoneGlyph = "\uE8EA";
    public const string OpenExternalGlyph = "\uE8A7";
    public const string WindowsInkSettingsUri = "ms-settings:pen";
    public const string WindowsMouseSettingsSectionId = "configuracoes-mouse";
    public const string WindowsMouseSettingsUri = "ms-settings:mousetouchpad";
    public const string WindowsKeyboardSettingsSectionId = "configuracoes-teclado";
    public const string WindowsKeyboardSettingsUri = "ms-settings:typing";

    public static IReadOnlyList<DeviceExtraSection> For(
        AccessoryKind kind,
        bool isConnected,
        int? batteryPercent,
        bool isCharging,
        TimeSpan? remainingTime = null)
    {
        var sections = new List<DeviceExtraSection>();
        var charging = ChargingSection(kind, isConnected, batteryPercent, isCharging, remainingTime);
        if (charging != null)
        {
            sections.Add(charging);
        }

        var windowsInk = WindowsInkSettingsSection(kind);
        if (windowsInk != null)
        {
            sections.Add(windowsInk);
        }

        var mouseSettings = WindowsMouseSettingsSection(kind);
        if (mouseSettings != null)
        {
            sections.Add(mouseSettings);
        }

        var mouseKeyboardCenter = MouseKeyboardCenterSection(kind);
        if (mouseKeyboardCenter != null)
        {
            sections.Add(mouseKeyboardCenter);
        }

        var keyboardSettings = WindowsKeyboardSettingsSection(kind);
        if (keyboardSettings != null)
        {
            sections.Add(keyboardSettings);
        }

        return sections;
    }

    public static string StatusTextFor(int batteryPercent, bool isCharging)
    {
        if (batteryPercent >= 100)
        {
            return "Seu telefone está carregado.";
        }

        return isCharging
            ? "Seu telefone está carregando."
            : "Pronto para carregar.";
    }

    private static DeviceExtraSection? ChargingSection(
        AccessoryKind kind,
        bool isConnected,
        int? batteryPercent,
        bool isCharging,
        TimeSpan? remainingTime)
    {
        if (kind != AccessoryKind.WirelessCharger || !isConnected || batteryPercent is null)
        {
            return null;
        }

        var percent = batteryPercent.Value;
        var durationText = BatteryDurationText.Format(remainingTime);
        return new DeviceExtraSection(
            ChargingSectionId,
            DeviceExtraSectionKind.ChargingStatus,
            InsertAfterConnectOptionId,
            isVisible: true,
            percent,
            isCharging,
            percent + "%",
            StatusTextFor(percent, isCharging),
            PhoneGlyph,
            durationText,
            DurationHelpTextFor(isCharging, durationText));
    }

    private static DeviceExtraSection? WindowsInkSettingsSection(AccessoryKind kind)
    {
        if (!SurfaceAccessoryCatalog.IsPen(kind))
        {
            return null;
        }

        return new DeviceExtraSection(
            WindowsInkSettingsSectionId,
            DeviceExtraSectionKind.WindowsSettingsLaunch,
            InsertAfterCustomizeOptionId,
            isVisible: true,
            "Configurações",
            "Abre as configurações de Caneta e Windows Ink.",
            WindowsInkSettingsUri,
            OpenExternalGlyph);
    }

    private static DeviceExtraSection? WindowsMouseSettingsSection(AccessoryKind kind)
    {
        if (!SurfaceAccessoryCatalog.IsMouse(kind))
        {
            return null;
        }

        return new DeviceExtraSection(
            WindowsMouseSettingsSectionId,
            DeviceExtraSectionKind.WindowsSettingsLaunch,
            InsertAfterCustomizeOptionId,
            isVisible: true,
            "Configurações",
            "Abre as configurações de mouse e touchpad do Windows.",
            WindowsMouseSettingsUri,
            OpenExternalGlyph);
    }

    private static DeviceExtraSection? MouseKeyboardCenterSection(AccessoryKind kind)
    {
        if (!SurfaceHidCatalog.SupportsMouseKeyboardCenter(kind))
        {
            return null;
        }

        return new DeviceExtraSection(
            SurfaceMouseKeyboardCenter.SectionId,
            DeviceExtraSectionKind.WindowsSettingsLaunch,
            InsertAfterCustomizeOptionId,
            isVisible: true,
            "Mouse and Keyboard Center",
            "Abre o Mouse and Keyboard Center para personalizar este mouse.",
            SurfaceMouseKeyboardCenter.InstallUri,
            OpenExternalGlyph);
    }

    private static DeviceExtraSection? WindowsKeyboardSettingsSection(AccessoryKind kind)
    {
        if (!SurfaceAccessoryCatalog.IsKeyboard(kind))
        {
            return null;
        }

        return new DeviceExtraSection(
            WindowsKeyboardSettingsSectionId,
            DeviceExtraSectionKind.WindowsSettingsLaunch,
            InsertAfterCustomizeOptionId,
            isVisible: true,
            "Configurações",
            "Abre as configurações de digitação do Windows.",
            WindowsKeyboardSettingsUri,
            OpenExternalGlyph);
    }

    private static string DurationHelpTextFor(bool isCharging, string durationText)
    {
        if (string.IsNullOrWhiteSpace(durationText))
        {
            return string.Empty;
        }

        return isCharging
            ? "até que esteja completamente carregado"
            : "bateria restante";
    }
}
