namespace NokiaGadgets.Core;

public static class BluetoothRadioCommandResult
{
    public static string Encode(string requestId, bool succeeded, string? error)
    {
        return (requestId ?? string.Empty) + "\n"
            + (succeeded ? "1" : "0") + "\n"
            + (error ?? string.Empty);
    }

    public static bool TryDecode(string? payload, out string requestId, out bool succeeded, out string error)
    {
        requestId = string.Empty;
        succeeded = false;
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(payload))
        {
            return false;
        }

        var lines = payload!.Split(new[] { '\r', '\n' }, StringSplitOptions.None);
        if (lines.Length < 2)
        {
            return false;
        }

        requestId = lines[0].Trim();
        succeeded = string.Equals(lines[1].Trim(), "1", StringComparison.Ordinal);
        error = lines.Length > 2 ? lines[2].Trim() : string.Empty;
        return requestId.Length > 0;
    }
}
