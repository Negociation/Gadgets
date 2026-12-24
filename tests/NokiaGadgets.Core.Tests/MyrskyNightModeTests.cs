using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class MyrskyNightModeTests
{
    [Fact]
    public void Night_window_crossing_midnight_is_software_schedule_on_the_same_light()
    {
        var start = new TimeSpan(22, 0, 0);
        var end = new TimeSpan(7, 0, 0);

        Assert.True(MyrskyNightMode.IsActive(new DateTime(2026, 12, 20, 23, 0, 0), start, end));
        Assert.True(MyrskyNightMode.IsActive(new DateTime(2026, 12, 21, 6, 30, 0), start, end));
        Assert.False(MyrskyNightMode.IsActive(new DateTime(2026, 12, 20, 12, 0, 0), start, end));
    }

    [Fact]
    public void Active_brightness_uses_night_level_only_inside_the_configured_hours()
    {
        var start = new TimeSpan(22, 0, 0);
        var end = new TimeSpan(7, 0, 0);

        Assert.Equal(3, MyrskyNightMode.ResolveActiveLevel(new DateTime(2026, 12, 20, 15, 0, 0), 3, 0, start, end));
        Assert.Equal(0, MyrskyNightMode.ResolveActiveLevel(new DateTime(2026, 12, 20, 23, 15, 0), 3, 0, start, end));
    }

    [Fact]
    public void Brightness_choices_are_the_four_hardware_intervals()
    {
        Assert.Equal(new[] { DeviceChoiceIds.Off, DeviceChoiceIds.Low, DeviceChoiceIds.Medium, DeviceChoiceIds.High }, MyrskyBrightness.Labels);
        Assert.Equal(0, MyrskyBrightness.LevelFromLabel("Desligado"));
        Assert.Equal(3, MyrskyBrightness.LevelFromLabel("Alto"));
    }
}
