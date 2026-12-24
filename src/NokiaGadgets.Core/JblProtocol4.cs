namespace NokiaGadgets.Core;

public static class JblProtocol4
{
    public static byte[] SetFeature(ushort feature, byte[] value)
    {
        var payload = new byte[4 + value.Length];
        payload[0] = (byte)feature;
        payload[1] = (byte)(feature >> 8);
        payload[2] = (byte)value.Length;
        payload[3] = (byte)(value.Length >> 8);
        Buffer.BlockCopy(value, 0, payload, 4, value.Length);

        var packet = new byte[8 + payload.Length];
        packet[0] = 0x00;
        packet[1] = 0xDD;
        packet[2] = 0x02;
        packet[3] = 0x00;
        packet[4] = 0x01;
        packet[5] = 0x00;
        packet[6] = (byte)payload.Length;
        packet[7] = (byte)(payload.Length >> 8);
        Buffer.BlockCopy(payload, 0, packet, 8, payload.Length);
        return packet;
    }

    public static byte[] ParametricValue(float[] gains)
    {
        var value = new List<byte> { 0xC1, 0x01, 0x07 };
        foreach (var word in new uint[] { 0, 48000, 0, 0 })
        {
            value.AddRange(BigEndian(word));
        }

        for (var index = 0; index < JblPortableEq.ParametricShape.Length; index++)
        {
            var band = JblPortableEq.ParametricShape[index];
            var gain = index < gains.Length ? gains[index] : 0;
            value.Add(band.Type);
            value.AddRange(BigEndian(band.Frequency));
            value.AddRange(BigEndian(gain));
            value.AddRange(BigEndian(band.Q));
        }

        return value.ToArray();
    }

    public static byte[] QuantizedValue(float[] gains)
    {
        var value = new byte[8];
        value[0] = 0xC1;
        for (var index = 0; index < 7; index++)
        {
            var gain = index < gains.Length ? gains[index] : 0;
            value[index + 1] = (byte)QuantizedIndex(index, gain);
        }

        return value;
    }

    private static int QuantizedIndex(int band, float gain)
    {
        if (band == 0)
        {
            if (gain >= 0)
            {
                return (int)Math.Round((6 - gain) / 0.5);
            }

            return 12 + (int)Math.Round(-gain / 0.75);
        }

        return (int)Math.Round((6 - gain) / 0.5);
    }

    private static byte[] BigEndian(float value)
    {
        var bits = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bits);
        }

        return bits;
    }

    private static byte[] BigEndian(uint value)
    {
        return new[]
        {
            (byte)(value >> 24),
            (byte)(value >> 16),
            (byte)(value >> 8),
            (byte)value
        };
    }
}
