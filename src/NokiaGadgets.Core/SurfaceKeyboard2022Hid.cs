namespace NokiaGadgets.Core;

public static class SurfaceKeyboard2022Hid
{
    public static byte[] CreateGetEmojiReport()
    {
        return new byte[] { 36, 9, 2, 0, 9 };
    }

    public static byte[] CreateSetEmojiReport(bool emoji)
    {
        return new byte[]
        {
            36,
            8,
            14,
            0,
            9,
            7,
            emoji ? (byte)15 : (byte)128,
            emoji ? (byte)44 : (byte)0,
            0
        };
    }

    public static bool ParseEmoji(byte[] report)
    {
        return report is { Length: >= 10 }
            && report[7] == 15
            && report[8] == 44;
    }
}
