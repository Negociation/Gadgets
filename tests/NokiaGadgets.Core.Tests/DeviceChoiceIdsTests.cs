using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceChoiceIdsTests
{
    [Fact]
    public void Legacy_portuguese_notification_choices_migrate_to_stable_ids()
    {
        Assert.Equal(DeviceChoiceIds.None, DeviceChoiceIds.Migrate("Nenhuma Ação"));
        Assert.Equal(DeviceChoiceIds.Show, DeviceChoiceIds.Migrate("Mostrar Notificação"));
    }

    [Fact]
    public void Stable_ids_stay_unchanged_when_migrated()
    {
        Assert.Equal(DeviceChoiceIds.Show, DeviceChoiceIds.Migrate(DeviceChoiceIds.Show));
        Assert.Equal(DeviceChoiceIds.Off, DeviceChoiceIds.Migrate(DeviceChoiceIds.Off));
    }

    [Fact]
    public void Legacy_customize_labels_migrate_to_stable_ids()
    {
        Assert.Equal(DeviceChoiceIds.Off, DeviceChoiceIds.Migrate("Desligado"));
        Assert.Equal(DeviceChoiceIds.Low, DeviceChoiceIds.Migrate("Baixo"));
        Assert.Equal(DeviceChoiceIds.Medium, DeviceChoiceIds.Migrate("Médio"));
        Assert.Equal(DeviceChoiceIds.High, DeviceChoiceIds.Migrate("Alto"));
        Assert.Equal(DeviceChoiceIds.English, DeviceChoiceIds.Migrate("Inglês"));
        Assert.Equal(DeviceChoiceIds.Chinese, DeviceChoiceIds.Migrate("Chinês"));
        Assert.Equal(DeviceChoiceIds.Call, DeviceChoiceIds.Migrate("Chamar"));
        Assert.Equal(DeviceChoiceIds.Keys, DeviceChoiceIds.Migrate("Chaves"));
        Assert.Equal(DeviceChoiceIds.Default, DeviceChoiceIds.Migrate("Padrão"));
    }

    [Fact]
    public void Show_notification_is_recognized_from_the_id_or_the_legacy_label()
    {
        Assert.True(DeviceChoiceIds.IsShow(DeviceChoiceIds.Show));
        Assert.True(DeviceChoiceIds.IsShow("Mostrar Notificação"));
        Assert.False(DeviceChoiceIds.IsShow(DeviceChoiceIds.None));
        Assert.False(DeviceChoiceIds.IsShow("Nenhuma Ação"));
    }
}
