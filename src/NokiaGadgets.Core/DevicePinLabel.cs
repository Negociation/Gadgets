namespace NokiaGadgets.Core;

public static class DevicePinLabel
{
    public static string For(bool isPinned)
    {
        return isPinned ? "Fixado" : "Desafixado";
    }
}
