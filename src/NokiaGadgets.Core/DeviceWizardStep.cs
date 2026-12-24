namespace NokiaGadgets.Core;

public sealed class DeviceWizardStep
{
    public DeviceWizardStep(
        string tip,
        string imageKey,
        bool showsNameEditor,
        bool showsIconPicker = false,
        TreasureTagWizardAnimation animation = TreasureTagWizardAnimation.None)
    {
        Tip = tip;
        ImageKey = imageKey;
        ShowsNameEditor = showsNameEditor;
        ShowsIconPicker = showsIconPicker;
        Animation = animation;
    }

    public string Tip { get; }

    public string ImageKey { get; }

    public bool ShowsNameEditor { get; }

    public bool ShowsIconPicker { get; }

    public TreasureTagWizardAnimation Animation { get; }
}
