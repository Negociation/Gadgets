using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagAlertPolicy
{
    public const byte KeyPressMode = 2;

    public const string LinkLossOptionId = "link-loss-alert";

    public const string QuietZoneOptionId = "quiet-zone";

    public const string LinkLossActiveDefault = "1";

    public const string QuietZoneInactiveDefault = "0";

    public static readonly TimeSpan DebounceWindow = TimeSpan.FromSeconds(2);

    public static bool AppliesToFindPhone(AccessoryKind kind)
    {
        return kind is AccessoryKind.TreasureTag or AccessoryKind.Valora;
    }

    public static bool AppliesToLostTag(AccessoryKind kind)
    {
        return kind is AccessoryKind.TreasureTag or AccessoryKind.TreasureTagMini or AccessoryKind.Valora;
    }

    public static bool AppliesToMotion(AccessoryKind kind)
    {
        return kind == AccessoryKind.Valora;
    }

    public static bool IsPressed(byte value)
    {
        return value != 0;
    }

    public static bool IsMuted(IDeviceNotificationSettings settings, string bluetoothAddress, AccessoryKind kind)
    {
        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (!TreasureTagMuteChrome.AppliesTo(kind))
        {
            return false;
        }

        return TreasureTagMuteChrome.IsMuted(
            settings.Read(bluetoothAddress, DeviceNotificationCatalog.MuteOptionId, "0"));
    }

    public static bool IsLinkLossAlertActive(IDeviceNotificationSettings settings, string bluetoothAddress)
    {
        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        return DeviceNotificationToggle.IsOn(
            settings.Read(bluetoothAddress, LinkLossOptionId, LinkLossActiveDefault));
    }

    public static bool IsLinkLossAlertActive(
        IDeviceNotificationSettings settings,
        string bluetoothAddress,
        AccessoryKind kind)
    {
        return IsLinkLossAlertActive(settings, bluetoothAddress) && !IsMuted(settings, bluetoothAddress, kind);
    }

    public static bool IsQuietZoneActive(IDeviceNotificationSettings settings, string bluetoothAddress)
    {
        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        return DeviceNotificationToggle.IsOn(
            settings.Read(bluetoothAddress, QuietZoneOptionId, QuietZoneInactiveDefault));
    }

    public static string MuteValueForLinkLoss(bool isLinkLossActive)
    {
        return DeviceNotificationToggle.StoredValue(!isLinkLossActive);
    }

    public static string DefaultToggleValue(string? optionId)
    {
        return string.Equals(optionId, LinkLossOptionId, StringComparison.Ordinal)
            ? LinkLossActiveDefault
            : "0";
    }
}
