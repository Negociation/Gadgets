using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class MyrskyBrightnessTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 33)]
    [InlineData(2, 66)]
    [InlineData(3, 99)]
    public void Device_hub_maps_charger_levels_to_slider_positions(int deviceLevel, int sliderValue)
    {
        Assert.Equal(sliderValue, MyrskyBrightness.ToSliderValue(deviceLevel));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(16, 0)]
    [InlineData(17, 1)]
    [InlineData(50, 1)]
    [InlineData(51, 2)]
    [InlineData(83, 2)]
    [InlineData(84, 3)]
    [InlineData(100, 3)]
    public void Device_hub_maps_slider_positions_back_to_charger_levels(int sliderValue, int deviceLevel)
    {
        Assert.Equal(deviceLevel, MyrskyBrightness.ToDeviceLevel(sliderValue));
    }

    [Theory]
    [InlineData(0, DeviceChoiceIds.Off)]
    [InlineData(1, DeviceChoiceIds.Low)]
    [InlineData(2, DeviceChoiceIds.Medium)]
    [InlineData(3, DeviceChoiceIds.High)]
    public void Slider_label_matches_the_four_nokia_gadgets_brightness_steps(int deviceLevel, string label)
    {
        Assert.Equal(label, MyrskyBrightness.LabelFor(deviceLevel));
    }
}
