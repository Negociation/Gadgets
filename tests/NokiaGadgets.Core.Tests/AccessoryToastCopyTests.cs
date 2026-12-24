using System.Xml.Linq;
using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryToastCopyTests
{
    [Fact]
    public void Connect_disconnect_and_battery_bodies_map_to_resource_keys()
    {
        Assert.Equal(UiStringKeys.ToastConnected, AccessoryToastCopy.KeyFor("DT-903", "DT-903 conectado."));
        Assert.Equal(UiStringKeys.ToastDisconnected, AccessoryToastCopy.KeyFor("DT-903", "DT-903 desconectado."));
        Assert.Equal(UiStringKeys.ToastBatteryLow, AccessoryToastCopy.KeyFor("BH-121", "A bateria de BH-121 está fraca (15%). Coloque para carregar."));
    }

    [Fact]
    public void Low_battery_body_carries_the_level_into_the_localized_arguments()
    {
        var body = AccessoryToastCopy.LowBatteryBody("BH-121", 15);

        Assert.Equal("A bateria de BH-121 está fraca (15%). Coloque para carregar.", body);
        Assert.Equal(new object[] { "BH-121", "15" }, AccessoryToastCopy.ArgumentsFor("BH-121", body));
        Assert.Equal(new object[] { "BH-121" }, AccessoryToastCopy.ArgumentsFor("BH-121", "BH-121 conectado."));
    }

    [Fact]
    public void Every_language_shows_the_level_in_the_low_battery_toast()
    {
        var files = Directory.GetFiles(FindStringsRoot(), "Resources.resw", SearchOption.AllDirectories);

        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var text = XDocument.Load(file).Root!
                .Elements("data")
                .Single(data => (string?)data.Attribute("name") == UiStringKeys.ToastBatteryLow)
                .Element("value")!
                .Value;
            var formatted = string.Format(text, "BH-121", "15");

            Assert.Contains("BH-121", formatted);
            Assert.Contains("15%", formatted.Replace(" %", "%"));
        }
    }

    private static string FindStringsRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp", "Strings");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("UWP Strings folder not found.");
    }

    [Fact]
    public void Treasure_tag_alert_bodies_map_to_resource_keys()
    {
        Assert.Equal(UiStringKeys.ToastTagRinging, AccessoryToastCopy.KeyFor("Treasure Tag", "Tocando de Treasure Tag."));
        Assert.Equal(UiStringKeys.ToastLeftBehind, AccessoryToastCopy.KeyFor("Treasure Tag", "Você esqueceu Treasure Tag?"));
        Assert.Equal(UiStringKeys.ToastMotionAlert, AccessoryToastCopy.KeyFor("Valora", "Valora foi movido. Verifique-o agora."));
    }
}
