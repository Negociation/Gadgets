using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ChargerBlinkPulseTests
{
    [Fact]
    public void Enabling_notification_led_only_clears_the_blink_latch()
    {
        Assert.Equal(new byte[] { ChargerBlinkPulse.Clear }, ChargerBlinkPulse.ForLedToggle(enabled: true));
        Assert.Equal(new byte[] { ChargerBlinkPulse.Clear }, ChargerBlinkPulse.ForLedToggle(enabled: false));
    }

    [Fact]
    public void A_windows_notification_starts_double_blink_and_leaves_the_stop_for_the_end_of_the_event()
    {
        Assert.Equal(new byte[] { ChargerBlinkPulse.Start }, ChargerBlinkPulse.ForNotification());
    }
}
