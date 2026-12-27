using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Networking.Proximity;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class NfcAccessoryService : INfcAccessoryService
    {
        private readonly DeviceCatalogService _catalog;
        private ProximityDevice? _proximity;
        private long _subscriptionId;
        private bool _initialized;

        public NfcAccessoryService(DeviceCatalogService catalog)
        {
            _catalog = catalog;
        }

        public async Task InitializeAsync()
        {
            if (_initialized)
            {
                return;
            }

            await EnsureFakeDt910Async().ConfigureAwait(true);
            StartProximity();
            _initialized = true;
        }

        public async Task<string?> IngestUriAsync(string uri)
        {
            var tag = NokiaNfcUriParser.Parse(uri);
            if (tag == null)
            {
                return null;
            }

            await _catalog.SaveNfcTagAsync(tag).ConfigureAwait(true);
            return tag.DeviceId;
        }

        private async Task EnsureFakeDt910Async()
        {
            var address = NokiaNfcUriParser.DeviceIdFor(NokiaNfcUriParser.FakeDt910Serial);
            var existing = await _catalog.FindAsync(address).ConfigureAwait(true);
            if (existing != null || await _catalog.IsHiddenAsync(address).ConfigureAwait(true))
            {
                return;
            }

            await IngestUriAsync(NokiaNfcUriParser.FakeDt910Uri).ConfigureAwait(true);
        }

        private void StartProximity()
        {
            try
            {
                _proximity = ProximityDevice.GetDefault();
                if (_proximity == null)
                {
                    return;
                }

                _subscriptionId = _proximity.SubscribeForMessage("NDEF", OnNdefMessage);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("NfcAccessoryService.StartProximity", exception);
                _proximity = null;
            }
        }

        private async void OnNdefMessage(ProximityDevice sender, ProximityMessage message)
        {
            try
            {
                var uri = ReadUri(message);
                if (string.IsNullOrWhiteSpace(uri))
                {
                    return;
                }

                var deviceId = await IngestUriAsync(uri).ConfigureAwait(true);
                if (deviceId == null)
                {
                    return;
                }

                App.PendingLaunchArguments = "device=" + deviceId;
                var frame = Windows.UI.Xaml.Window.Current?.Content as Windows.UI.Xaml.Controls.Frame;
                if (frame != null)
                {
                    App.EnsureRoot(frame, App.PendingLaunchArguments);
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("NfcAccessoryService.OnNdefMessage", exception);
            }
        }

        private static string? ReadUri(ProximityMessage message)
        {
            if (message == null || message.Data == null)
            {
                return null;
            }

            var bytes = message.Data.ToArray();
            var text = System.Text.Encoding.UTF8.GetString(bytes, 0, bytes.Length);
            var start = text.IndexOf("nokia-access", StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                start = text.IndexOf("nokia-acessor", StringComparison.OrdinalIgnoreCase);
            }

            return start < 0 ? text : text.Substring(start).Trim('\0', ' ', '\r', '\n');
        }
    }
}
