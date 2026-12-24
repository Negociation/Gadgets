using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class WindowsNotificationNoticeTests
{
    [Fact]
    public void Notice_roundtrip_keeps_app_id_and_display_name()
    {
        var encoded = WindowsNotificationNoticeCodec.Encode(
            new WindowsNotificationNotice("Microsoft.Outlook_8wekyb3d8bbwe!App", "Outlook"));

        var decoded = WindowsNotificationNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Equal("Microsoft.Outlook_8wekyb3d8bbwe!App", decoded!.AppId);
        Assert.Equal("Outlook", decoded.AppName);
    }

    [Fact]
    public void Notice_can_carry_only_the_notification_id_when_the_monitor_cannot_read_the_app()
    {
        var encoded = WindowsNotificationNoticeCodec.Encode(
            new WindowsNotificationNotice(string.Empty, string.Empty, 42));

        var decoded = WindowsNotificationNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Equal(42u, decoded!.NotificationId);
        Assert.Equal(string.Empty, decoded.AppId);
        Assert.False(decoded.IsEnded);
    }

    [Fact]
    public void Ended_notice_roundtrip_keeps_the_notification_id()
    {
        var encoded = WindowsNotificationNoticeCodec.Encode(
            new WindowsNotificationNotice("Anysphere.Cursor", "Cursor", 77, ended: true));

        var decoded = WindowsNotificationNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.True(decoded!.IsEnded);
        Assert.Equal(77u, decoded.NotificationId);
        Assert.Equal("Anysphere.Cursor", decoded.AppId);
    }
}
