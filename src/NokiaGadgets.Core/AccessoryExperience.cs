namespace NokiaGadgets.Core;

public sealed class AccessoryExperience
{
    public AccessoryExperience(
        IReadOnlyList<AccessoryPivot> pivots,
        IReadOnlyList<AccessoryAction> useActions,
        IReadOnlyList<AccessoryAction> findActions,
        IReadOnlyList<CustomizeOption> customizeOptions)
    {
        Pivots = pivots;
        UseActions = useActions;
        FindActions = findActions;
        CustomizeOptions = customizeOptions;
    }

    public IReadOnlyList<AccessoryPivot> Pivots { get; }

    public IReadOnlyList<AccessoryAction> UseActions { get; }

    public IReadOnlyList<AccessoryAction> FindActions { get; }

    public IReadOnlyList<CustomizeOption> CustomizeOptions { get; }
}
