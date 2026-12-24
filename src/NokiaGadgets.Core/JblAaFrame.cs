namespace NokiaGadgets.Core;

public readonly record struct JblAaFrame(byte Command, byte[] Payload)
{
    public const byte Identifier = 0xAA;

    private static readonly HashSet<byte> LongLengthCommands = new()
    {
        0x92, 0x96, 0x97, 0x98, 0x99
    };

    public static bool UsesLongLength(byte command)
    {
        return LongLengthCommands.Contains(command);
    }

    public static byte[] Encode(byte command, byte[]? payload)
    {
        payload ??= Array.Empty<byte>();
        if (UsesLongLength(command))
        {
            var frame = new byte[4 + payload.Length];
            frame[0] = Identifier;
            frame[1] = command;
            frame[2] = (byte)(payload.Length >> 8);
            frame[3] = (byte)payload.Length;
            Buffer.BlockCopy(payload, 0, frame, 4, payload.Length);
            return frame;
        }

        var shortFrame = new byte[3 + payload.Length];
        shortFrame[0] = Identifier;
        shortFrame[1] = command;
        shortFrame[2] = (byte)payload.Length;
        Buffer.BlockCopy(payload, 0, shortFrame, 3, payload.Length);
        return shortFrame;
    }

    public static IReadOnlyList<JblAaFrame> Decode(byte[]? buffer)
    {
        var frames = new List<JblAaFrame>();
        if (buffer == null || buffer.Length == 0)
        {
            return frames;
        }

        var index = 0;
        while (index < buffer.Length)
        {
            if (buffer[index] != Identifier)
            {
                index++;
                continue;
            }

            if (index + 2 >= buffer.Length)
            {
                break;
            }

            var command = buffer[index + 1];
            var longLength = UsesLongLength(command);
            var header = longLength ? 4 : 3;
            if (index + header > buffer.Length)
            {
                break;
            }

            var size = longLength
                ? (buffer[index + 2] << 8) | buffer[index + 3]
                : buffer[index + 2];
            if (index + header + size > buffer.Length)
            {
                break;
            }

            var payload = new byte[size];
            Buffer.BlockCopy(buffer, index + header, payload, 0, size);
            frames.Add(new JblAaFrame(command, payload));
            index += header + size;
        }

        return frames;
    }
}
