namespace NokiaGadgets.Core;

public static class PairFreeBrandCatalog
{
    private static readonly (string Token, string IconKey)[] Brands =
    {
        ("HONOR Earbuds", "honor"),
        ("HONOR FlyPods", "honor"),
        ("HONOR Magic", "honor"),
        ("CMF Buds", "cmf"),
        ("CMF Headphone", "cmf"),
        ("CMF Neckband", "cmf"),
        ("CMF Clip", "cmf"),
        ("Beats ", "beats"),
        ("Powerbeats", "beats"),
        ("AirPods", "apple"),
        ("Galaxy Buds", "samsung"),
        ("Galaxy H1", "samsung"),
        ("Galaxy T1", "samsung"),
        ("Pixel Buds", "google"),
        ("Redmi Buds", "redmi"),
        ("REDMI Headphones", "redmi"),
        ("POCO Buds", "poco"),
        ("POCO Pods", "poco"),
        ("Xiaomi Buds", "xiaomi"),
        ("Xiaomi OpenWear", "xiaomi"),
        ("Xiaomi Clip", "xiaomi"),
        ("realme Buds", "realme"),
        ("realme TechLife", "realme"),
        ("OPPO Enco", "oppo"),
        ("OnePlus Buds", "oneplus"),
        ("Nothing Ear", "nothing"),
        ("Nothing Headphone", "nothing"),
        ("Melomania", "cambridge"),
        ("Cambridge Audio", "cambridge"),
        ("Yandex", "yandex"),
        ("KZ AZ", "kz"),
        ("KZ Carol", "kz"),
        ("SOUNDPEATS", "soundpeats"),
        ("TRUEFREE", "soundpeats"),
        ("Soundcore", "soundcore"),
        ("WH-1000", "sony"),
        ("WH-CH", "sony"),
        ("WF-1000", "sony"),
        ("WF-C", "sony"),
        ("LinkBuds", "sony"),
        ("ULT WEAR", "sony"),
        ("Bose QC", "bose"),
        ("QuietComfort", "bose"),
        ("Bose NC", "bose"),
        ("QCY", "qcy"),
        ("1MORE", "1more"),
        ("EarFun", "earfun"),
        ("Sennheiser", "sennheiser"),
        ("Momentum", "sennheiser"),
        ("Jabra", "jabra"),
        ("Skullcandy", "skullcandy"),
        ("HUAWEI FreeBuds", "huawei"),
        ("FreeBuds", "huawei"),
        ("FreeClip", "huawei"),
        ("FreeLace", "huawei"),
        ("Eyewear", "huawei"),
        ("Baseus", "baseus"),
        ("Dell Audio", "dell"),
        ("Fairbuds", "fairphone"),
        ("Moondrop", "moondrop"),
        ("MOONDROP", "moondrop"),
        ("Beyerdynamic", "beyerdynamic"),
        ("Teufel", "teufel"),
        ("moto buds", "motorola"),
        ("TOZO", "tozo")
    };

    public static bool Matches(string? deviceName)
    {
        return IconKeyFor(deviceName) is not null;
    }

    public static string? IconKeyFor(string? deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
        {
            return null;
        }

        foreach (var (token, iconKey) in Brands)
        {
            if (deviceName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return iconKey;
            }
        }

        return null;
    }
}
