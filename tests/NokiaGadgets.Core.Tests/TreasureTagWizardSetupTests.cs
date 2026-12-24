using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagWizardSetupTests
{
    [Fact]
    public void Treasure_tag_and_mini_wizards_use_the_orange_tutorial_background()
    {
        var tag = DeviceWizardCatalog.For(
            AccessoryKind.TreasureTag,
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", true));
        var mini = DeviceWizardCatalog.For(
            AccessoryKind.TreasureTagMini,
            ConnectedDevice.Create("AA:AA:AA:AA:AA:02", "Nokia Treasure Tag Mini", true));

        Assert.Equal("#ED6950", tag.AccentHex);
        Assert.Equal("#ED6950", mini.AccentHex);
        Assert.Equal("Tutorial_TreasureTag_Medium", tag.Steps[0].ImageKey);
        Assert.Equal("Tutorial_TreasureTagMini_Medium", mini.Steps[0].ImageKey);
    }

    [Fact]
    public void Second_treasure_tag_step_is_the_reminder_icon_picker()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.TreasureTag,
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", true));

        Assert.False(wizard.Steps[0].ShowsIconPicker);
        Assert.True(wizard.Steps[1].ShowsIconPicker);
        Assert.False(wizard.Steps[1].ShowsNameEditor);
        Assert.Equal("Em seguida, escolha um ícone para representar o item ao qual seu sensor está fixado.", wizard.Steps[1].Tip);
        Assert.True(TreasureTagWizardStepChrome.ShowsCompactTutorialImage(wizard.Steps[1].ShowsIconPicker));
        Assert.Equal(192, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxWidth(AccessoryKind.TreasureTag));
        Assert.Equal(193, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxHeight(AccessoryKind.TreasureTag));
        Assert.Equal("Transparent", TreasureTagWizardStepChrome.CompactIconPickerBackground(wizard.Steps[1].ShowsIconPicker));
        Assert.True(TreasureTagWizardStepChrome.ShowsCompactIconPicker(wizard.Steps[1].ShowsIconPicker, isBusy: false));
        Assert.False(TreasureTagWizardStepChrome.ShowsCompactIconPicker(wizard.Steps[1].ShowsIconPicker, isBusy: true));
    }

    [Fact]
    public void Compact_name_step_keeps_the_native_tutorial_image_and_does_not_paint_the_icon_picker()
    {
        Assert.True(TreasureTagWizardStepChrome.ShowsCompactTutorialImage(false));
        Assert.Equal(192, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxWidth(AccessoryKind.TreasureTag));
        Assert.Equal(193, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxHeight(AccessoryKind.TreasureTag));
        Assert.Equal(149, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxWidth(AccessoryKind.TreasureTagMini));
        Assert.Equal(149, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxHeight(AccessoryKind.TreasureTagMini));
        Assert.Equal(360, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxWidth(AccessoryKind.Bh121));
        Assert.Equal(360, TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxHeight(AccessoryKind.Bh121));
        Assert.Equal("#33FFFFFF", TreasureTagWizardStepChrome.CompactIconPickerBackground(false));
        Assert.False(TreasureTagWizardStepChrome.ShowsCompactIconPicker(showsIconPicker: false, isBusy: false));
    }

    [Fact]
    public void Leaving_the_compact_icon_step_hides_the_picker_in_both_directions()
    {
        var wizard = DeviceWizardCatalog.For(
            AccessoryKind.TreasureTag,
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", true));

        wizard.GoNext();
        Assert.True(wizard.CurrentStep.ShowsIconPicker);

        wizard.GoBack();
        Assert.False(TreasureTagWizardStepChrome.ShowsCompactIconPicker(wizard.CurrentStep.ShowsIconPicker, isBusy: false));

        wizard.GoNext();
        wizard.GoNext();
        Assert.False(wizard.CurrentStep.ShowsIconPicker);
        Assert.False(TreasureTagWizardStepChrome.ShowsCompactIconPicker(wizard.CurrentStep.ShowsIconPicker, isBusy: false));
    }

    [Fact]
    public void Reminder_icon_catalog_lists_device_hub_icons_plus_custom_upload()
    {
        var kinds = TreasureTagReminderIconCatalog.PickerKinds;

        Assert.Equal(
            new[]
            {
                TreasureTagReminderIconKind.Default,
                TreasureTagReminderIconKind.Keys,
                TreasureTagReminderIconKind.Wallet,
                TreasureTagReminderIconKind.Bag,
                TreasureTagReminderIconKind.Backpack,
                TreasureTagReminderIconKind.Suitcase,
                TreasureTagReminderIconKind.Umbrella,
                TreasureTagReminderIconKind.Star,
                TreasureTagReminderIconKind.Heart,
                TreasureTagReminderIconKind.Toy,
                TreasureTagReminderIconKind.Car,
                TreasureTagReminderIconKind.Bicycle,
                TreasureTagReminderIconKind.Custom
            },
            kinds);
        Assert.Equal("Ic_UseFindConfigure_TreasureTag_Keys", TreasureTagReminderIconCatalog.PickerAssetName(TreasureTagReminderIconKind.Keys));
        Assert.Equal("Ic_TreasureTag_Keys", TreasureTagReminderIconCatalog.ListAssetName(TreasureTagReminderIconKind.Keys));
        Assert.True(TreasureTagReminderIconCatalog.AllowsUpload(TreasureTagReminderIconKind.Custom));
        Assert.False(TreasureTagReminderIconCatalog.AllowsUpload(TreasureTagReminderIconKind.Default));
    }

    [Fact]
    public void Reminder_icon_picker_keeps_four_square_choice_buttons()
    {
        Assert.Equal(4, TreasureTagIconPickerLayout.Columns);
        Assert.Equal(150, TreasureTagIconPickerLayout.MaxButtonSide);
        Assert.Equal(72, TreasureTagIconPickerLayout.ButtonSide(320));
        Assert.Equal(112, TreasureTagIconPickerLayout.ButtonSide(480));
        Assert.Equal(92, TreasureTagIconPickerLayout.ButtonSide(480, 400, 13));
        Assert.Equal(150, TreasureTagIconPickerLayout.ButtonSide(800, 800, 13));
    }

    [Fact]
    public void Selected_reminder_icon_is_white_and_the_others_are_semi_transparent()
    {
        Assert.Equal(1, TreasureTagIconPickerVisual.Opacity(true));
        Assert.Equal(0.4, TreasureTagIconPickerVisual.Opacity(false));
        Assert.Equal("Ic_TreasureTag_Keys", TreasureTagIconPickerVisual.AssetName(TreasureTagReminderIconKind.Keys));
        Assert.Equal("Ic_TreasureTag_Default", TreasureTagIconPickerVisual.AssetName(TreasureTagReminderIconKind.Default));
    }

    [Fact]
    public void Custom_plus_stays_selected_only_when_an_image_was_chosen()
    {
        var choice = new TreasureTagReminderChoice();
        choice.Select(TreasureTagReminderIconKind.Keys);

        choice.BeginCustomPick();
        Assert.Equal(TreasureTagReminderIconKind.Custom, choice.Kind);

        choice.CancelCustomPick();
        Assert.Equal(TreasureTagReminderIconKind.Keys, choice.Kind);
        Assert.Null(choice.CustomImageBytes);

        choice.BeginCustomPick();
        choice.Select(TreasureTagReminderIconKind.Custom, new byte[] { 1, 2, 3 });
        Assert.Equal(TreasureTagReminderIconKind.Custom, choice.Kind);
        Assert.Equal(new byte[] { 1, 2, 3 }, choice.CustomImageBytes);

        choice.BeginCustomPick();
        choice.CancelCustomPick();
        Assert.Equal(TreasureTagReminderIconKind.Custom, choice.Kind);
        Assert.Equal(new byte[] { 1, 2, 3 }, choice.CustomImageBytes);
    }
}
