using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class FindMapPinIcon
{
    public const string FolderUri = "ms-appx:///Assets/Devices/Find/";

    public static IReadOnlyList<string> PackagedFileNames { get; } = new[]
    {
        "Find_Guru.png",
        "Find_Amanda.png",
        "Find_Kuikka.png",
        "Find_Peltori.png",
        "Find_Angel.png",
        "Find_JPBPlayUp.png",
        "Find_JPBPowerUp.png",
        "Find_JBL.png",
        "Find_Myrsky.png",
        "Find_TreasureTag.png",
        "Find_TreasureTagMini.png",
        "Find_Valora.png",
        "Find_Lulu.png",
        "Find_Pisa.png",
        "Find_Munchkin.png",
        "Find_Murano.png",
        "Find_Iivana.png",
        "Find_Generic_AudioWithMic.png",
        "Find_Generic_AudioNoMic.png",
        "Find_Generic_Bluetooth.png"
    };

    public static string UriFor(string? iconKey, AccessoryKind kind)
    {
        var glyph = GlyphFor(iconKey);
        if (glyph != null)
        {
            return FolderUri + glyph + ".png";
        }

        return FolderUri + FallbackGlyph(kind) + ".png";
    }

    private static string? GlyphFor(string? iconKey)
    {
        return iconKey switch
        {
            "guru" => "Find_Guru",
            "md12" => "Find_Amanda",
            "kuikka" => "Find_Kuikka",
            "peltori" => "Find_Peltori",
            "angel" => "Find_Angel",
            "jbl-playup" => "Find_JPBPlayUp",
            "jbl-powerup" => "Find_JPBPowerUp",
            "jbl" => "Find_JBL",
            "myrsky" => "Find_Myrsky",
            "treasure-tag" => "Find_TreasureTag",
            "treasure-tag-mini" => "Find_TreasureTagMini",
            "valora" => "Find_Valora",
            "lulu" => "Find_Lulu",
            "pisa" => "Find_Pisa",
            "munchkin" => "Find_Munchkin",
            "murano" => "Find_Murano",
            "iivana" => "Find_Iivana",
            "generic-audio-bt-mic" => "Find_Generic_AudioWithMic",
            "generic-audio-mic" => "Find_Generic_AudioWithMic",
            "generic-audio-bt" => "Find_Generic_AudioNoMic",
            "generic-audio" => "Find_Generic_AudioNoMic",
            _ => null
        };
    }

    private static string FallbackGlyph(AccessoryKind kind)
    {
        var media = AccessoryMediaCatalog.For(kind);
        if (media.HasAudio && media.HasMicrophone)
        {
            return "Find_Generic_AudioWithMic";
        }

        if (media.HasAudio)
        {
            return "Find_Generic_AudioNoMic";
        }

        return "Find_Generic_Bluetooth";
    }
}
