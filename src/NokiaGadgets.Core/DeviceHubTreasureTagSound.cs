using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace NokiaGadgets.Core;

/// <summary>Requests background playback from the original Device Hub sound player.</summary>
public sealed class DeviceHubTreasureTagSound
{
    public const string CapabilityFileName = "treasure-tag-sound-service.txt";
    public const string RequestFileName = "treasure-tag-sound-request.txt";
    public const string ResponseFileName = "treasure-tag-sound-response.txt";
    public const string FindPhoneFileName = "treasure-tag-find-phone.wav";
    public const string LostTagFileName = "treasure-tag-lost-tag.wav";

    private const string LockFileName = "treasure-tag-sound.lock";
    private const int ServiceHeaderLength = 88;
    private const int PollMilliseconds = 50;

    private readonly string _folder;
    private readonly TimeSpan _timeout;
    private readonly Action<int> _wait;

    public DeviceHubTreasureTagSound(string folder, TimeSpan timeout, Action<int>? wait = null)
    {
        _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        _timeout = timeout;
        _wait = wait ?? Thread.Sleep;
    }

    public bool IsAvailable => ReadShared(Path.Combine(_folder, CapabilityFileName)) == "1";

    public bool TryPlay(string audioUri, string sourcePath)
    {
        var findPhone = audioUri == TreasureTagAlertSoundCatalog.FindPhoneUri;
        if (!findPhone && audioUri != TreasureTagAlertSoundCatalog.LostTagUri)
        {
            throw new ArgumentException("Unknown Treasure Tag alert sound.", nameof(audioUri));
        }

        if (!IsAvailable)
        {
            return false;
        }

        FileStream gate;
        try
        {
            gate = new FileStream(
                Path.Combine(_folder, LockFileName),
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException)
        {
            // Another process is sending an alert; this alert can use its toast sound.
            return false;
        }

        using (gate)
        {
            PrepareAudio(sourcePath, Path.Combine(_folder, findPhone ? FindPhoneFileName : LostTagFileName));

            var requestPath = Path.Combine(_folder, RequestFileName);
            var responsePath = Path.Combine(_folder, ResponseFileName);
            var id = Guid.NewGuid().ToString("N");
            var timestamp = DateTime.UtcNow.ToFileTimeUtc().ToString("X16", CultureInfo.InvariantCulture);
            var request = (findPhone ? "F" : "L") + id + timestamp + "\n";
            var temporary = requestPath + "." + id + ".tmp";

            File.Delete(requestPath);
            File.Delete(responsePath);
            try
            {
                File.WriteAllText(temporary, request, Encoding.ASCII);
                File.Move(temporary, requestPath);

                var clock = Stopwatch.StartNew();
                while (clock.Elapsed < _timeout)
                {
                    var response = ReadResponse(responsePath, id);
                    if (response.HasValue)
                    {
                        return response.Value;
                    }

                    _wait(PollMilliseconds);
                }

                // If the service has not claimed the request, cancel it before falling back.
                File.Delete(requestPath);
                var finalResponse = ReadResponse(responsePath, id);
                if (finalResponse.HasValue)
                {
                    return finalResponse.Value;
                }

                // The service may have claimed the request just before the timeout.
                for (var attempt = 0; attempt < 4; attempt++)
                {
                    _wait(PollMilliseconds);
                    finalResponse = ReadResponse(responsePath, id);
                    if (finalResponse.HasValue)
                    {
                        return finalResponse.Value;
                    }
                }

                return false;
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }

    public static byte[] ConvertToServiceWav(byte[] wav)
    {
        if (wav == null)
        {
            throw new ArgumentNullException(nameof(wav));
        }

        if (wav.Length < 12 || Tag(wav, 0) != "RIFF" || Tag(wav, 8) != "WAVE")
        {
            throw new InvalidDataException("Treasure Tag sound is not a WAV file.");
        }

        var validFormat = false;
        var dataOffset = -1;
        var dataLength = 0;
        var position = 12;
        while (position <= wav.Length - 8)
        {
            var tag = Tag(wav, position);
            var length = BitConverter.ToInt32(wav, position + 4);
            var start = position + 8;
            if (length < 0 || length > wav.Length - start)
            {
                throw new InvalidDataException("Treasure Tag sound contains an invalid WAV chunk.");
            }

            if (tag == "fmt ")
            {
                validFormat = length >= 16
                    && BitConverter.ToUInt16(wav, start) == 1
                    && BitConverter.ToUInt16(wav, start + 2) == 2
                    && BitConverter.ToInt32(wav, start + 4) == 48000
                    && BitConverter.ToUInt16(wav, start + 12) == 4
                    && BitConverter.ToUInt16(wav, start + 14) == 16;
            }
            else if (tag == "data")
            {
                dataOffset = start;
                dataLength = length;
                break;
            }

            position = start + length + (length & 1);
        }

        if (!validFormat || dataOffset < 0 || dataLength == 0 || dataLength % 4 != 0)
        {
            throw new InvalidDataException("Treasure Tag sound must be 48 kHz, 16-bit stereo PCM.");
        }

        var outputLength = dataLength * 2;
        using var stream = new MemoryStream(ServiceHeaderLength + outputLength);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(ServiceHeaderLength + outputLength - 8);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)3);
        writer.Write((short)2);
        writer.Write(48000);
        writer.Write(384000);
        writer.Write((short)8);
        writer.Write((short)32);
        writer.Write(Encoding.ASCII.GetBytes("fact"));
        writer.Write(4);
        writer.Write(dataLength / 4);
        writer.Write(Encoding.ASCII.GetBytes("PEAK"));
        writer.Write(24);
        writer.Write(new byte[24]);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(outputLength);
        writer.Flush();

        var result = new byte[ServiceHeaderLength + outputLength];
        Array.Copy(stream.GetBuffer(), result, ServiceHeaderLength);
        for (var index = 0; index < dataLength / 2; index++)
        {
            var sample = (short)(wav[dataOffset + index * 2] | (wav[dataOffset + index * 2 + 1] << 8));
            var bits = new FloatBits { Value = sample / 32768f }.Bits;
            var offset = ServiceHeaderLength + index * 4;
            result[offset] = (byte)bits;
            result[offset + 1] = (byte)(bits >> 8);
            result[offset + 2] = (byte)(bits >> 16);
            result[offset + 3] = (byte)(bits >> 24);
        }

        return result;
    }

    private static void PrepareAudio(string sourcePath, string destinationPath)
    {
        var sourceLength = new FileInfo(sourcePath).Length;
        var destination = new FileInfo(destinationPath);
        // Both packaged sounds use a canonical 44-byte PCM header.
        const int packagedHeaderLength = 44;
        if (destination.Exists
            && destination.Length == ServiceHeaderLength + (sourceLength - packagedHeaderLength) * 2)
        {
            return;
        }

        var converted = ConvertToServiceWav(File.ReadAllBytes(sourcePath));
        var temporary = destinationPath + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, converted);
            File.Delete(destinationPath);
            File.Move(temporary, destinationPath);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static bool? ReadResponse(string path, string id)
    {
        var response = ReadShared(path);
        if (response == id + "|0\n")
        {
            return true;
        }

        if (response == id + "|1\n")
        {
            return false;
        }

        return null;
    }

    private static string? ReadShared(string path)
    {
        try
        {
            using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.ASCII);
            return reader.ReadToEnd();
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static string Tag(byte[] data, int offset) => Encoding.ASCII.GetString(data, offset, 4);

    [StructLayout(LayoutKind.Explicit)]
    private struct FloatBits
    {
        [FieldOffset(0)] public float Value;
        [FieldOffset(0)] public int Bits;
    }
}
