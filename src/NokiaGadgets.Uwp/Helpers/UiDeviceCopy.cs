using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiDeviceCopy
    {
        public static string OptionTitle(string optionId, string fallback)
        {
            switch (optionId)
            {
                case "usar":
                    return UiCopy.Get(UiStringKeys.DeviceUse);
                case "fixar":
                    return UiCopy.Get(UiStringKeys.DevicePinHome);
                case "encontrar":
                    return UiCopy.Get(UiStringKeys.DeviceFind);
                case "personalizar":
                    return UiCopy.Get(UiStringKeys.DeviceCustomize);
                case "play-sound":
                    return UiCopy.Get(UiStringKeys.DevicePlaySound);
                default:
                    return fallback;
            }
        }

        public static string OptionDescription(DeviceOption option, AccessoryKind kind, bool isConnected, bool hasFindActions, bool hasCustomizeOptions)
        {
            if (option.Id == "usar")
            {
                if (kind == AccessoryKind.Dt910 || kind == AccessoryKind.Cr200)
                {
                    return UiCopy.Get(UiStringKeys.DeviceUseNfcDescription);
                }

                if (kind == AccessoryKind.GenericAudioWired)
                {
                    return isConnected
                        ? UiCopy.Get(UiStringKeys.DeviceUseWiredConnectedDescription)
                        : UiCopy.Get(UiStringKeys.DeviceUseWiredDisconnectedDescription);
                }

                return isConnected
                    ? UiCopy.Get(UiStringKeys.DeviceUseConnectedDescription)
                    : UiCopy.Get(UiStringKeys.DeviceUseDisconnectedDescription);
            }

            if (option.Id == "fixar")
            {
                return UiCopy.Get(UiStringKeys.DevicePinDescription);
            }

            if (option.Id == "encontrar")
            {
                return hasFindActions
                    ? UiCopy.Get(UiStringKeys.DeviceFindWithAlertDescription)
                    : UiCopy.Get(UiStringKeys.DeviceFindEmptyDescription);
            }

            if (option.Id == "personalizar")
            {
                return hasCustomizeOptions
                    ? UiCopy.Get(UiStringKeys.DeviceCustomizeWithOptionsDescription)
                    : UiCopy.Get(UiStringKeys.DeviceCustomizeEmptyDescription);
            }

            if (option.Id == "play-sound")
            {
                return UiCopy.Get(UiStringKeys.DevicePlaySoundDescription);
            }

            return option.Description;
        }

        public static string ActionTitle(DeviceUseAction action)
        {
            return ActionTitle(action == DeviceUseAction.Disconnect, isBusy: false);
        }

        public static string ActionTitle(bool isConnected, bool isBusy)
        {
            return UiCopy.Get(DeviceActionChrome.ButtonTitleKey(isConnected, isBusy));
        }

        public static string NotificationTitle(string optionId, string fallback)
        {
            switch (optionId)
            {
                case DeviceNotificationCatalog.ConnectOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsConnectTitle);
                case DeviceNotificationCatalog.BatteryLowOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsBatteryTitle);
                case DeviceNotificationCatalog.MuteOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsMuteTitle);
                case DeviceNotificationCatalog.LedOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsLedTitle);
                case DeviceNotificationCatalog.ExclusionOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsExclusionsTitle);
                case DeviceNotificationCatalog.TagAlertOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsTagAlertTitle);
                case DeviceNotificationCatalog.InclusionOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsInclusionsTitle);
                case DeviceNotificationCatalog.FocusOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsFocusTitle);
                default:
                    return fallback;
            }
        }

        public static string NotificationDescription(string optionId, string fallback)
        {
            switch (optionId)
            {
                case DeviceNotificationCatalog.ConnectOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsConnectDescription);
                case DeviceNotificationCatalog.BatteryLowOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsBatteryDescription);
                case DeviceNotificationCatalog.MuteOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsMuteDescription);
                case DeviceNotificationCatalog.LedOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsLedDescription);
                case DeviceNotificationCatalog.ExclusionOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsExclusionsDescription);
                case DeviceNotificationCatalog.TagAlertOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsTagAlertDescription);
                case DeviceNotificationCatalog.InclusionOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsInclusionsDescription);
                case DeviceNotificationCatalog.FocusOptionId:
                    return UiCopy.Get(UiStringKeys.NotificationsFocusDescription);
                default:
                    return fallback;
            }
        }

        public static string CustomizeTitle(string optionId, string fallback)
        {
            var key = CustomizeTitleKey(optionId);
            return key == null ? fallback : UiCopy.Get(key);
        }

        public static string CustomizeDescription(string optionId, string fallback)
        {
            var key = CustomizeDescriptionKey(optionId);
            return key == null ? fallback : UiCopy.Get(key);
        }

        public static string ActionTitleForId(string actionId, string fallback)
        {
            if (actionId == "play-alert")
            {
                return UiCopy.Get(UiStringKeys.ActionPlayAlert);
            }

            if (actionId == "stop-alert")
            {
                return UiCopy.Get(UiStringKeys.ActionStopAlert);
            }

            return fallback;
        }

        public static string Transport(AccessoryTransport transport)
        {
            switch (transport)
            {
                case AccessoryTransport.ClassicRfcomm:
                    return UiCopy.Get(UiStringKeys.DeviceBluetoothClassic);
                case AccessoryTransport.BleGatt:
                    return UiCopy.Get(UiStringKeys.DeviceBluetoothLe);
                case AccessoryTransport.Nfc:
                    return UiCopy.Get(UiStringKeys.DeviceNfc);
                case AccessoryTransport.Wired:
                    return UiCopy.Get(UiStringKeys.DeviceWired);
                default:
                    return UiCopy.Get(UiStringKeys.DeviceBluetooth);
            }
        }

        public static string Status(bool isConnected)
        {
            return isConnected
                ? UiCopy.Get(UiStringKeys.StatusConnected)
                : UiCopy.Get(UiStringKeys.StatusDisconnected);
        }

        public static string HardwareStatus(string hardwareName, bool isConnected, int? batteryPercent)
        {
            if (!isConnected)
            {
                return hardwareName + " • " + UiCopy.Get(UiStringKeys.StatusDisconnected);
            }

            if (batteryPercent is int percent)
            {
                return hardwareName + " • " + percent + "%";
            }

            return hardwareName + " • " + UiCopy.Get(UiStringKeys.StatusConnected);
        }

        public static string WindowsInkSettingsTitle()
        {
            return UiCopy.Get(UiStringKeys.DeviceWindowsInkSettingsTitle);
        }

        public static string WindowsInkSettingsDescription()
        {
            return UiCopy.Get(UiStringKeys.DeviceWindowsInkSettingsDescription);
        }

        public static string WindowsSettingsTitle(string sectionId, string fallback)
        {
            if (sectionId == DeviceExtraSectionCatalog.WindowsMouseSettingsSectionId)
            {
                return UiCopy.Get(UiStringKeys.DeviceWindowsMouseSettingsTitle);
            }

            if (sectionId == DeviceExtraSectionCatalog.WindowsKeyboardSettingsSectionId)
            {
                return UiCopy.Get(UiStringKeys.DeviceWindowsKeyboardSettingsTitle);
            }

            if (sectionId == SurfaceMouseKeyboardCenter.SectionId)
            {
                return UiCopy.Get(UiStringKeys.DeviceMouseKeyboardCenterTitle);
            }

            if (sectionId == DeviceExtraSectionCatalog.WindowsInkSettingsSectionId)
            {
                return WindowsInkSettingsTitle();
            }

            return fallback;
        }

        public static string WindowsSettingsDescription(string sectionId, string fallback)
        {
            if (sectionId == DeviceExtraSectionCatalog.WindowsMouseSettingsSectionId)
            {
                return UiCopy.Get(UiStringKeys.DeviceWindowsMouseSettingsDescription);
            }

            if (sectionId == DeviceExtraSectionCatalog.WindowsKeyboardSettingsSectionId)
            {
                return UiCopy.Get(UiStringKeys.DeviceWindowsKeyboardSettingsDescription);
            }

            if (sectionId == SurfaceMouseKeyboardCenter.SectionId)
            {
                return UiCopy.Get(UiStringKeys.DeviceMouseKeyboardCenterDescription);
            }

            if (sectionId == DeviceExtraSectionCatalog.WindowsInkSettingsSectionId)
            {
                return WindowsInkSettingsDescription();
            }

            return fallback;
        }

        public static string ChargingStatus(int batteryPercent, bool isCharging)
        {
            if (batteryPercent >= 100)
            {
                return UiCopy.Get(UiStringKeys.ChargingFull);
            }

            return isCharging
                ? UiCopy.Get(UiStringKeys.ChargingCharging)
                : UiCopy.Get(UiStringKeys.ChargingReady);
        }

        public static string ChargingHelp(bool isCharging, string durationText)
        {
            if (string.IsNullOrWhiteSpace(durationText))
            {
                return string.Empty;
            }

            return isCharging
                ? UiCopy.Get(UiStringKeys.ChargingUntilFull)
                : UiCopy.Get(UiStringKeys.ChargingRemaining);
        }

        public static string LocalizeToastBody(string title, string body)
        {
            if (string.IsNullOrWhiteSpace(body) || string.IsNullOrWhiteSpace(title))
            {
                return body;
            }

            var key = AccessoryToastCopy.KeyFor(title, body);
            return string.IsNullOrWhiteSpace(key)
                ? body
                : UiCopy.Format(key, AccessoryToastCopy.ArgumentsFor(title, body));
        }

        private static string CustomizeTitleKey(string optionId)
        {
            switch (optionId)
            {
                case "accessory-name":
                    return UiStringKeys.CustomizeAccessoryName;
                case "pen-pressure":
                    return UiStringKeys.CustomizePenPressure;
                case "mouse-dpi":
                    return UiStringKeys.CustomizeMouseDpi;
                case "mouse-reverse-wheel":
                    return UiStringKeys.CustomizeMouseReverseWheel;
                case "mouse-reset":
                    return UiStringKeys.CustomizeMouseReset;
                case "mouse-button-assignment":
                    return UiStringKeys.CustomizeMouseButtonAssignment;
                case "keyboard-emoji-key":
                    return UiStringKeys.CustomizeKeyboardEmojiKey;
                case "keyboard-reset":
                    return UiStringKeys.CustomizeKeyboardReset;
                case "reminder-icon":
                    return UiStringKeys.CustomizeReminderIcon;
                case "quiet-zone":
                    return UiStringKeys.CustomizeQuietZone;
                case "quiet-time":
                    return UiStringKeys.CustomizeQuietTime;
                case "quiet-time-start":
                    return UiStringKeys.CustomizeQuietTimeStart;
                case "quiet-time-end":
                    return UiStringKeys.CustomizeQuietTimeEnd;
                case "link-loss-alert":
                    return UiStringKeys.CustomizeLinkLoss;
                case "rssi-threshold":
                    return UiStringKeys.CustomizeRssi;
                case "proximity-audio":
                    return UiStringKeys.CustomizeProximityAudio;
                case "motion-detection":
                    return UiStringKeys.CustomizeMotionDetection;
                case "motion-threshold":
                    return UiStringKeys.CustomizeMotionThreshold;
                case "battery-low-blink":
                    return UiStringKeys.CustomizeBatteryLowBlink;
                case "day-brightness":
                    return UiStringKeys.CustomizeDayBrightness;
                case "night-brightness":
                    return UiStringKeys.CustomizeNightBrightness;
                case "night-start":
                    return UiStringKeys.CustomizeNightStart;
                case "night-end":
                    return UiStringKeys.CustomizeNightEnd;
                case "voice-language":
                    return UiStringKeys.CustomizeVoiceLanguage;
                case "multi-connection":
                    return UiStringKeys.CustomizeMultiConnection;
                case "send-double-press":
                    return UiStringKeys.CustomizeSendDouble;
                case "send-long-press":
                    return UiStringKeys.CustomizeSendLong;
                case "menu-double-press":
                    return UiStringKeys.CustomizeMenuDouble;
                case "menu-long-press":
                    return UiStringKeys.CustomizeMenuLong;
                case "jbl-equalizer":
                    return UiStringKeys.CustomizeJblEqualizer;
                case "jbl-volume":
                    return UiStringKeys.CustomizeJblVolume;
                case "jbl-mute":
                    return UiStringKeys.CustomizeJblMute;
                case "jbl-bass-boost":
                    return UiStringKeys.CustomizeJblBassBoost;
                case "jbl-feedback-tone":
                    return UiStringKeys.CustomizeJblFeedbackTone;
                case "jbl-volume-boost":
                    return UiStringKeys.CustomizeJblVolumeBoost;
                case "jbl-lock-panel":
                    return UiStringKeys.CustomizeJblLockPanel;
                case "jbl-lights":
                    return UiStringKeys.CustomizeJblLights;
                case "jbl-light-pattern":
                    return UiStringKeys.CustomizeJblLightPattern;
                case "jbl-noise-control":
                    return UiStringKeys.CustomizeJblNoiseControl;
                case "pairfree-status":
                    return UiStringKeys.CustomizePairFreeStatus;
                default:
                    return null;
            }
        }

        private static string CustomizeDescriptionKey(string optionId)
        {
            var titleKey = CustomizeTitleKey(optionId);
            return titleKey == null ? null : titleKey + "Description";
        }
    }
}
