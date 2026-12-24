namespace NokiaGadgets.Core;

public enum TreasureTagAlertSound
{
    FindPhone,
    LostTag
}

public static class TreasureTagAlertSoundCatalog
{
    public const string FindPhoneFileName = "Precious Phone.wav";

    public const string LostTagFileName = "ringback.wav";

    public const string FindPhoneUri = "ms-appx:///Assets/TreasureTag/Alerts/Precious%20Phone.wav";

    public const string LostTagUri = "ms-appx:///Assets/TreasureTag/Alerts/ringback.wav";

    public static string UriFor(TreasureTagAlertSound sound)
    {
        return sound == TreasureTagAlertSound.LostTag ? LostTagUri : FindPhoneUri;
    }
}
