using System.Text;

namespace NokiaGadgets.Core;

public static class JblHeadphonesProtocol
{
    public static byte[] RequestInfo { get; } = JblAaFrame.Encode(0x11, Array.Empty<byte>());

    public static byte[] RequestBattery { get; } = JblAaFrame.Encode(0x25, new byte[] { 0x00 });

    public static JblDeviceInfo ParseDeviceInfo(byte[]? payload)
    {
        if (payload == null || payload.Length < 20)
        {
            return new JblDeviceInfo(null, null, null, false, null, null);
        }

        var name = Encoding.UTF8.GetString(payload, 0, 16).TrimEnd('\0').Trim();
        var productId = (ushort)(payload[16] | (payload[17] << 8));
        var batteryByte = payload[19];
        int? battery = batteryByte == 0xFF ? null : batteryByte & 0x7F;
        var charging = (batteryByte & 0x80) != 0;
        string? firmware = null;
        if (payload.Length >= 29)
        {
            firmware = payload[26] + "." + payload[27] + "." + payload[28];
        }

        return new JblDeviceInfo(
            string.IsNullOrWhiteSpace(name) ? null : name,
            productId,
            battery,
            charging,
            null,
            firmware);
    }

    public static byte[] SetNoiseCancelling()
    {
        return JblAaFrame.Encode(0x91, new byte[] { 0x10, 0x01, 0x01, 0x02, 0x00, 0x03, 0x00 });
    }

    public static byte[] SetAmbientAware()
    {
        return JblAaFrame.Encode(0x91, new byte[] { 0x10, 0x01, 0x00, 0x02, 0x01, 0x03, 0x00 });
    }

    public static byte[] SetTalkThru()
    {
        return JblAaFrame.Encode(0x91, new byte[] { 0x10, 0x01, 0x00, 0x02, 0x00, 0x03, 0x01 });
    }

    public static byte[] SetNoiseOff()
    {
        return JblAaFrame.Encode(0x91, new byte[] { 0x13 });
    }

    public static byte[]? FrameForNoiseMode(string mode)
    {
        return mode switch
        {
            JblChoiceIds.NoiseCancelling => SetNoiseCancelling(),
            JblChoiceIds.AmbientAware => SetAmbientAware(),
            JblChoiceIds.TalkThru => SetTalkThru(),
            JblChoiceIds.NoiseOff => SetNoiseOff(),
            _ => null
        };
    }
}
