namespace NokiaGadgets.Core;

public interface ISurfaceHidClient
{
    Task<int?> ReadPenPressureAsync();

    Task WritePenPressureAsync(int curve);

    Task<int?> ReadMouseDpiAsync();

    Task WriteMouseDpiAsync(int dpi);

    Task<bool?> ReadMouseReverseWheelAsync();

    Task WriteMouseReverseWheelAsync(bool reverse);

    Task<bool?> ReadKeyboardEmojiAsync();

    Task WriteKeyboardEmojiAsync(bool emoji);

    Task ResetMouseKeyboardAsync();

    Task ResetKeyboardAsync();
}
