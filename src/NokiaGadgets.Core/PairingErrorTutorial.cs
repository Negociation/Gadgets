using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class PairingResetStep
{
    public PairingResetStep(string textKey, string? imageUri)
    {
        TextKey = textKey;
        ImageUri = imageUri;
    }

    public string TextKey { get; }

    public string? ImageUri { get; }
}

public sealed class PairingErrorTutorial
{
    private PairingErrorTutorial(
        AccessoryKind kind,
        string deviceName,
        string errorImageUri,
        string errorMessageKey,
        bool errorMessageHasName,
        string? secondaryMessageKey,
        string howToResetKey,
        bool howToResetHasName,
        string resetTitleKey,
        string? resetImageUri,
        IReadOnlyList<PairingResetStep> resetSteps)
    {
        Kind = kind;
        DeviceName = deviceName;
        ErrorImageUri = errorImageUri;
        ErrorMessageKey = errorMessageKey;
        ErrorMessageHasName = errorMessageHasName;
        SecondaryMessageKey = secondaryMessageKey;
        HowToResetKey = howToResetKey;
        HowToResetHasName = howToResetHasName;
        ResetTitleKey = resetTitleKey;
        ResetImageUri = resetImageUri;
        ResetSteps = resetSteps;
    }

    public AccessoryKind Kind { get; }

    public string DeviceName { get; }

    public string ErrorImageUri { get; }

    public string ErrorMessageKey { get; }

    public bool ErrorMessageHasName { get; }

    public string? SecondaryMessageKey { get; }

    public string HowToResetKey { get; }

    public bool HowToResetHasName { get; }

    public string ResetTitleKey { get; }

    public string? ResetImageUri { get; }

    public IReadOnlyList<PairingResetStep> ResetSteps { get; }

    public static bool UsesResetTutorial(AccessoryKind kind)
    {
        return kind == AccessoryKind.WirelessCharger
            || WatchesKeyMismatch(kind);
    }

    public static bool WatchesKeyMismatch(AccessoryKind kind)
    {
        return kind == AccessoryKind.TreasureTag
            || kind == AccessoryKind.TreasureTagMini
            || kind == AccessoryKind.Valora;
    }

    public static PairingErrorTutorial For(AccessoryKind kind, string? deviceName)
    {
        var name = string.IsNullOrWhiteSpace(deviceName) ? DefaultName(kind) : deviceName!.Trim();
        if (kind == AccessoryKind.WirelessCharger)
        {
            return new PairingErrorTutorial(
                kind,
                name,
                "ms-appx:///Assets/Oobe/Error_Tutorial_Myrsky_Intro.png",
                UiStringKeys.PairingErrorChargerSomeonePaired,
                false,
                null,
                UiStringKeys.PairingErrorChargerHowToReset,
                false,
                UiStringKeys.PairingErrorChargerResetTitle,
                "ms-appx:///Assets/Oobe/Error_Tutorial_Myrsky_Hold_Button.png",
                new[]
                {
                    new PairingResetStep(
                        UiStringKeys.PairingErrorChargerReset,
                        "ms-appx:///Assets/Oobe/Error_Tutorial_Myrsky_Hold_Button.png")
                });
        }

        if (!WatchesKeyMismatch(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "This accessory uses the generic pairing error.");
        }

        var mini = kind == AccessoryKind.TreasureTagMini;
        var intro = mini
            ? "ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Mini_Intro.png"
            : "ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Intro.png";
        var removeImage = mini
            ? "ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Mini_Remove_Battery.png"
            : "ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Remove_Battery.png";
        var secondImage = mini
            ? "ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Mini_Replace_Battery.png"
            : "ms-appx:///Assets/Oobe/Error_Tutorial_Treasure_Tag_Hold_Button.png";
        var secondText = mini
            ? UiStringKeys.PairingErrorTagReplaceBattery
            : UiStringKeys.PairingErrorTagHoldButton;

        return new PairingErrorTutorial(
            kind,
            name,
            intro,
            UiStringKeys.PairingErrorTagSomeonePaired,
            true,
            UiStringKeys.PairingErrorTagYouCanReset,
            UiStringKeys.PairingErrorTagHowToReset,
            true,
            UiStringKeys.PairingErrorTagHowToReset,
            secondImage,
            new[]
            {
                new PairingResetStep(UiStringKeys.PairingErrorTagRemoveBattery, removeImage),
                new PairingResetStep(secondText, secondImage),
                new PairingResetStep(UiStringKeys.PairingErrorTagTryAgain, null)
            });
    }

    private static string DefaultName(AccessoryKind kind)
    {
        switch (kind)
        {
            case AccessoryKind.WirelessCharger:
                return "Wireless Charger";
            case AccessoryKind.TreasureTagMini:
                return "Treasure Tag Mini";
            case AccessoryKind.Valora:
                return "Treasure Tag Plus";
            default:
                return "Treasure Tag";
        }
    }
}
