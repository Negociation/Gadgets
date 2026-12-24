using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NotificationBlinkSessionTests
{
    [Fact]
    public void Blink_stays_active_until_the_last_started_notification_ends()
    {
        var session = new NotificationBlinkSession();

        Assert.True(session.Started(10));
        Assert.False(session.Started(11));
        Assert.True(session.IsActive);
        Assert.False(session.Ended(10));
        Assert.True(session.IsActive);
        Assert.True(session.Ended(11));
        Assert.False(session.IsActive);
    }

    [Fact]
    public void Ending_an_unknown_notification_does_not_clear_an_active_blink()
    {
        var session = new NotificationBlinkSession();
        session.Started(10);

        Assert.False(session.Ended(99));
        Assert.True(session.IsActive);
    }
}
