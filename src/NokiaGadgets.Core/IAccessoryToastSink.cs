namespace NokiaGadgets.Core;

public interface IAccessoryToastSink
{
    void Show(
        string title,
        string body,
        string iconUri,
        string launchArguments,
        bool silent = false,
        string? audioUri = null);
}
