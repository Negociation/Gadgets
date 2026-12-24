using System;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Devices.Radios;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtBluetoothRadioMonitor : IBluetoothRadioState
    {
        private static readonly Lazy<WinRtBluetoothRadioMonitor> SharedMonitor =
            new Lazy<WinRtBluetoothRadioMonitor>(() => new WinRtBluetoothRadioMonitor());

        private Radio? _radio;
        private bool _started;
        private Task _ready = Task.CompletedTask;

        public static WinRtBluetoothRadioMonitor Shared => SharedMonitor.Value;

        public event EventHandler? Changed;

        public bool IsOn { get; private set; } = true;

        public void Start()
        {
            if (_started)
            {
                return;
            }

            _started = true;
            _ready = RefreshAsync();
        }

        public Task EnsureReadyAsync()
        {
            Start();
            return _ready;
        }

        public async Task RefreshNowAsync()
        {
            await EnsureReadyAsync().ConfigureAwait(true);
            await RefreshAsync().ConfigureAwait(true);
        }

        public async Task<bool> TryTurnOnAsync()
        {
            try
            {
                await EnsureReadyAsync().ConfigureAwait(true);
                await RefreshAsync().ConfigureAwait(true);
                if (IsOn)
                {
                    return true;
                }

                var access = await Radio.RequestAccessAsync();
                if (access != RadioAccessStatus.Allowed || _radio == null)
                {
                    return false;
                }

                var result = await _radio.SetStateAsync(RadioState.On);
                if (result != RadioAccessStatus.Allowed)
                {
                    return false;
                }

                var deadline = DateTime.UtcNow.AddSeconds(3);
                while (DateTime.UtcNow < deadline)
                {
                    await RefreshAsync().ConfigureAwait(true);
                    if (IsOn)
                    {
                        return true;
                    }

                    await Task.Delay(200).ConfigureAwait(true);
                }

                return IsOn;
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothRadioMonitor.TryTurnOn", exception);
                return false;
            }
        }

        private async Task RefreshAsync()
        {
            try
            {
                var radios = await Radio.GetRadiosAsync();
                var bluetooth = radios.FirstOrDefault(radio => radio.Kind == RadioKind.Bluetooth);
                if (_radio != null)
                {
                    _radio.StateChanged -= OnStateChanged;
                }

                _radio = bluetooth;
                if (_radio != null)
                {
                    _radio.StateChanged += OnStateChanged;
                }

                SetState(bluetooth == null || bluetooth.State == RadioState.On);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothRadioMonitor.Refresh", exception);
                SetState(true);
            }
        }

        private void OnStateChanged(Radio sender, object args)
        {
            SetState(sender.State == RadioState.On);
        }

        private void SetState(bool isOn)
        {
            if (IsOn == isOn)
            {
                return;
            }

            IsOn = isOn;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
