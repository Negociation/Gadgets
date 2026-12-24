using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class GattWriteModeTests
{
    [Fact]
    public void Myrsky_double_blink_must_write_without_response()
    {
        Assert.True(GattWriteMode.ShouldWriteWithoutResponse(
            requestedWithoutResponse: false,
            allowsWriteWithResponse: false,
            allowsWriteWithoutResponse: true));
    }

    [Fact]
    public void Characteristic_that_accepts_write_with_response_keeps_the_requested_mode()
    {
        Assert.False(GattWriteMode.ShouldWriteWithoutResponse(
            requestedWithoutResponse: false,
            allowsWriteWithResponse: true,
            allowsWriteWithoutResponse: true));
        Assert.True(GattWriteMode.ShouldWriteWithoutResponse(
            requestedWithoutResponse: true,
            allowsWriteWithResponse: true,
            allowsWriteWithoutResponse: true));
    }
}
