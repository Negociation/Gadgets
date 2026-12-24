using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class GattStringDecoderTests
{
    [Fact]
    public void Utf8_payload_is_trimmed_and_nuls_are_removed()
    {
        var payload = new byte[] { 0x30, 0x46, 0x33, 0x44, 0x00, 0x20, 0x20 };

        Assert.Equal("0F3D", GattStringDecoder.Decode(payload));
    }

    [Fact]
    public void Empty_or_missing_payload_returns_null()
    {
        Assert.Null(GattStringDecoder.Decode(null));
        Assert.Null(GattStringDecoder.Decode(Array.Empty<byte>()));
        Assert.Null(GattStringDecoder.Decode(new byte[] { 0x00, 0x20 }));
    }

    [Fact]
    public void Version_text_keeps_the_surface_software_shape()
    {
        Assert.Equal("5.150.139", GattStringDecoder.DecodeVersion("5.150.139"));
        Assert.Null(GattStringDecoder.DecodeVersion(" "));
        Assert.Null(GattStringDecoder.DecodeVersion("not-a-version"));
    }
}
