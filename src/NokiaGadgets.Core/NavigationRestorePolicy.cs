namespace NokiaGadgets.Core;

public static class NavigationRestorePolicy
{
    public const int NotRunning = 0;
    public const int Running = 1;
    public const int Suspended = 2;
    public const int Terminated = 3;
    public const int ClosedByUser = 4;

    public static bool ShouldRestore(int previousExecutionState)
    {
        return previousExecutionState == Terminated;
    }

    public static bool ShouldClear(int previousExecutionState)
    {
        return previousExecutionState == NotRunning
            || previousExecutionState == ClosedByUser;
    }
}
