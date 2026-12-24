namespace NokiaGadgets.Core;

public static class GattFeatureInfo
{
    public static bool HasGatt(Guid? serviceUuid, Guid? characteristicUuid)
    {
        return serviceUuid.HasValue && characteristicUuid.HasValue;
    }

    public static string Tooltip(Guid? serviceUuid, Guid? characteristicUuid, byte? writeValue = null)
    {
        if (!HasGatt(serviceUuid, characteristicUuid))
        {
            return "Sem comando GATT.";
        }

        var tooltip = "GATT disponível."
            + Environment.NewLine
            + "Serviço: " + FormatUuid(serviceUuid!.Value)
            + Environment.NewLine
            + "Característica: " + FormatUuid(characteristicUuid!.Value);

        if (writeValue.HasValue)
        {
            tooltip += Environment.NewLine + "Valor: " + writeValue.Value;
        }

        return tooltip;
    }

    private static string FormatUuid(Guid uuid)
    {
        return uuid.ToString("D").ToUpperInvariant();
    }
}
