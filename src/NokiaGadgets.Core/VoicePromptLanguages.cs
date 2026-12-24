using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class VoicePromptLanguages
{
    public static IReadOnlyList<string> For(AccessoryKind kind)
    {
        if (kind is AccessoryKind.Bh121 or AccessoryKind.Bh907 or AccessoryKind.Bh222)
        {
            return new[] { DeviceChoiceIds.English, DeviceChoiceIds.Chinese };
        }

        return Array.Empty<string>();
    }
}
