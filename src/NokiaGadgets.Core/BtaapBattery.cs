namespace NokiaGadgets.Core;

public static class BtaapBattery
{
    public const byte FrameStart = 0x04;
    public const byte HeaderLength = 0x0C;
    public const byte GetAccessoryConf = 0x04;
    public const ushort Int8SubBlock = 0x0003;
    public const ushort SettingsIdSubBlock = 0x000A;
    public const ushort BatteryLevelId = 0x0064;
    public const int BatteryPayloadLength = 4;
    public const int BatteryValueOffset = 3;

    private static readonly byte[] ReadRequest =
    {
        0x04, 0x0C, 0x00, 0x14, 0x01, 0x06, 0xA4, 0x04,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x0A, 0x00, 0x08,
        0x00, 0x01, 0x00, 0x64
    };

    public static byte[] CreateReadRequest()
    {
        var copy = new byte[ReadRequest.Length];
        Array.Copy(ReadRequest, copy, ReadRequest.Length);
        return copy;
    }

    public static int? TryReadPercent(byte[]? raw)
    {
        if (raw is null || raw.Length < HeaderLength || raw[0] != FrameStart)
        {
            return null;
        }

        var frameLength = ReadUInt16(raw, 2);
        if (frameLength < HeaderLength || raw.Length < frameLength)
        {
            return null;
        }

        var headerLength = raw[1];
        if (headerLength < HeaderLength || headerLength > frameLength)
        {
            return null;
        }

        var offset = (int)headerLength;
        while (offset + 4 <= frameLength)
        {
            var type = ReadUInt16(raw, offset);
            var blockLength = ReadUInt16(raw, offset + 2);
            if (blockLength < 4 || offset + blockLength > frameLength)
            {
                return null;
            }

            var payloadLength = blockLength - 4;
            if (type == Int8SubBlock && payloadLength >= BatteryPayloadLength)
            {
                var settingsId = ReadUInt16(raw, offset + 4);
                if (settingsId == BatteryLevelId)
                {
                    var percent = raw[offset + 4 + BatteryValueOffset];
                    return percent <= 100 ? percent : null;
                }
            }

            offset += blockLength;
        }

        return null;
    }

    private static ushort ReadUInt16(byte[] raw, int offset)
    {
        return (ushort)((raw[offset] << 8) | raw[offset + 1]);
    }
}
