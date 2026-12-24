using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TileLocationRotationTests
{
    [Fact]
    public void Tile_with_last_location_fades_identity_text_and_later_shows_the_place()
    {
        var sawIdentity = false;
        var sawLocation = false;
        var sawFade = false;

        for (var elapsed = 0d; elapsed < TileLocationRotation.CycleSeconds; elapsed += 0.1)
        {
            var frame = TileLocationRotation.Resolve(
                "F0:65:DD:8F:EE:F5",
                elapsed,
                hasLocation: true,
                usesList: false,
                isAddDevice: false);

            if (frame.IdentityOpacity >= 0.99 && frame.LocationOpacity <= 0.01)
            {
                sawIdentity = true;
            }

            if (frame.LocationOpacity >= 0.99 && frame.IdentityOpacity <= 0.01)
            {
                sawLocation = true;
            }

            if ((frame.IdentityOpacity > 0.01 && frame.IdentityOpacity < 0.99)
                || (frame.LocationOpacity > 0.01 && frame.LocationOpacity < 0.99))
            {
                sawFade = true;
            }
        }

        Assert.True(sawIdentity);
        Assert.True(sawLocation);
        Assert.True(sawFade);
    }

    [Fact]
    public void Two_tiles_do_not_rotate_in_lockstep()
    {
        var differed = false;
        for (var elapsed = 0d; elapsed < TileLocationRotation.CycleSeconds; elapsed += 0.2)
        {
            var first = TileLocationRotation.Resolve(
                "AA:AA:AA:AA:AA:01",
                elapsed,
                hasLocation: true,
                usesList: false,
                isAddDevice: false);
            var second = TileLocationRotation.Resolve(
                "F0:65:DD:8F:EE:F5",
                elapsed,
                hasLocation: true,
                usesList: false,
                isAddDevice: false);
            if (Math.Abs(first.LocationOpacity - second.LocationOpacity) > 0.05)
            {
                differed = true;
                break;
            }
        }

        Assert.True(differed);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void List_mode_add_device_and_missing_location_keep_identity_text(
        bool hasLocation,
        bool usesList,
        bool isAddDevice)
    {
        var frame = TileLocationRotation.Resolve(
            "F0:65:DD:8F:EE:F5",
            4,
            hasLocation,
            usesList,
            isAddDevice);

        Assert.Equal(1, frame.IdentityOpacity);
        Assert.Equal(0, frame.LocationOpacity);
    }

    [Fact]
    public void Disabled_tile_preview_keeps_identity_text_even_with_a_saved_location()
    {
        var frame = TileLocationRotation.Resolve(
            "F0:65:DD:8F:EE:F5",
            8,
            hasLocation: true,
            usesList: false,
            isAddDevice: false,
            previewEnabled: false);

        Assert.Equal(1, frame.IdentityOpacity);
        Assert.Equal(0, frame.LocationOpacity);
    }
}

