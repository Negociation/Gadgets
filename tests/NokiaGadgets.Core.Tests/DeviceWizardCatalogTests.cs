using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceWizardCatalogTests
{
    [Fact]
    public void Dt903_oobe_uses_the_three_nokia_gadgets_setup_steps()
    {
        var wizard = DeviceWizardCatalog.For(AccessoryKind.WirelessCharger, ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", true));

        Assert.Equal("Novo dispositivo encontrado", wizard.Title);
        Assert.Equal("Você tem um novo carregador. Vamos configurá-lo e aprender mais sobre ele agora mesmo.", wizard.Greeting);
        Assert.Equal("Carregador sem fio", wizard.DefaultName);
        Assert.Equal(3, wizard.Steps.Count);
        Assert.Equal("Comece nomeando seu sensor para identificá-lo com mais facilidade.", wizard.Steps[0].Tip);
        Assert.Equal("Dica: você pode configurar seu carregador para piscar quando a bateria do seu dispositivo estiver fraca.", wizard.Steps[1].Tip);
        Assert.Equal("Dica: personalize as configurações de notificação luminosa aqui no Gadgets.", wizard.Steps[2].Tip);
        Assert.Equal("Tutorial_Myrsky", wizard.Steps[0].ImageKey);
        Assert.Equal("Tutorial_Myrsky_Pulse", wizard.Steps[1].ImageKey);
        Assert.Equal("Tutorial_Myrsky_Configure", wizard.Steps[2].ImageKey);
    }

    [Fact]
    public void Dt903_wizard_uses_the_phone_accent_instead_of_lime()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.WirelessCharger,
            ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", true));

        Assert.Equal(DeviceWizardAccent.System, wizard.AccentHex);
        Assert.DoesNotContain("C8F542", wizard.AccentHex, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Wizard_starts_on_step_one_without_back_and_ends_with_concluido()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.WirelessCharger,
            ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", true));

        Assert.Equal(1, wizard.StepNumber);
        Assert.False(wizard.CanGoBack);
        Assert.Equal("Próximo", wizard.NextButtonTitle);

        wizard.GoNext();
        Assert.Equal(2, wizard.StepNumber);
        Assert.True(wizard.CanGoBack);
        Assert.Equal("Próximo", wizard.NextButtonTitle);

        wizard.GoNext();
        Assert.Equal(3, wizard.StepNumber);
        Assert.True(wizard.CanGoBack);
        Assert.Equal("Concluído", wizard.NextButtonTitle);
        Assert.False(wizard.IsCompleted);

        wizard.GoBack();
        Assert.Equal(2, wizard.StepNumber);

        wizard.GoNext();
        wizard.GoNext();
        Assert.True(wizard.IsCompleted);
    }

    [Fact]
    public void Bh121_wizard_keeps_only_the_name_step_from_the_legacy_nokia_ftu()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.Bh121,
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", true));

        Assert.IsType<Bh121WizardViewModel>(wizard);
        Assert.Single(wizard.Steps);
        Assert.True(wizard.Steps[0].ShowsNameEditor);
        Assert.Equal("Comece nomeando seu sensor para identificá-lo com mais facilidade.", wizard.Steps[0].Tip);
        Assert.Equal("FTU_Guru", wizard.Steps[0].ImageKey);
        Assert.Equal("Nokia BH-121", wizard.DefaultName);
        Assert.Equal("Concluído", wizard.NextButtonTitle);
        Assert.False(wizard.CanGoBack);

        wizard.GoNext();
        Assert.True(wizard.IsCompleted);
    }

    [Fact]
    public void Treasure_tag_wizard_keeps_the_nokia_name_icon_and_tip_steps()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.TreasureTag,
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", true));

        Assert.IsType<TreasureTagWizardViewModel>(wizard);
        Assert.Equal(4, wizard.Steps.Count);
        Assert.Equal("Você tem um novo Treasure Tag. Vamos configurá-lo e aprender mais sobre ele.", wizard.Greeting);
        Assert.Equal("Meu sensor Treasure Tag", wizard.DefaultName);
        Assert.Equal("Comece nomeando seu sensor para identificá-lo com mais facilidade.", wizard.Steps[0].Tip);
        Assert.Equal("Em seguida, escolha um ícone para representar o item ao qual seu sensor está fixado.", wizard.Steps[1].Tip);
        Assert.Equal("Você será notificado se esquecer seu sensor ou seu telefone.", wizard.Steps[2].Tip);
        Assert.Equal("Se você perder seu telefone, pressione o botão no sensor para ajudá-lo a encontrar.", wizard.Steps[3].Tip);
    }

    [Fact]
    public void W820bt_wizard_uses_the_standard_classic_name_step()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.W820Bt,
            ConnectedDevice.Create("60:F4:3A:B4:9A:6F", "EDIFIER W820BT", true));

        Assert.IsType<ClassicAccessoryWizardViewModel>(wizard);
        Assert.Single(wizard.Steps);
        Assert.True(wizard.Steps[0].ShowsNameEditor);
        Assert.Equal("FTU_W820BT", wizard.Steps[0].ImageKey);
        Assert.Equal("EDIFIER W820BT", wizard.DefaultName);
        Assert.Equal("Você emparelhou com um Edifier W820BT.", wizard.Greeting);
        Assert.Equal("Concluído", wizard.NextButtonTitle);
    }
}
