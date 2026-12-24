using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ExclusionBlockStampTests
{
    [Fact]
    public void Blocked_app_shows_the_stored_blink_block_date()
    {
        var blockedAt = new DateTime(2026, 12, 21, 18, 0, 0, DateTimeKind.Utc);

        Assert.Equal(blockedAt, ExclusionBlockStamp.VisibleSince(isBlocked: true, blockedAt));
    }

    [Fact]
    public void Unblocked_app_ignores_a_stored_blink_block_date()
    {
        var blockedAt = new DateTime(2026, 12, 21, 18, 0, 0, DateTimeKind.Utc);

        Assert.Null(ExclusionBlockStamp.VisibleSince(isBlocked: false, blockedAt));
        Assert.Null(ExclusionBlockStamp.VisibleSince(isBlocked: true, null));
    }
}
