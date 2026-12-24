namespace NokiaGadgets.Core;

public static class ChargerBlinkReconcileWritePolicy
{
    public static readonly TimeSpan IdleClearInterval = TimeSpan.FromSeconds(10);

    public static bool ShouldWriteClear(
        bool shouldRemainBlinking,
        bool latchActive,
        DateTime? lastIdleClearUtc,
        DateTime nowUtc)
    {
        if (shouldRemainBlinking)
        {
            return false;
        }

        if (latchActive)
        {
            return true;
        }

        if (lastIdleClearUtc == null)
        {
            return true;
        }

        return nowUtc - lastIdleClearUtc.Value >= IdleClearInterval;
    }

    public static bool ShouldWriteStart(bool shouldRemainBlinking, bool latchActive)
    {
        return shouldRemainBlinking && !latchActive;
    }
}
