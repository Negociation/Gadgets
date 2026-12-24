namespace NokiaGadgets.Core;

public interface IAccessorySnapshotStore
{
    AccessoryMonitorState Load();

    void Save(AccessoryMonitorState state);
}
