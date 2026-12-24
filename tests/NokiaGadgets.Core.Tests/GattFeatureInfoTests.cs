using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class GattFeatureInfoTests
{
    [Fact]
    public void Feature_without_gatt_tooltip_says_there_is_no_gatt_command()
    {
        var tooltip = GattFeatureInfo.Tooltip(null, null);

        Assert.False(GattFeatureInfo.HasGatt(null, null));
        Assert.Equal("Sem comando GATT.", tooltip);
    }

    [Fact]
    public void Feature_with_gatt_tooltip_lists_service_and_characteristic()
    {
        var tooltip = GattFeatureInfo.Tooltip(NokiaUuids.MyrskyService, NokiaUuids.MyrskyLightIntensity);

        Assert.True(GattFeatureInfo.HasGatt(NokiaUuids.MyrskyService, NokiaUuids.MyrskyLightIntensity));
        Assert.Contains("GATT disponível.", tooltip);
        Assert.Contains("Serviço: 99003301-0000-1000-8000-0002EE000001", tooltip);
        Assert.Contains("Característica: 99003303-0000-1000-8000-0002EE000001", tooltip);
    }

    [Fact]
    public void Find_action_tooltip_includes_the_gatt_write_value()
    {
        var tooltip = GattFeatureInfo.Tooltip(NokiaUuids.ImmediateAlert, NokiaUuids.AlertLevel, 1);

        Assert.Contains("GATT disponível.", tooltip);
        Assert.Contains("Serviço: 00001802-0000-1000-8000-00805F9B34FB", tooltip);
        Assert.Contains("Característica: 00002A06-0000-1000-8000-00805F9B34FB", tooltip);
        Assert.Contains("Valor: 1", tooltip);
    }
}
