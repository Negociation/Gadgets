using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class PairingErrorTutorialTests
{
    [Theory]
    [InlineData(AccessoryKind.WirelessCharger)]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.TreasureTagMini)]
    [InlineData(AccessoryKind.Valora)]
    public void Tag_and_charger_pairing_failures_open_the_reset_tutorial(AccessoryKind kind)
    {
        Assert.True(PairingErrorTutorial.UsesResetTutorial(kind));
    }

    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.W820Bt)]
    [InlineData(AccessoryKind.Unknown)]
    [InlineData(AccessoryKind.Dt910)]
    public void Other_accessories_keep_the_generic_pairing_error(AccessoryKind kind)
    {
        Assert.False(PairingErrorTutorial.UsesResetTutorial(kind));
    }

    [Fact]
    public void Charger_error_uses_the_myrsky_intro_art_and_reset_hold_art()
    {
        var tutorial = PairingErrorTutorial.For(AccessoryKind.WirelessCharger, "Carregador sem fio");

        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Myrsky_Intro.png", tutorial.ErrorImageUri);
        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Myrsky_Hold_Button.png", tutorial.ResetImageUri);
        Assert.Equal(UiStringKeys.PairingErrorChargerSomeonePaired, tutorial.ErrorMessageKey);
        Assert.False(tutorial.ErrorMessageHasName);
        Assert.Equal(UiStringKeys.PairingErrorChargerReset, tutorial.ResetSteps[0].TextKey);
        Assert.Single(tutorial.ResetSteps);
    }

    [Fact]
    public void Treasure_tag_error_uses_the_tag_intro_and_battery_reset_steps()
    {
        var tutorial = PairingErrorTutorial.For(AccessoryKind.TreasureTag, "Treasure Tag");

        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Intro.png", tutorial.ErrorImageUri);
        Assert.Equal(UiStringKeys.PairingErrorTagSomeonePaired, tutorial.ErrorMessageKey);
        Assert.True(tutorial.ErrorMessageHasName);
        Assert.Equal("Treasure Tag", tutorial.DeviceName);
        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Remove_Battery.png", tutorial.ResetSteps[0].ImageUri);
        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Hold_Button.png", tutorial.ResetSteps[1].ImageUri);
        Assert.Equal(UiStringKeys.PairingErrorTagHoldButton, tutorial.ResetSteps[1].TextKey);
    }

    [Fact]
    public void Treasure_tag_mini_uses_the_mini_art_and_replace_battery_step()
    {
        var tutorial = PairingErrorTutorial.For(AccessoryKind.TreasureTagMini, "Treasure Tag Mini");

        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Mini_Intro.png", tutorial.ErrorImageUri);
        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Mini_Remove_Battery.png", tutorial.ResetSteps[0].ImageUri);
        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Mini_Replace_Battery.png", tutorial.ResetSteps[1].ImageUri);
        Assert.Equal(UiStringKeys.PairingErrorTagReplaceBattery, tutorial.ResetSteps[1].TextKey);
    }

    [Fact]
    public void Valora_reuses_the_treasure_tag_tutorial()
    {
        var tutorial = PairingErrorTutorial.For(AccessoryKind.Valora, "Treasure Tag Plus");

        Assert.Equal("ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Intro.png", tutorial.ErrorImageUri);
        Assert.Equal(UiStringKeys.PairingErrorTagHoldButton, tutorial.ResetSteps[1].TextKey);
    }
}
