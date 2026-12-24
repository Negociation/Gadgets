using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryMediaResolverTests
{
    private const string W820Name = "EDIFIER W820BT";
    private const string W820RenderId =
        @"\\?\SWD#MMDEVAPI#{0.0.0.00000000}.{b09aff46-bfc7-4235-a16d-53019700c6e8}#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
    private const string W820HandsFreeRenderId =
        @"\\?\SWD#MMDEVAPI#{0.0.0.00000000}.{6e9303d4-6904-4142-860e-0f690dd39127}#{934bd8a8-a593-445a-9e1d-a915ffaca629}";
    private const string W820CaptureId =
        @"\\?\SWD#MMDEVAPI#{0.0.1.00000000}.{153d9e62-49a1-4363-993a-4c31abcf7a7c}#{2eef81be-33fa-4800-9670-1cd474972c3f}";
    private const string SpeakerId =
        @"\\?\SWD#MMDEVAPI#{0.0.0.00000000}.{e349fb68-7401-4d47-946d-12e4013ef9e2}#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
    private const string BrioId =
        @"\\?\SWD#MMDEVAPI#{0.0.1.00000000}.{2d9f86db-cb0a-4eef-bc93-c77525d5ca7c}#{2eef81be-33fa-4800-9670-1cd474972c3f}";

    [Fact]
    public void Disconnected_headset_keeps_audio_and_microphone_available()
    {
        var status = Resolve(
            W820Name,
            AccessoryKind.W820Bt,
            new[]
            {
                Render("Fones de ouvido (EDIFIER W820BT)", W820RenderId, enabled: false),
                Capture("Headset (EDIFIER W820BT)", W820CaptureId, enabled: false)
            },
            SpeakerId,
            BrioId);

        Assert.Equal(MediaLinkState.Available, status.Audio);
        Assert.Equal(MediaLinkState.Available, status.Microphone);
        Assert.False(status.IsInUse);
    }

    [Fact]
    public void Connected_audio_and_microphone_stay_separate_from_the_default_device()
    {
        var status = Resolve(
            W820Name,
            AccessoryKind.W820Bt,
            ConnectedW820(),
            SpeakerId,
            BrioId);

        Assert.Equal(MediaLinkState.Connected, status.Audio);
        Assert.Equal(MediaLinkState.Connected, status.Microphone);
        Assert.False(status.IsInUse);
    }

    [Fact]
    public void Default_windows_output_marks_the_headset_in_use()
    {
        var status = Resolve(
            W820Name,
            AccessoryKind.W820Bt,
            ConnectedW820(),
            W820RenderId,
            BrioId);

        Assert.Equal(MediaLinkState.ConnectedAndUsed, status.Audio);
        Assert.Equal(MediaLinkState.Connected, status.Microphone);
        Assert.True(status.IsInUse);
    }

    [Fact]
    public void Default_windows_input_marks_the_headset_in_use()
    {
        var status = Resolve(
            W820Name,
            AccessoryKind.W820Bt,
            ConnectedW820(),
            SpeakerId,
            W820CaptureId);

        Assert.Equal(MediaLinkState.Connected, status.Audio);
        Assert.Equal(MediaLinkState.ConnectedAndUsed, status.Microphone);
        Assert.True(status.IsInUse);
    }

    [Fact]
    public void Hands_free_playback_counts_as_connected_audio()
    {
        var status = Resolve(
            W820Name,
            AccessoryKind.W820Bt,
            new[]
            {
                Render("Headset (EDIFIER W820BT Hands-Free)", W820HandsFreeRenderId, enabled: true),
                Capture("Headset (EDIFIER W820BT)", W820CaptureId, enabled: false)
            },
            SpeakerId,
            BrioId);

        Assert.Equal(MediaLinkState.Connected, status.Audio);
        Assert.Equal(MediaLinkState.Available, status.Microphone);
        Assert.False(status.IsInUse);
    }

    [Fact]
    public void Speaker_without_a_microphone_hides_the_microphone_state()
    {
        var status = Resolve(
            "Nokia MD-12",
            AccessoryKind.Md12,
            Array.Empty<AudioEndpointSnapshot>(),
            SpeakerId,
            BrioId);

        Assert.Equal(MediaLinkState.Available, status.Audio);
        Assert.Equal(MediaLinkState.None, status.Microphone);
        Assert.False(status.IsInUse);
    }

    [Fact]
    public void Tag_without_windows_audio_hides_both_icons()
    {
        var status = Resolve(
            "Treasure Tag",
            AccessoryKind.TreasureTag,
            Array.Empty<AudioEndpointSnapshot>(),
            SpeakerId,
            BrioId);

        Assert.Equal(MediaLinkState.None, status.Audio);
        Assert.Equal(MediaLinkState.None, status.Microphone);
        Assert.False(MediaLinkVisual.IsVisible(status.Audio));
        Assert.False(MediaLinkVisual.IsVisible(status.Microphone));
    }

    [Fact]
    public void Unknown_device_uses_windows_endpoints_for_capability_and_connection()
    {
        var status = Resolve(
            "Office Speaker",
            AccessoryKind.Unknown,
            new[]
            {
                Render("Alto-falantes (Office Speaker)", SpeakerId, enabled: true),
                Capture("Microphone (Logitech BRIO)", BrioId, enabled: true)
            },
            SpeakerId,
            BrioId);

        Assert.Equal(MediaLinkState.ConnectedAndUsed, status.Audio);
        Assert.Equal(MediaLinkState.None, status.Microphone);
        Assert.True(status.IsInUse);
    }

    [Fact]
    public void Available_profile_uses_eighty_percent_opacity()
    {
        Assert.True(MediaLinkVisual.IsVisible(MediaLinkState.Available));
        Assert.Equal(0.8, MediaLinkVisual.Opacity(MediaLinkState.Available));
        Assert.Equal(1.0, MediaLinkVisual.Opacity(MediaLinkState.Connected));
        Assert.Equal(1.0, MediaLinkVisual.Opacity(MediaLinkState.ConnectedAndUsed));
    }

    [Fact]
    public void Other_devices_endpoints_are_ignored()
    {
        var status = Resolve(
            W820Name,
            AccessoryKind.W820Bt,
            new[]
            {
                Render("Fones de ouvido (Nokia BH-121)", W820RenderId, enabled: true),
                Capture("Headset (Nokia BH-121)", W820CaptureId, enabled: true)
            },
            W820RenderId,
            W820CaptureId);

        Assert.Equal(MediaLinkState.Available, status.Audio);
        Assert.Equal(MediaLinkState.Available, status.Microphone);
        Assert.False(status.IsInUse);
    }

    private static AccessoryMediaStatus Resolve(
        string deviceName,
        AccessoryKind kind,
        IReadOnlyList<AudioEndpointSnapshot> endpoints,
        string defaultRenderId,
        string defaultCaptureId)
    {
        var profile = kind == AccessoryKind.Unknown
            ? NokiaAccessoryCatalog.Resolve(deviceName)
            : NokiaAccessoryCatalog.All.First(item => item.Kind == kind);
        return AccessoryMediaResolver.Resolve(deviceName, profile, endpoints, defaultRenderId, defaultCaptureId);
    }

    private static AudioEndpointSnapshot[] ConnectedW820()
    {
        return new[]
        {
            Render("Fones de ouvido (EDIFIER W820BT)", W820RenderId, enabled: true),
            Render("Headset (EDIFIER W820BT Hands-Free)", W820HandsFreeRenderId, enabled: true),
            Capture("Headset (EDIFIER W820BT)", W820CaptureId, enabled: true)
        };
    }

    private static AudioEndpointSnapshot Render(string name, string id, bool enabled)
    {
        return new AudioEndpointSnapshot(id, name, isRender: true, enabled);
    }

    private static AudioEndpointSnapshot Capture(string name, string id, bool enabled)
    {
        return new AudioEndpointSnapshot(id, name, isRender: false, enabled);
    }
}
