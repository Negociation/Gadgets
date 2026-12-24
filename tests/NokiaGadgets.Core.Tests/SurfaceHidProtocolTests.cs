using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class SurfaceHidProtocolTests
{
    [Fact]
    public void Pen_pressure_feature_report_is_report_id_plus_curve()
    {
        var report = SurfacePenPressureHid.CreateSetReport(reportId: 7, curve: 9);

        Assert.Equal(new byte[] { 7, 9 }, report);
        Assert.Equal(9, SurfacePenPressureHid.ParseCurve(new byte[] { 7, 9 }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Pen_pressure_rejects_curves_outside_one_to_twelve(int curve)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SurfacePenPressureHid.CreateSetReport(1, curve));
    }

    [Fact]
    public void Mouse_2022_dpi_set_report_uses_little_endian_dpi()
    {
        var report = SurfaceMouse2022Hid.CreateSetDpiReport(1000);

        Assert.Equal(new byte[] { 36, 22, 3, 0, 0xE8, 0x03 }, report);
    }

    [Fact]
    public void Mouse_2022_dpi_get_report_and_parse()
    {
        Assert.Equal(new byte[] { 36, 23, 1, 0 }, SurfaceMouse2022Hid.CreateGetDpiReport());
        Assert.Equal(1600, SurfaceMouse2022Hid.ParseDpi(new byte[] { 39, 23, 0, 3, 0, 0x40, 0x06 }));
    }

    [Fact]
    public void Mouse_2022_reverse_wheel_reports()
    {
        Assert.Equal(new byte[] { 36, 10, 2, 0, 1 }, SurfaceMouse2022Hid.CreateSetWheelReport(true));
        Assert.True(SurfaceMouse2022Hid.ParseReverseWheel(new byte[] { 39, 11, 0, 2, 0, 1 }));
        Assert.False(SurfaceMouse2022Hid.ParseReverseWheel(new byte[] { 39, 11, 0, 2, 0, 0 }));
    }

    [Fact]
    public void Keyboard_2022_emoji_reports()
    {
        Assert.Equal(new byte[] { 36, 8, 14, 0, 9, 7, 15, 44, 0 }, SurfaceKeyboard2022Hid.CreateSetEmojiReport(emoji: true));
        Assert.Equal(new byte[] { 36, 8, 14, 0, 9, 7, 128, 0, 0 }, SurfaceKeyboard2022Hid.CreateSetEmojiReport(emoji: false));
        Assert.True(SurfaceKeyboard2022Hid.ParseEmoji(new byte[] { 39, 9, 0, 14, 0, 9, 7, 15, 44, 0, 0, 0, 0, 0, 0, 0, 0, 0 }));
    }

    [Fact]
    public void Mouse_keyboard_2022_reset_report()
    {
        Assert.Equal(new byte[] { 36, 46, 1, 0 }, SurfaceHidCatalog.CreateResetReport());
    }

    [Fact]
    public void Pnp_id_extracts_microsoft_product_id()
    {
        var payload = new byte[] { 0x02, 0x5E, 0x04, 0x54, 0x08, 0x00, 0x01 };

        var productId = SurfacePnpId.ProductIdFrom(payload);

        Assert.Equal((ushort)0x0854, productId);
        Assert.Equal(SurfaceHidCatalog.Mouse2022ProductId, productId);
    }

    [Fact]
    public void Battery_health_reads_cycle_count_when_flagged()
    {
        var payload = new byte[] { 0x02, 0x2C, 0x01 };

        var health = SurfaceBatteryHealth.Parse(payload);

        Assert.Equal((ushort)0x012C, health.CycleCount);
        Assert.Null(health.Summary);
    }
}
