using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class AutoWizardPolicyTests
{
    [Fact]
    public void Default_keeps_automatic_wizard_on()
    {
        Assert.True(AutoWizardPreference.DefaultEnabled);
        Assert.True(AutoWizardPreference.IsEnabled(null));
    }

    [Fact]
    public void Compatible_catalog_device_can_open_the_wizard()
    {
        Assert.True(AutoWizardPolicy.IsCompatible("Edifier W820BT"));
        Assert.True(AutoWizardPolicy.IsCompatible("Wireless Charger"));
        Assert.True(AutoWizardPolicy.IsCompatible("Nokia BH-121"));
        Assert.False(AutoWizardPolicy.IsCompatible("Random Speaker"));
        Assert.False(AutoWizardPolicy.IsCompatible(null));
    }

    [Fact]
    public void Launch_requires_setting_connection_compatibility_and_unfinished_oobe()
    {
        Assert.True(AutoWizardPolicy.ShouldLaunch(true, true, false, false, "Nokia BH-907"));
        Assert.False(AutoWizardPolicy.ShouldLaunch(false, true, false, false, "Nokia BH-907"));
        Assert.False(AutoWizardPolicy.ShouldLaunch(true, false, false, false, "Nokia BH-907"));
        Assert.False(AutoWizardPolicy.ShouldLaunch(true, true, true, false, "Nokia BH-907"));
        Assert.False(AutoWizardPolicy.ShouldLaunch(true, true, false, true, "Nokia BH-907"));
        Assert.False(AutoWizardPolicy.ShouldLaunch(true, true, false, false, "Generic Headset"));
    }

    [Fact]
    public void Tracker_primes_already_connected_devices_and_launches_only_on_a_new_connection()
    {
        var tracker = new AutoWizardConnectionTracker();
        tracker.Prime(new[]
        {
            Snapshot("60:F4:3A:B4:9A:6F", "Edifier W820BT", connected: true)
        });

        Assert.Empty(tracker.Observe(new[]
        {
            Snapshot("60:F4:3A:B4:9A:6F", "Edifier W820BT", connected: true)
        }, settingEnabled: true));

        tracker.Observe(new[]
        {
            Snapshot("60:F4:3A:B4:9A:6F", "Edifier W820BT", connected: false)
        }, settingEnabled: true);

        var launched = tracker.Observe(new[]
        {
            Snapshot("60:F4:3A:B4:9A:6F", "Edifier W820BT", connected: true)
        }, settingEnabled: true);

        Assert.Equal(new[] { "60:F4:3A:B4:9A:6F" }, launched);
    }

    [Fact]
    public void Tracker_skips_generic_bluetooth_even_on_a_new_connection()
    {
        var tracker = new AutoWizardConnectionTracker();
        tracker.Prime(Array.Empty<AutoWizardDeviceSnapshot>());

        var launched = tracker.Observe(new[]
        {
            Snapshot("11:22:33:44:55:66", "Random Speaker", connected: true)
        }, settingEnabled: true);

        Assert.Empty(launched);
    }

    [Fact]
    public void Monitor_stays_alive_when_background_or_auto_wizard_is_on()
    {
        Assert.True(MonitorKeepAlivePolicy.ShouldKeepRunning(backgroundEnabled: true, autoWizardEnabled: false));
        Assert.True(MonitorKeepAlivePolicy.ShouldKeepRunning(backgroundEnabled: false, autoWizardEnabled: true));
        Assert.False(MonitorKeepAlivePolicy.ShouldKeepRunning(backgroundEnabled: false, autoWizardEnabled: false));
    }

    private static AutoWizardDeviceSnapshot Snapshot(string address, string name, bool connected)
    {
        return new AutoWizardDeviceSnapshot(address, name, connected, oobeCompleted: false, hidden: false);
    }
}
