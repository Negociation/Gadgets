using System.Text;

namespace NokiaGadgets.Core;

public static class JblPartyBoxProtocol
{
    public static byte[] RequestInfo { get; } = JblAaFrame.Encode(0x11, Array.Empty<byte>());

    public static byte[] RequestEq { get; } = JblAaFrame.Encode(0x91, new byte[] { 0x00 });

    public static byte[] RequestBassBoost { get; } = JblAaFrame.Encode(0x61, Array.Empty<byte>());

    public static byte[] RequestFeedbackTone { get; } = JblAaFrame.Encode(0xF1, Array.Empty<byte>());

    public static byte[] Heartbeat { get; } = JblAaFrame.Encode(0xEA, Array.Empty<byte>());

    public static byte[] WriteSimpleEq(bool enabled, int bass, int mid, int treble)
    {
        return JblAaFrame.Encode(0x93, new[]
        {
            (byte)0x00,
            (byte)0xC1,
            enabled ? (byte)0x01 : (byte)0x00,
            LevelToByte(bass),
            LevelToByte(mid),
            LevelToByte(treble)
        });
    }

    public static JblEqSnapshot? ParseSimpleEq(byte[]? payload)
    {
        if (payload == null || payload.Length < 6)
        {
            return null;
        }

        return new JblEqSnapshot(
            payload[1],
            new[]
            {
                (float)ByteToLevel(payload[3]),
                ByteToLevel(payload[4]),
                ByteToLevel(payload[5])
            });
    }

    public static JblDeviceInfo ParseDeviceInfo(byte[]? payload)
    {
        string? name = null;
        ushort? productId = null;
        int? battery = null;
        var charging = false;
        string? serial = null;
        string? firmware = null;
        if (payload == null || payload.Length < 3)
        {
            return new JblDeviceInfo(name, productId, battery, charging, serial, firmware);
        }

        var index = 1;
        while (index + 1 < payload.Length)
        {
            var token = payload[index];
            var length = payload[index + 1];
            index += 2;
            if (index + length > payload.Length)
            {
                break;
            }

            var value = payload.Skip(index).Take(length).ToArray();
            index += length;
            if (value.Length == 0)
            {
                continue;
            }

            switch (token)
            {
                case 0x31 when value.Length >= 2:
                    productId = (ushort)((value[0] << 8) | value[1]);
                    break;
                case 0x33:
                    if (value[0] != 0xF0)
                    {
                        battery = value[0] & 0x7F;
                        charging = (value[0] & 0x80) != 0;
                    }

                    break;
                case 0x40:
                    serial = Encoding.ASCII.GetString(value).Trim();
                    break;
                case 0x41:
                    firmware = string.Join(".", value.Select(item => item.ToString()));
                    break;
                case 0xC1:
                    name = Encoding.UTF8.GetString(value).Trim();
                    break;
            }
        }

        return new JblDeviceInfo(name, productId, battery, charging, serial, firmware);
    }

    public static byte[] SetVolume(int volume)
    {
        return TokenCommand(0x43, 0x42, (byte)JblMath.Clamp(volume, 0, 32));
    }

    public static byte[] SetMute(bool muted)
    {
        return TokenCommand(0x43, 0x43, muted ? (byte)1 : (byte)0);
    }

    public static byte[] SetPlay(byte action)
    {
        return TokenCommand(0x43, 0x41, action);
    }

    public static byte[] SetBassBoost(int level)
    {
        return JblAaFrame.Encode(0x63, new[] { (byte)JblMath.Clamp(level, 0, 2) });
    }

    public static byte[] SetFeedbackTone(bool enabled)
    {
        return JblAaFrame.Encode(0xF3, new[] { enabled ? (byte)1 : (byte)0 });
    }

    public static byte[] SetVolumeBoost(bool enabled)
    {
        return TokenCommand(0x13, 0x54, enabled ? (byte)1 : (byte)0);
    }

    public static byte[] SetLockPanel(bool enabled)
    {
        return TokenCommand(0x13, 0x55, enabled ? (byte)1 : (byte)0);
    }

    public static byte[] SetLightSwitch(bool enabled)
    {
        return TokenCommand(0x33, 0x99, enabled ? (byte)1 : (byte)0);
    }

    public static byte[] SetLightPattern(byte pattern)
    {
        return TokenCommand(0x33, 0x31, pattern);
    }

    public static byte[] PowerOff { get; } = JblAaFrame.Encode(0x03, new byte[] { 0x04 });

    public static byte[] Rename(string name)
    {
        var raw = Encoding.UTF8.GetBytes(name ?? string.Empty);
        if (raw.Length > 16)
        {
            raw = raw.Take(16).ToArray();
        }

        var payload = new byte[3 + raw.Length];
        payload[0] = 0x00;
        payload[1] = 0xC1;
        payload[2] = (byte)raw.Length;
        Buffer.BlockCopy(raw, 0, payload, 3, raw.Length);
        return JblAaFrame.Encode(0x13, payload);
    }

    private static byte[] TokenCommand(byte command, byte token, byte value)
    {
        return JblAaFrame.Encode(command, new byte[] { 0x00, token, 0x01, value });
    }

    private static byte LevelToByte(int level)
    {
        return (byte)(2 - JblMath.Clamp(level, -2, 2));
    }

    private static int ByteToLevel(byte value)
    {
        return 2 - value;
    }
}
