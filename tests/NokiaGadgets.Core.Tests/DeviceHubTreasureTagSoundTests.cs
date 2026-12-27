using System.Text;
using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHubTreasureTagSoundTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "nokia-tag-sound-" + Guid.NewGuid().ToString("N"));
    private readonly string _source;

    public DeviceHubTreasureTagSoundTests()
    {
        Directory.CreateDirectory(_folder);
        _source = Path.Combine(_folder, "source.wav");
        File.WriteAllBytes(_source, Pcm(0, 16384, -32768, 32767));
    }

    public void Dispose() => Directory.Delete(_folder, true);

    [Fact]
    public void Converts_pcm_to_the_float_wav_layout_read_by_device_hub()
    {
        var result = DeviceHubTreasureTagSound.ConvertToServiceWav(File.ReadAllBytes(_source));

        Assert.Equal("RIFF", Encoding.ASCII.GetString(result, 0, 4));
        Assert.Equal(3, BitConverter.ToUInt16(result, 20));
        Assert.Equal(2, BitConverter.ToUInt16(result, 22));
        Assert.Equal(48000, BitConverter.ToInt32(result, 24));
        Assert.Equal(32, BitConverter.ToUInt16(result, 34));
        Assert.Equal("data", Encoding.ASCII.GetString(result, 80, 4));
        Assert.Equal(16, BitConverter.ToInt32(result, 84));
        Assert.Equal(88 + 16, result.Length);
        Assert.Equal(result.Length - 8, BitConverter.ToInt32(result, 4));
        Assert.Equal(0f, BitConverter.ToSingle(result, 88));
        Assert.Equal(0.5f, BitConverter.ToSingle(result, 92));
        Assert.Equal(-1f, BitConverter.ToSingle(result, 96));
        Assert.Equal(32767 / 32768f, BitConverter.ToSingle(result, 100));
    }

    [Fact]
    public void Rejects_unsupported_audio()
    {
        Assert.Throws<InvalidDataException>(() => DeviceHubTreasureTagSound.ConvertToServiceWav(new byte[10]));
        var mono = Pcm(0, 0);
        mono[22] = 1;
        Assert.Throws<InvalidDataException>(() => DeviceHubTreasureTagSound.ConvertToServiceWav(mono));
    }

    [Theory]
    [InlineData(true, "F", "treasure-tag-find-phone.wav")]
    [InlineData(false, "L", "treasure-tag-lost-tag.wav")]
    public void Sends_the_selected_sound_and_waits_for_the_service(bool findPhone, string kind, string file)
    {
        MarkAvailable();
        string? request = null;
        var sound = new DeviceHubTreasureTagSound(_folder, TimeSpan.FromSeconds(2), _ =>
        {
            var path = Path.Combine(_folder, DeviceHubTreasureTagSound.RequestFileName);
            request = File.ReadAllText(path);
            File.Delete(path);
            File.WriteAllText(
                Path.Combine(_folder, DeviceHubTreasureTagSound.ResponseFileName),
                request.Substring(1, 32) + "|0\n");
        });

        var uri = findPhone ? TreasureTagAlertSoundCatalog.FindPhoneUri : TreasureTagAlertSoundCatalog.LostTagUri;
        Assert.True(sound.TryPlay(uri, _source));

        Assert.NotNull(request);
        Assert.Equal(50, request!.Length);
        Assert.StartsWith(kind, request);
        Assert.EndsWith("\n", request);
        Assert.True(File.Exists(Path.Combine(_folder, file)));
    }

    [Fact]
    public void Older_service_without_sound_support_falls_back_without_writing_a_request()
    {
        var sound = new DeviceHubTreasureTagSound(_folder, TimeSpan.FromSeconds(2), _ =>
            throw new InvalidOperationException("Should not wait."));

        Assert.False(sound.TryPlay(TreasureTagAlertSoundCatalog.FindPhoneUri, _source));
        Assert.False(File.Exists(Path.Combine(_folder, DeviceHubTreasureTagSound.RequestFileName)));
    }

    [Fact]
    public void Service_failure_falls_back_to_the_toast()
    {
        MarkAvailable();
        var sound = new DeviceHubTreasureTagSound(_folder, TimeSpan.FromSeconds(2), _ =>
        {
            var path = Path.Combine(_folder, DeviceHubTreasureTagSound.RequestFileName);
            var request = File.ReadAllText(path);
            File.Delete(path);
            File.WriteAllText(
                Path.Combine(_folder, DeviceHubTreasureTagSound.ResponseFileName),
                request.Substring(1, 32) + "|1\n");
        });

        Assert.False(sound.TryPlay(TreasureTagAlertSoundCatalog.FindPhoneUri, _source));
    }

    [Fact]
    public void Timeout_removes_the_pending_request_and_ignores_old_responses()
    {
        MarkAvailable();
        File.WriteAllText(
            Path.Combine(_folder, DeviceHubTreasureTagSound.ResponseFileName),
            "00000000000000000000000000000000|0\n");
        var sound = new DeviceHubTreasureTagSound(_folder, TimeSpan.FromMilliseconds(30));

        Assert.False(sound.TryPlay(TreasureTagAlertSoundCatalog.FindPhoneUri, _source));
        Assert.False(File.Exists(Path.Combine(_folder, DeviceHubTreasureTagSound.RequestFileName)));
    }

    private void MarkAvailable() =>
        File.WriteAllText(Path.Combine(_folder, DeviceHubTreasureTagSound.CapabilityFileName), "1");

    private static byte[] Pcm(params short[] samples)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + samples.Length * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)2);
        writer.Write(48000);
        writer.Write(192000);
        writer.Write((short)4);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(samples.Length * 2);
        foreach (var sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return stream.ToArray();
    }
}
