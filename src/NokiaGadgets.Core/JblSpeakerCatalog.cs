using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class JblSpeakerCatalog
{
    public static bool IsJblControl(AccessoryKind kind)
    {
        return kind is AccessoryKind.JblPortable or AccessoryKind.JblPartyBox or AccessoryKind.JblHeadphones;
    }

    public static bool HasEqualizer(AccessoryKind kind, string? deviceName)
    {
        return FamilyFor(kind, deviceName) != JblEqFamily.None;
    }

    public static JblEqFamily FamilyFor(AccessoryKind kind, string? deviceName)
    {
        if (kind == AccessoryKind.JblPartyBox)
        {
            return JblEqFamily.PartyBoxSimple;
        }

        if (kind != AccessoryKind.JblPortable)
        {
            return JblEqFamily.None;
        }

        var name = deviceName ?? string.Empty;
        if (Contains(name, "Charge 6") || Contains(name, "Flip 7"))
        {
            return JblEqFamily.LegacyParametric;
        }

        if (Contains(name, "Xtreme 4") || Contains(name, "Go 4") || Contains(name, "Clip 5") || Contains(name, "Tuner 3"))
        {
            return JblEqFamily.LegacyLevels;
        }

        if (Contains(name, "Boombox 4") || Contains(name, "Xtreme 5"))
        {
            return JblEqFamily.Protocol4Parametric;
        }

        if (Contains(name, "Go 5") || Contains(name, "Grip") || Contains(name, "Essential 3"))
        {
            return JblEqFamily.Protocol4Quantized;
        }

        if (Contains(name, "Charge 5")
            || Contains(name, "Flip 6")
            || Contains(name, "Pulse 5")
            || Contains(name, "Xtreme 3")
            || Contains(name, "Boombox 2")
            || Contains(name, "Boombox 3"))
        {
            return JblEqFamily.LegacySimple;
        }

        return JblEqFamily.None;
    }

    public static int BandCount(JblEqFamily family)
    {
        return family switch
        {
            JblEqFamily.LegacySimple or JblEqFamily.PartyBoxSimple => 3,
            JblEqFamily.LegacyLevels => 5,
            JblEqFamily.LegacyParametric or JblEqFamily.Protocol4Parametric or JblEqFamily.Protocol4Quantized => 7,
            _ => 0
        };
    }

    public static float MinimumGain(JblEqFamily family, int bandIndex)
    {
        if (family == JblEqFamily.PartyBoxSimple)
        {
            return -2;
        }

        if (family is JblEqFamily.LegacyParametric or JblEqFamily.Protocol4Parametric or JblEqFamily.Protocol4Quantized)
        {
            return bandIndex == 0 ? -9 : -6;
        }

        return -6;
    }

    public static float MaximumGain(JblEqFamily family)
    {
        return family == JblEqFamily.PartyBoxSimple ? 2 : 6;
    }

    public static string BandLabel(JblEqFamily family, int bandIndex)
    {
        if (family is JblEqFamily.LegacySimple or JblEqFamily.PartyBoxSimple)
        {
            return bandIndex switch
            {
                0 => "Bass",
                1 => "Mid",
                _ => "Treble"
            };
        }

        if (family == JblEqFamily.LegacyLevels)
        {
            return new[] { "100", "1k", "2k", "7k", "10k" }[JblMath.Clamp(bandIndex, 0, 4)];
        }

        return new[] { "125", "250", "500", "1k", "2k", "4k", "8k" }[JblMath.Clamp(bandIndex, 0, 6)];
    }

    public static float[] DefaultGains(JblEqFamily family)
    {
        return new float[BandCount(family)];
    }

    public static string Serialize(float[] gains)
    {
        return string.Join(",", gains.Select(gain => gain.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    public static float[] Deserialize(JblEqFamily family, string? stored)
    {
        var defaults = DefaultGains(family);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return defaults;
        }

        var parts = stored.Split(',');
        for (var index = 0; index < defaults.Length && index < parts.Length; index++)
        {
            if (float.TryParse(parts[index], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gain))
            {
                defaults[index] = JblMath.Clamp(gain, MinimumGain(family, index), MaximumGain(family));
            }
        }

        return defaults;
    }

    public static bool LooksLikePartyBox(string name)
    {
        return JblPartyBoxCatalog.Matches(name)
            || Contains(name, "PartyBox")
            || Contains(name, "Party Box")
            || Contains(name, "On-The-Go")
            || Contains(name, "On The Go")
            || Contains(name, "Encore")
            || Contains(name, "Stage 320")
            || Contains(name, "Club 120");
    }

    public static bool LooksLikePortable(string name)
    {
        return JblPortableCatalog.Matches(name)
            || Contains(name, "Charge")
            || Contains(name, "Flip")
            || Contains(name, "Xtreme")
            || Contains(name, "Boombox")
            || Contains(name, "Pulse")
            || Contains(name, "Clip")
            || Contains(name, "Grip")
            || Contains(name, "Tuner")
            || Contains(name, "Go 3")
            || Contains(name, "Go 4")
            || Contains(name, "Go 5")
            || Contains(name, "JBL Go");
    }

    public static bool LooksLikeHeadphones(string name)
    {
        return JblHeadphoneCatalog.Matches(name)
            || Contains(name, "Tune")
            || Contains(name, "Live")
            || Contains(name, "Tour")
            || Contains(name, "Wave")
            || Contains(name, "Vibe")
            || Contains(name, "Endurance")
            || Contains(name, "Quantum")
            || Contains(name, "Junior")
            || Contains(name, "Reflect")
            || Contains(name, "Club")
            || Contains(name, "Soundgear")
            || Contains(name, "Everest")
            || Contains(name, "Sense");
    }

    private static bool Contains(string name, string token)
    {
        return name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
