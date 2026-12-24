namespace NokiaGadgets.Core;

public static class ClassicBluetoothAudioServices
{
    public static readonly Guid Headset = new("00001108-0000-1000-8000-00805F9B34FB");
    public static readonly Guid AudioSink = new("0000110B-0000-1000-8000-00805F9B34FB");
    public static readonly Guid Handsfree = new("0000111E-0000-1000-8000-00805F9B34FB");

    public static IReadOnlyList<Guid> ProfileIds { get; } = new[]
    {
        Headset,
        AudioSink,
        Handsfree
    };
}
