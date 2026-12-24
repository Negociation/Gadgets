using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class LastKnownLocationRecorder
{
    private readonly ILastKnownLocationStore _store;
    private readonly ILocationFixSource _fixes;
    private readonly IReverseGeocoder _geocoder;

    public LastKnownLocationRecorder(
        ILastKnownLocationStore store,
        ILocationFixSource fixes,
        IReverseGeocoder geocoder)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _fixes = fixes ?? throw new ArgumentNullException(nameof(fixes));
        _geocoder = geocoder ?? throw new ArgumentNullException(nameof(geocoder));
    }

    public async Task RecordAsync(IReadOnlyList<ConnectedDevice> devices, DateTime recordedAtUtc)
    {
        if (devices is null)
        {
            throw new ArgumentNullException(nameof(devices));
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        var fix = await _fixes.GetCurrentAsync().ConfigureAwait(false);
        if (fix is null)
        {
            return;
        }

        var placeName = await _geocoder.ResolvePlaceNameAsync(fix).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(placeName))
        {
            return;
        }

        foreach (var device in devices)
        {
            if (device is null)
            {
                continue;
            }

            var existing = await _store.LoadAsync(device.BluetoothAddress).ConfigureAwait(false);
            if (!device.IsConnected && existing != null)
            {
                continue;
            }

            await _store.SaveAsync(new LastKnownLocation(
                device.BluetoothAddress,
                fix.Latitude,
                fix.Longitude,
                placeName.Trim(),
                recordedAtUtc)).ConfigureAwait(false);
        }
    }
}
