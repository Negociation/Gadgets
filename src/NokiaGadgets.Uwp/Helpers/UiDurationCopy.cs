using System;
using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiDurationCopy
    {
        public static string Localize(string durationText)
        {
            if (string.IsNullOrWhiteSpace(durationText))
            {
                return string.Empty;
            }

            if (string.Equals(durationText, "Mais de um dia", StringComparison.Ordinal))
            {
                return UiCopy.Get(UiStringKeys.DurationMoreThanDay);
            }

            if (string.Equals(durationText, "1 dia", StringComparison.Ordinal))
            {
                return UiCopy.Get(UiStringKeys.DurationOneDay);
            }

            if (string.Equals(durationText, "1 hora", StringComparison.Ordinal))
            {
                return UiCopy.Get(UiStringKeys.DurationOneHour);
            }

            if (string.Equals(durationText, "1 minuto", StringComparison.Ordinal))
            {
                return UiCopy.Get(UiStringKeys.DurationOneMinute);
            }

            if (durationText.EndsWith(" horas", StringComparison.Ordinal))
            {
                return UiCopy.Format(UiStringKeys.DurationHours, durationText.Substring(0, durationText.Length - " horas".Length));
            }

            if (durationText.EndsWith(" minutos", StringComparison.Ordinal))
            {
                return UiCopy.Format(UiStringKeys.DurationMinutes, durationText.Substring(0, durationText.Length - " minutos".Length));
            }

            return durationText;
        }
    }
}
