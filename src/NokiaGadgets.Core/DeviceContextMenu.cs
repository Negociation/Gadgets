namespace NokiaGadgets.Core;

public sealed class DeviceContextMenuAction
{
    public DeviceContextMenuAction(string id, string glyph)
    {
        Id = id;
        Glyph = glyph;
    }

    public string Id { get; }

    public string Glyph { get; }
}

public sealed class DeviceContextMenu
{
    public const string ConnectId = "connect";
    public const string DisconnectId = "disconnect";
    public const string PinId = "pin";
    public const string UnpinId = "unpin";
    public const string WizardId = "wizard";
    public const string DetailsId = "details";
    public const string RemoveId = "remove";

    public const string ConnectGlyph = "\uE702";
    public const string DisconnectGlyph = "\uE8CD";
    public const string PinGlyph = "\uE718";
    public const string UnpinGlyph = "\uE77A";
    public const string WizardGlyph = "\uE713";
    public const string DetailsGlyph = "\uE946";
    public const string RemoveGlyph = "\uE74D";

    public DeviceContextMenu(string connectionActionTitle, DeviceUseAction connectionAction)
    {
        ConnectionActionTitle = connectionActionTitle;
        ConnectionAction = connectionAction;
    }

    public string ConnectionActionTitle { get; }

    public DeviceUseAction ConnectionAction { get; }

    public const string WizardTitle = "Wizard";

    public static DeviceContextMenu For(bool isConnected)
    {
        var use = DeviceUseSection.For(isConnected);
        return new DeviceContextMenu(use.ActionTitle, use.Action);
    }

    public static IReadOnlyList<DeviceContextMenuAction> ActionsFor(
        bool isConnected,
        bool showsConnection,
        bool showsWizard,
        bool isPinned)
    {
        var actions = new List<DeviceContextMenuAction>();
        if (showsConnection)
        {
            actions.Add(isConnected
                ? new DeviceContextMenuAction(DisconnectId, DisconnectGlyph)
                : new DeviceContextMenuAction(ConnectId, ConnectGlyph));
        }

        actions.Add(isPinned
            ? new DeviceContextMenuAction(UnpinId, UnpinGlyph)
            : new DeviceContextMenuAction(PinId, PinGlyph));

        if (showsWizard)
        {
            actions.Add(new DeviceContextMenuAction(WizardId, WizardGlyph));
        }

        actions.Add(new DeviceContextMenuAction(DetailsId, DetailsGlyph));
        actions.Add(new DeviceContextMenuAction(RemoveId, RemoveGlyph));
        return actions;
    }
}
