using System;
using System.Collections.Generic;
using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiChoiceMap
    {
        private static readonly ChoiceToken[] Tokens =
        {
            new ChoiceToken(DeviceChoiceIds.None, UiStringKeys.NotificationsNoAction),
            new ChoiceToken(DeviceChoiceIds.Show, UiStringKeys.NotificationsShow),
            new ChoiceToken(DeviceChoiceIds.Off, UiStringKeys.ChoiceOff),
            new ChoiceToken(DeviceChoiceIds.Low, UiStringKeys.ChoiceLow),
            new ChoiceToken(DeviceChoiceIds.Medium, UiStringKeys.ChoiceMedium),
            new ChoiceToken(DeviceChoiceIds.High, UiStringKeys.ChoiceHigh),
            new ChoiceToken(DeviceChoiceIds.English, UiStringKeys.ChoiceEnglish),
            new ChoiceToken(DeviceChoiceIds.Chinese, UiStringKeys.ChoiceChinese),
            new ChoiceToken(DeviceChoiceIds.Call, UiStringKeys.ChoiceCall),
            new ChoiceToken(DeviceChoiceIds.DialLast, UiStringKeys.ChoiceDialLast),
            new ChoiceToken(DeviceChoiceIds.VoiceCommand, UiStringKeys.ChoiceVoiceCommand),
            new ChoiceToken(DeviceChoiceIds.Keys, UiStringKeys.ChoiceKeys),
            new ChoiceToken(DeviceChoiceIds.Bag, UiStringKeys.ChoiceBag),
            new ChoiceToken(DeviceChoiceIds.Wallet, UiStringKeys.ChoiceWallet),
            new ChoiceToken(DeviceChoiceIds.Backpack, UiStringKeys.ChoiceBackpack),
            new ChoiceToken(DeviceChoiceIds.Other, UiStringKeys.ChoiceOther),
            new ChoiceToken(DeviceChoiceIds.Default, UiStringKeys.ChoiceDefault),
            new ChoiceToken(SurfaceKeyboardSettings.EmojiChoice, UiStringKeys.ChoiceEmoji),
            new ChoiceToken(SurfaceKeyboardSettings.WindowsChoice, UiStringKeys.ChoiceWindowsKey),
            new ChoiceToken(JblChoiceIds.NoiseOff, UiStringKeys.ChoiceJblNoiseOff),
            new ChoiceToken(JblChoiceIds.NoiseCancelling, UiStringKeys.ChoiceJblNoiseCancelling),
            new ChoiceToken(JblChoiceIds.AmbientAware, UiStringKeys.ChoiceJblAmbientAware),
            new ChoiceToken(JblChoiceIds.TalkThru, UiStringKeys.ChoiceJblTalkThru),
            new ChoiceToken(JblChoiceIds.BassOff, UiStringKeys.ChoiceJblBassOff),
            new ChoiceToken(JblChoiceIds.Bass1, UiStringKeys.ChoiceJblBass1),
            new ChoiceToken(JblChoiceIds.Bass2, UiStringKeys.ChoiceJblBass2),
            new ChoiceToken(JblChoiceIds.LightOff, UiStringKeys.ChoiceJblLightOff),
            new ChoiceToken(JblChoiceIds.LightRock, UiStringKeys.ChoiceJblLightRock),
            new ChoiceToken(JblChoiceIds.LightNeon, UiStringKeys.ChoiceJblLightNeon),
            new ChoiceToken(JblChoiceIds.LightClub, UiStringKeys.ChoiceJblLightClub),
            new ChoiceToken(JblChoiceIds.LightFlow, UiStringKeys.ChoiceJblLightFlow)
        };

        public static string ToDisplay(string stored)
        {
            if (string.IsNullOrWhiteSpace(stored))
            {
                return stored ?? string.Empty;
            }

            var token = FindByStored(DeviceChoiceIds.Migrate(stored));
            return token == null ? stored.Trim() : UiCopy.Get(token.Key);
        }

        public static string ToStored(string displayed)
        {
            if (string.IsNullOrWhiteSpace(displayed))
            {
                return displayed ?? string.Empty;
            }

            var value = displayed.Trim();
            var migrated = DeviceChoiceIds.Migrate(value);
            var byStored = FindByStored(migrated);
            if (byStored != null)
            {
                return byStored.Stored;
            }

            foreach (var token in Tokens)
            {
                if (string.Equals(UiCopy.Get(token.Key), value, StringComparison.Ordinal))
                {
                    return token.Stored;
                }
            }

            return migrated;
        }

        public static IReadOnlyList<string> ToDisplayList(IReadOnlyList<string> storedChoices)
        {
            if (storedChoices == null || storedChoices.Count == 0)
            {
                return Array.Empty<string>();
            }

            var display = new string[storedChoices.Count];
            for (var index = 0; index < storedChoices.Count; index++)
            {
                display[index] = ToDisplay(storedChoices[index]);
            }

            return display;
        }

        private static ChoiceToken FindByStored(string stored)
        {
            foreach (var token in Tokens)
            {
                if (string.Equals(token.Stored, stored, StringComparison.OrdinalIgnoreCase))
                {
                    return token;
                }
            }

            return null;
        }

        private sealed class ChoiceToken
        {
            public ChoiceToken(string stored, string key)
            {
                Stored = stored;
                Key = key;
            }

            public string Stored { get; }

            public string Key { get; }
        }
    }
}
