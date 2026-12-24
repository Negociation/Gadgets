namespace NokiaGadgets.Core;

public static class GaiaBattery
{
    public const ushort VendorCsr = 0x000A;
    public const ushort GetCurrentBatteryLevel = 0x0302;

    public static byte[] CreateReadRequest()
    {
        return new byte[] { 0xFF, 0x01, 0x00, 0x00, 0x00, 0x0A, 0x03, 0x02 };
    }

    public static int? TryReadPercent(byte[] raw)
    {
        var millivolts = TryReadMillivolts(raw);
        return millivolts is null ? null : BatteryCurve.ToPercent(millivolts.Value);
    }

    public static int? TryReadMillivolts(byte[] raw)
    {
        if (raw == null || raw.Length < 8 || raw[0] != 0xFF)
        {
            return null;
        }

        var payloadLength = raw[3];
        if (raw.Length < 8 + payloadLength)
        {
            return null;
        }

        var commandId = (ushort)(((raw[6] << 8) | raw[7]) & 0x7FFF);
        if (commandId != GetCurrentBatteryLevel)
        {
            return null;
        }

        var payload = new byte[payloadLength];
        Array.Copy(raw, 8, payload, 0, payloadLength);
        if (payload.Length >= 3 && payload[0] == 0x00)
        {
            return (payload[1] << 8) | payload[2];
        }

        if (payload.Length >= 2)
        {
            return (payload[0] << 8) | payload[1];
        }

        return payload.Length == 1 ? payload[0] : null;
    }
}
