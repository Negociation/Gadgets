using System.Xml.Linq;
using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public class BatteryProgressToastTests
{
    [Theory]
    [InlineData("Windows.Desktop", true)]
    [InlineData("Windows.Mobile", false)]
    [InlineData("Windows.Xbox", false)]
    [InlineData(null, false)]
    public void Progress_bar_is_only_used_on_desktop(string? deviceFamily, bool expected)
    {
        Assert.Equal(expected, AccessoryToastFactory.SupportsBatteryProgress(deviceFamily));
    }

    [Theory]
    [InlineData(20, "0.2", "20%")]
    [InlineData(5, "0.05", "5%")]
    [InlineData(120, "1", "100%")]
    public void Progress_values_are_the_bindable_fraction_and_label(int percent, string fraction, string label)
    {
        var values = AccessoryToastFactory.BatteryProgressValues(percent);

        Assert.Equal(fraction, values["value"]);
        Assert.Equal(label, values["percent"]);
    }

    [Fact]
    public void Progress_toast_binds_the_level_and_keeps_the_device_and_launch_arguments()
    {
        var toast = XElement.Parse(AccessoryToastFactory.BatteryProgressXml(
            "Buds & Co",
            "Battery",
            "Please charge it.",
            "ms-appx:///Assets/icon.png",
            "device=AA"));

        var binding = toast.Element("visual")!.Element("binding")!;
        var progress = binding.Element("progress")!;
        Assert.Equal("device=AA", (string?)toast.Attribute("launch"));
        Assert.Equal("Buds & Co", binding.Element("text")!.Value);
        Assert.Equal("Battery", (string?)progress.Attribute("title"));
        Assert.Equal("{value}", (string?)progress.Attribute("value"));
        Assert.Equal("{percent}", (string?)progress.Attribute("valueStringOverride"));
        Assert.Equal("Please charge it.", (string?)progress.Attribute("status"));
        Assert.Equal("ms-appx:///Assets/icon.png", (string?)binding.Element("image")!.Attribute("src"));
    }
}
