namespace NokiaGadgets.Core;

public static class JblPortableEq
{
    public const byte CustomSimple = 0xC1;
    public const byte CustomParametric = 0xC2;

    public static readonly JblEqBand[] ParametricShape =
    {
        new(0, 125, 0, 0.707f),
        new(1, 250, 0, 2),
        new(1, 500, 0, 2),
        new(1, 1000, 0, 2),
        new(1, 2000, 0, 2),
        new(1, 4000, 0, 2),
        new(2, 8000, 0, 0.707f)
    };

    public static byte[] ReadRequest(JblEqFamily family)
    {
        return family switch
        {
            JblEqFamily.LegacyParametric or JblEqFamily.LegacyLevels => JblAaFrame.Encode(0x98, Array.Empty<byte>()),
            JblEqFamily.LegacySimple => JblAaFrame.Encode(0x6C, new byte[] { 0x00 }),
            JblEqFamily.Protocol4Parametric or JblEqFamily.Protocol4Quantized => JblProtocol4.SetFeature(0x0E01, new byte[] { 0xFF }),
            _ => Array.Empty<byte>()
        };
    }

    public static byte[] WriteSimple(int bass, int mid, int treble)
    {
        return JblAaFrame.Encode(0x6E, new byte[]
        {
            CustomSimple,
            0x03,
            0x01, Signed(bass),
            0x02, Signed(mid),
            0x03, Signed(treble)
        });
    }

    public static byte[] WriteParametric(float[] gains)
    {
        var payload = new List<byte> { CustomParametric, CustomParametric, 0x07, 0x00, 0x00, 0xBB, 0x80 };
        for (var index = 0; index < ParametricShape.Length; index++)
        {
            var band = ParametricShape[index];
            var gain = index < gains.Length ? gains[index] : 0;
            payload.Add(band.Type);
            payload.AddRange(BigEndian(gain));
            payload.AddRange(BigEndian(band.Frequency));
            payload.AddRange(BigEndian(band.Q));
        }

        return JblAaFrame.Encode(0x97, payload.ToArray());
    }

    public static byte[] WriteLevels(float[] gains)
    {
        var payload = new List<byte> { CustomSimple, CustomSimple, 0x06, (byte)gains.Length };
        for (var index = 0; index < gains.Length; index++)
        {
            payload.Add((byte)(index + 1));
            payload.Add(Signed((int)Math.Round(gains[index])));
        }

        return JblAaFrame.Encode(0x97, payload.ToArray());
    }

    public static byte[] Write(JblEqFamily family, float[] gains)
    {
        return family switch
        {
            JblEqFamily.LegacySimple => WriteSimple(
                (int)Math.Round(gains.ElementAtOrDefault(0)),
                (int)Math.Round(gains.ElementAtOrDefault(1)),
                (int)Math.Round(gains.ElementAtOrDefault(2))),
            JblEqFamily.LegacyParametric => WriteParametric(gains),
            JblEqFamily.LegacyLevels => WriteLevels(gains),
            JblEqFamily.Protocol4Parametric => JblProtocol4.SetFeature(0x0E02, JblProtocol4.ParametricValue(gains)),
            JblEqFamily.Protocol4Quantized => JblProtocol4.SetFeature(0x0E7F, JblProtocol4.QuantizedValue(gains)),
            JblEqFamily.PartyBoxSimple => JblPartyBoxProtocol.WriteSimpleEq(
                true,
                (int)Math.Round(gains.ElementAtOrDefault(0)),
                (int)Math.Round(gains.ElementAtOrDefault(1)),
                (int)Math.Round(gains.ElementAtOrDefault(2))),
            _ => Array.Empty<byte>()
        };
    }

    public static JblEqSnapshot? ParseSimple(byte[]? payload)
    {
        if (payload == null || payload.Length < 2)
        {
            return null;
        }

        var offset = 2;
        float[]? gains = null;
        while (offset + 2 <= payload.Length)
        {
            var category = payload[offset];
            var count = payload[offset + 1];
            offset += 2;
            if (offset + count * 2 > payload.Length)
            {
                break;
            }

            if (category == CustomSimple)
            {
                gains = new float[3];
                for (var index = 0; index < count; index++)
                {
                    var type = payload[offset];
                    var value = unchecked((sbyte)payload[offset + 1]);
                    offset += 2;
                    if (type >= 1 && type <= 3)
                    {
                        gains[type - 1] = value;
                    }
                }
            }
            else
            {
                offset += count * 2;
            }
        }

        return gains == null ? new JblEqSnapshot(payload[1], Array.Empty<float>()) : new JblEqSnapshot(payload[1], gains);
    }

    public static JblEqSnapshot? ParseParametric(byte[]? payload)
    {
        if (payload == null || payload.Length < 7)
        {
            return null;
        }

        var count = payload[2];
        if (payload.Length < 7 + count * 13)
        {
            return null;
        }

        var gains = new float[count];
        for (var index = 0; index < count; index++)
        {
            gains[index] = ReadSingle(payload, 7 + index * 13 + 1);
        }

        return new JblEqSnapshot(payload[0], gains);
    }

    public static JblEqSnapshot? ParseLevels(byte[]? payload)
    {
        if (payload == null || payload.Length < 4)
        {
            return null;
        }

        var count = payload[3];
        if (payload.Length < 4 + count * 2)
        {
            return null;
        }

        var gains = new float[count];
        for (var index = 0; index < count; index++)
        {
            gains[index] = unchecked((sbyte)payload[4 + index * 2 + 1]);
        }

        return new JblEqSnapshot(payload[0], gains);
    }

    public static JblEqSnapshot? Parse(JblEqFamily family, byte command, byte[] payload)
    {
        return family switch
        {
            JblEqFamily.LegacySimple when command == 0x6D => ParseSimple(payload),
            JblEqFamily.LegacyParametric when command == 0x99 => ParseParametric(payload),
            JblEqFamily.LegacyLevels when command == 0x99 => ParseLevels(payload),
            JblEqFamily.PartyBoxSimple when command == 0x92 => JblPartyBoxProtocol.ParseSimpleEq(payload),
            _ => null
        };
    }

    private static byte Signed(int value)
    {
        return unchecked((byte)(sbyte)JblMath.Clamp(value, -12, 12));
    }

    private static IEnumerable<byte> BigEndian(float value)
    {
        var bits = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bits);
        }

        return bits;
    }

    private static float ReadSingle(byte[] payload, int offset)
    {
        var bits = new[] { payload[offset], payload[offset + 1], payload[offset + 2], payload[offset + 3] };
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bits);
        }

        return BitConverter.ToSingle(bits, 0);
    }
}
