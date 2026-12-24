using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class BluetoothMockKeyPressCatalog
{
    public const string FileName = "mock-treasure-tag-keypress.txt";

    public static TreasureTagAlertNotice? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        foreach (var rawLine in text!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split('|');
            var address = ConnectedDevice.NormalizeAddress(parts[0]);
            if (string.IsNullOrWhiteSpace(address))
            {
                continue;
            }

            var name = parts.Length >= 3 ? parts[1].Trim() : string.Empty;
            var valueText = parts.Length >= 3 ? parts[2].Trim() : (parts.Length >= 2 ? parts[1].Trim() : "1");
            byte value = 1;
            if (!string.IsNullOrWhiteSpace(valueText) && byte.TryParse(valueText, out var parsed))
            {
                value = parsed;
            }

            return new TreasureTagAlertNotice(address, name, TreasureTagAlertKind.KeyPress, value);
        }

        return null;
    }
}
