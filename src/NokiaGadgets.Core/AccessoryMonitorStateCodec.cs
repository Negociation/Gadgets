using System.Globalization;
using System.Text;

namespace NokiaGadgets.Core;

public static class AccessoryMonitorStateCodec
{
    public static string Encode(AccessoryMonitorState state)
    {
        if (state is null)
        {
            throw new ArgumentNullException(nameof(state));
        }

        var builder = new StringBuilder();
        builder.Append(state.HasBaseline ? '1' : '0');
        foreach (var pair in state.Devices)
        {
            builder.Append(';');
            builder.Append(pair.Key);
            builder.Append('|');
            builder.Append(pair.Value.IsConnected ? '1' : '0');
            builder.Append('|');
            if (pair.Value.BatteryPercent is int percent)
            {
                builder.Append(percent.ToString(CultureInfo.InvariantCulture));
            }
        }

        return builder.ToString();
    }

    public static AccessoryMonitorState Decode(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return AccessoryMonitorState.Empty;
        }

        var parts = payload!.Split(';');
        var hasBaseline = parts[0] == "1";
        var devices = new Dictionary<string, AccessoryDeviceSnapshot>(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; index < parts.Length; index++)
        {
            var fields = parts[index].Split('|');
            if (fields.Length != 3 || string.IsNullOrWhiteSpace(fields[0]))
            {
                continue;
            }

            int? battery = null;
            if (int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var percent))
            {
                battery = percent;
            }

            devices[fields[0]] = new AccessoryDeviceSnapshot(fields[1] == "1", battery);
        }

        return new AccessoryMonitorState(hasBaseline, devices);
    }
}
