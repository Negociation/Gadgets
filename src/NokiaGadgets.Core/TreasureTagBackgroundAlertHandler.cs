using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class TreasureTagBackgroundAlertHandler
{
    private readonly TreasureTagAlertCoordinator _alerts;
    private readonly string _folder;
    private readonly Func<bool> _isEnabled;
    private readonly Func<Task<IReadOnlyList<ConnectedDevice>>> _loadDevices;
    private readonly Action<string> _unregister;

    public TreasureTagBackgroundAlertHandler(
        TreasureTagAlertCoordinator alerts,
        string folder,
        Func<bool> isEnabled,
        Func<Task<IReadOnlyList<ConnectedDevice>>> loadDevices,
        Action<string> unregister)
    {
        _alerts = alerts ?? throw new ArgumentNullException(nameof(alerts));
        _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        _isEnabled = isEnabled ?? throw new ArgumentNullException(nameof(isEnabled));
        _loadDevices = loadDevices ?? throw new ArgumentNullException(nameof(loadDevices));
        _unregister = unregister ?? throw new ArgumentNullException(nameof(unregister));
    }

    public async Task HandleAsync(string taskName, byte[]? value)
    {
        var trigger = TreasureTagBackgroundTrigger.Parse(taskName);
        if (trigger == null)
        {
            return;
        }

        var devices = await _loadDevices().ConfigureAwait(false);
        var device = TreasureTagBackgroundPolicy.FindDevice(devices, trigger.Address);
        if (!_isEnabled()
            || device == null
            || !TreasureTagBackgroundPolicy.CanListen(_folder, device)
            || !TreasureTagBackgroundPolicy.TriggersFor(device).Any(current => current.TaskName == taskName))
        {
            _unregister(taskName);
            return;
        }

        if (value == null || value.Length == 0 || !TreasureTagAlertPolicy.IsPressed(value[0]))
        {
            return;
        }

        var connected = ConnectedDevice.Create(device.BluetoothAddress, device.Name, isConnected: true);
        if (trigger.Kind == TreasureTagAlertKind.Motion)
        {
            _alerts.HandleMotion(connected, value[0]);
        }
        else
        {
            _alerts.HandleKeyPress(connected, value[0]);
        }
    }
}
