namespace NokiaGadgets.Core;

public static class FocusAssistPolicy
{
    public static bool ShouldSuppress(bool considerFocus, bool focusActive)
    {
        return considerFocus && focusActive;
    }
}
