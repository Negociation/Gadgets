using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ChargerBlinkReconcileWritePolicyTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 24, 6, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Remaining_toast_does_not_write_a_notification_clear()
    {
        Assert.False(ChargerBlinkReconcileWritePolicy.ShouldWriteClear(
            shouldRemainBlinking: true,
            latchActive: true,
            lastIdleClearUtc: NowUtc,
            nowUtc: NowUtc));
    }

    [Fact]
    public void Latched_blink_with_no_remaining_toast_writes_clear_immediately()
    {
        Assert.True(ChargerBlinkReconcileWritePolicy.ShouldWriteClear(
            shouldRemainBlinking: false,
            latchActive: true,
            lastIdleClearUtc: NowUtc,
            nowUtc: NowUtc));
    }

    [Fact]
    public void Idle_charger_writes_the_first_recovery_clear()
    {
        Assert.True(ChargerBlinkReconcileWritePolicy.ShouldWriteClear(
            shouldRemainBlinking: false,
            latchActive: false,
            lastIdleClearUtc: null,
            nowUtc: NowUtc));
    }

    [Fact]
    public void Idle_charger_skips_clear_inside_the_recovery_interval()
    {
        Assert.False(ChargerBlinkReconcileWritePolicy.ShouldWriteClear(
            shouldRemainBlinking: false,
            latchActive: false,
            lastIdleClearUtc: NowUtc,
            nowUtc: NowUtc.AddSeconds(2)));
    }

    [Fact]
    public void Idle_charger_writes_clear_again_after_the_recovery_interval()
    {
        Assert.True(ChargerBlinkReconcileWritePolicy.ShouldWriteClear(
            shouldRemainBlinking: false,
            latchActive: false,
            lastIdleClearUtc: NowUtc,
            nowUtc: NowUtc.Add(ChargerBlinkReconcileWritePolicy.IdleClearInterval)));
    }

    [Fact]
    public void Remaining_toast_starts_blink_only_when_the_latch_is_idle()
    {
        Assert.True(ChargerBlinkReconcileWritePolicy.ShouldWriteStart(
            shouldRemainBlinking: true,
            latchActive: false));
        Assert.False(ChargerBlinkReconcileWritePolicy.ShouldWriteStart(
            shouldRemainBlinking: true,
            latchActive: true));
        Assert.False(ChargerBlinkReconcileWritePolicy.ShouldWriteStart(
            shouldRemainBlinking: false,
            latchActive: false));
    }
}
