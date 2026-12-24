using System.Text;

namespace NokiaGadgets.Core;

public static class JblPortableInfo
{
    public static byte[] Request { get; } = JblAaFrame.Encode(0x11, Array.Empty<byte>());

    public static JblDeviceInfo Parse(byte[]? payload)
    {
        string? name = null;
        ushort? productId = null;
        int? battery = null;
        var charging = false;
        string? serial = null;
        string? firmware = null;

        if (payload == null || payload.Length < 2)
        {
            return new JblDeviceInfo(name, productId, battery, charging, serial, firmware);
        }

        var index = payload[0] == 0x00 ? 1 : 0;
        while (index < payload.Length)
        {
            var token = payload[index];
            index++;
            if ((token & 0x80) != 0)
            {
                if (index >= payload.Length)
                {
                    break;
                }

                var length = payload[index];
                index++;
                var available = Math.Min(length, payload.Length - index);
                var text = Encoding.UTF8.GetString(payload, index, available).TrimEnd('\0').Trim();
                index += available;
                if (token == 0xC1)
                {
                    name = text;
                }
                else if (token == 0xC2)
                {
                    serial = text;
                }

                continue;
            }

            var width = FixedWidth(token, payload.Length - index);
            if (width <= 0 || index + width > payload.Length)
            {
                break;
            }

            switch (token)
            {
                case 0x42 when width >= 2:
                    productId = (ushort)((payload[index] << 8) | payload[index + 1]);
                    break;
                case 0x44 when width >= 1:
                    battery = payload[index] & 0x7F;
                    charging = (payload[index] & 0x80) != 0;
                    break;
                case 0x4D:
                    firmware = FormatFirmware(payload, index, width);
                    break;
            }

            index += width;
        }

        return new JblDeviceInfo(name, productId, battery, charging, serial, firmware);
    }

    private static int FixedWidth(byte token, int remaining)
    {
        return token switch
        {
            0x42 => remaining >= 2 ? 2 : remaining,
            0x43 or 0x44 or 0x46 or 0x47 => remaining >= 1 ? 1 : remaining,
            0x48 => remaining >= 6 ? 6 : remaining,
            0x4D => remaining >= 4 ? 4 : remaining,
            _ => remaining
        };
    }

    private static string FormatFirmware(byte[] payload, int index, int width)
    {
        var digits = true;
        for (var offset = 0; offset < width; offset++)
        {
            if (payload[index + offset] < 0x30 || payload[index + offset] > 0x39)
            {
                digits = false;
                break;
            }
        }

        if (digits)
        {
            return string.Join(".", payload.Skip(index).Take(width).Select(value => ((char)value).ToString()));
        }

        return string.Join(".", payload.Skip(index).Take(width).Select(value => value.ToString()));
    }
}
