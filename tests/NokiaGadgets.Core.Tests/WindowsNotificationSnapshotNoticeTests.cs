using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class WindowsNotificationSnapshotNoticeTests
{
    [Fact]
    public void Snapshot_roundtrip_keeps_the_visible_toast_app_ids()
    {
        var encoded = WindowsNotificationSnapshotNoticeCodec.Encode(
            new WindowsNotificationSnapshotNotice(new[]
            {
                "Anysphere.Cursor",
                "Microsoft.Outlook_8wekyb3d8bbwe!App"
            }));

        var decoded = WindowsNotificationSnapshotNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Equal(
            new[] { "Anysphere.Cursor", "Microsoft.Outlook_8wekyb3d8bbwe!App" },
            decoded!.VisibleAppIds);
    }

    [Fact]
    public void Empty_snapshot_roundtrip_means_no_visible_toasts()
    {
        var encoded = WindowsNotificationSnapshotNoticeCodec.Encode(
            new WindowsNotificationSnapshotNotice(Array.Empty<string>()));

        var decoded = WindowsNotificationSnapshotNoticeCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Empty(decoded!.VisibleAppIds);
    }

    [Fact]
    public void Started_or_ended_notice_is_not_decoded_as_a_snapshot()
    {
        var encoded = WindowsNotificationNoticeCodec.Encode(
            new WindowsNotificationNotice("Anysphere.Cursor", "Cursor", 77, ended: true));

        Assert.Null(WindowsNotificationSnapshotNoticeCodec.TryDecode(encoded));
    }

    [Fact]
    public void Snapshot_notice_is_not_decoded_as_a_started_or_ended_notice()
    {
        var encoded = WindowsNotificationSnapshotNoticeCodec.Encode(
            new WindowsNotificationSnapshotNotice(new[] { "Anysphere.Cursor" }));

        Assert.Null(WindowsNotificationNoticeCodec.TryDecode(encoded));
    }
}
