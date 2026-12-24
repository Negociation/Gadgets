using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceTileNamingTests
{
    [Fact]
    public void Wizard_name_is_primary_and_hardware_name_stays_available_for_the_subtle_line()
    {
        var device = ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", isConnected: false);

        var names = DeviceTileNaming.Resolve(device, "Carregador sem fio");

        Assert.Equal("Carregador sem fio", names.DisplayName);
        Assert.Equal("Nokia DT-903", names.HardwareName);
        Assert.Equal("Nokia DT-903 • Desconectado", names.HardwareStatusText);
    }

    [Fact]
    public void Missing_custom_name_falls_back_to_the_wizard_default()
    {
        var device = ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", isConnected: true, batteryPercent: 80);

        var names = DeviceTileNaming.Resolve(device, customName: null);

        Assert.Equal("Carregador sem fio", names.DisplayName);
        Assert.Equal("Nokia DT-903 • 80%", names.HardwareStatusText);
    }

    [Fact]
    public void Connected_status_without_battery_keeps_a_bullet_after_the_hardware_name()
    {
        var device = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true);

        var names = DeviceTileNaming.Resolve(device, customName: null);

        Assert.Equal("Nokia BH-121 • Conectado", names.HardwareStatusText);
    }
}
