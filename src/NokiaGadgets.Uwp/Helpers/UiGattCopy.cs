using System;
using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiGattCopy
    {
        public static string Tooltip(Guid? serviceUuid, Guid? characteristicUuid, byte? writeValue = null)
        {
            if (!GattFeatureInfo.HasGatt(serviceUuid, characteristicUuid))
            {
                return UiCopy.Get(UiStringKeys.GattNone);
            }

            var tooltip = UiCopy.Get(UiStringKeys.GattAvailable)
                + Environment.NewLine
                + UiCopy.Format(UiStringKeys.GattService, FormatUuid(serviceUuid.Value))
                + Environment.NewLine
                + UiCopy.Format(UiStringKeys.GattCharacteristic, FormatUuid(characteristicUuid.Value));

            if (writeValue.HasValue)
            {
                tooltip += Environment.NewLine + UiCopy.Format(UiStringKeys.GattValue, writeValue.Value);
            }

            return tooltip;
        }

        private static string FormatUuid(Guid uuid)
        {
            return uuid.ToString("D").ToUpperInvariant();
        }
    }
}
