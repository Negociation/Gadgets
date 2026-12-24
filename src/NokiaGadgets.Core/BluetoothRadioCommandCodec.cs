namespace NokiaGadgets.Core;

public static class BluetoothRadioCommandCodec
{
    public static string Encode(BluetoothRadioCommand command)
    {
        if (command is null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        return command.RequestId + "\n"
            + command.Action + "\n"
            + command.BluetoothAddress;
    }

    public static BluetoothRadioCommand? TryDecode(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        var lines = payload!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 3)
        {
            return null;
        }

        if (!Enum.TryParse(lines[1].Trim(), ignoreCase: true, out BluetoothRadioAction action))
        {
            return null;
        }

        var address = lines[2].Trim();
        if (string.IsNullOrWhiteSpace(lines[0]) || string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        return new BluetoothRadioCommand(lines[0].Trim(), action, address);
    }
}
