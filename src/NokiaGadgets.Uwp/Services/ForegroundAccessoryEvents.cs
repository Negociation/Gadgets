using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel.Core;
using Windows.UI.Core;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Services
{
    public static class ForegroundAccessoryEvents
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan BatteryPollInterval = TimeSpan.FromSeconds(10);
        private static CancellationTokenSource _polling;
        private static readonly object Gate = new object();

        public static AccessoryChangeCoordinatorOptions CreateOptions()
        {
            return new AccessoryChangeCoordinatorOptions
            {
                Changed = AccessoryLiveConnectionHub.Publish,
                AutoWizardEnabled = WinRtAutoWizardSettings.IsEnabled,
                SetupRequired = OpenSetupAsync
            };
        }

        public static void Start()
        {
            var composition = WinRtMonitoringComposition.Foreground;
            if (composition.Events == null || App.Services == null)
            {
                return;
            }

            lock (Gate)
            {
                if (_polling != null)
                {
                    return;
                }

                _polling = new CancellationTokenSource();
                var token = _polling.Token;
                var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
                var coordinator = composition.CreateCoordinator(
                    catalog,
                    WinRtMonitoringComposition.CreateBackgroundNotifications(
                        App.Services.GetRequiredService<TreasureTagAlertCoordinator>()),
                    CreateOptions());
                var battery = composition.CreateBatteryRefreshService(catalog, AccessoryLiveConnectionHub.Publish);
                _ = Task.Run(() => PollAsync(coordinator, battery, token));
            }
        }

        public static void Stop()
        {
            lock (Gate)
            {
                if (_polling == null)
                {
                    return;
                }

                _polling.Cancel();
                _polling.Dispose();
                _polling = null;
            }
        }

        private static async Task PollAsync(
            AccessoryChangeCoordinator coordinator,
            AccessoryBatteryRefreshService battery,
            CancellationToken token)
        {
            string lastError = null;
            Task batteryRefresh = Task.CompletedTask;
            var nextBatteryRefresh = DateTime.UtcNow;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var processed = await coordinator.ProcessEventsAsync(AccessoryChangeSources.Foreground).ConfigureAwait(false);
                    lastError = null;
                    if (processed > 0)
                    {
                        nextBatteryRefresh = DateTime.UtcNow;
                    }
                }
                catch (Exception exception)
                {
                    if (!string.Equals(lastError, exception.Message, StringComparison.Ordinal))
                    {
                        RuntimeDiagnosticLog.Write("accessory-change", exception);
                        lastError = exception.Message;
                    }
                }

                if (batteryRefresh.IsCompleted && DateTime.UtcNow >= nextBatteryRefresh && !token.IsCancellationRequested)
                {
                    nextBatteryRefresh = DateTime.UtcNow + BatteryPollInterval;
                    batteryRefresh = RefreshBatteryAsync(battery, token);
                }

                try
                {
                    await Task.Delay(PollInterval, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private static async Task RefreshBatteryAsync(AccessoryBatteryRefreshService battery, CancellationToken token)
        {
            try
            {
                await battery.RefreshAsync(token).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("battery", exception);
            }
        }

        private static async Task OpenSetupAsync(ConnectedDevice device)
        {
            lock (Gate)
            {
                if (_polling == null)
                {
                    return;
                }
            }

            var window = CoreApplication.MainView.CoreWindow;
            if (window == null)
            {
                return;
            }

            await window.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                var root = Windows.UI.Xaml.Window.Current == null
                    ? null
                    : Windows.UI.Xaml.Window.Current.Content as Frame;
                if (root == null
                    || root.Content is NokiaGadgets.Uwp.Views.PreWizardPage
                    || root.Content is NokiaGadgets.Uwp.Views.DeviceWizardPage)
                {
                    return;
                }

                App.Services.GetRequiredService<INavigator>()
                    .NavigateAndClear(NavigationDestination.PreWizard, device.BluetoothAddress);
            });
        }
    }
}
