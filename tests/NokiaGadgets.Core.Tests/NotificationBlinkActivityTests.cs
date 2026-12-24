using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NotificationBlinkActivityTests
{
    [Fact]
    public void Listing_refresh_must_not_clear_blink_while_a_notification_is_active()
    {
        Assert.True(NotificationBlinkActivity.IsActive(NotificationBlinkActivity.Encode(true)));
        Assert.False(NotificationBlinkActivity.ShouldClearLatchedBlink(NotificationBlinkActivity.Encode(true)));
        Assert.True(NotificationBlinkActivity.ShouldClearLatchedBlink(NotificationBlinkActivity.Encode(false)));
        Assert.True(NotificationBlinkActivity.ShouldClearLatchedBlink(null));
    }
}
