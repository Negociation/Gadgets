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
        private static readonly TimeSpan SignalInterval = TimeSpan.FromMilliseconds(500);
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
            if (App.Services == null)
            {
                return;
            }

            AttachForegroundDispatcher();

            lock (Gate)
            {
                if (_polling != null)
                {
                    return;
                }

                _polling = new CancellationTokenSource();
                var token = _polling.Token;
                var catalog = App.Services.GetRequiredService<DeviceCatalogService>();
                var options = CreateOptions();
                if (composition.Context.Platform == MonitoringPlatform.Desktop)
                {
                    options.NotificationsEnabled = WinRtBackgroundExecutionSettings.IsEnabled;
                }

                var coordinator = composition.CreateCoordinator(
                    catalog,
                    WinRtMonitoringComposition.CreateBackgroundNotifications(
                        App.Services.GetRequiredService<TreasureTagAlertCoordinator>()),
                    options);
                var battery = composition.Events != null
                    ? composition.CreateBatteryRefreshService(catalog, AccessoryLiveConnectionHub.Publish)
                    : null;
                var source = composition.CreateLiveAccessorySource();
                _ = Task.Run(() => PollAsync(coordinator, catalog, battery, source, token));
            }
        }

        private static CoreDispatcher _uiDispatcher;

        private static void AttachForegroundDispatcher()
        {
            if (WinRtTreasureTagBackground.IsForeground)
            {
                return;
            }

            try
            {
                // Resume events can arrive outside the UI thread; reuse the dispatcher captured at launch.
                var dispatcher = _uiDispatcher ?? Windows.UI.Xaml.Window.Current?.Dispatcher;
                if (dispatcher == null)
                {
                    var window = CoreApplication.MainView?.CoreWindow;
                    if (window != null && window.Visible)
                    {
                        dispatcher = window.Dispatcher;
                    }
                }

                if (dispatcher != null)
                {
                    _uiDispatcher = dispatcher;
                }

                WinRtTreasureTagBackground.EnterForeground(dispatcher);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("ForegroundAccessoryEvents.Dispatcher", exception);
            }
        }

        public static void Stop()
        {
            WinRtTreasureTagBackground.LeaveForeground();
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
            DeviceCatalogService catalog,
            AccessoryBatteryRefreshService battery,
            ILiveAccessorySource source,
            CancellationToken token)
        {
            string lastError = null;
            Task batteryRefresh = Task.CompletedTask;
            var nextBatteryRefresh = DateTime.UtcNow;
            var nextSourceRead = DateTime.MinValue;
            var tracker = new LiveListingTracker();
            var wake = new SemaphoreSlim(0, 1);
            var wakeGate = new object();
            var stopped = false;

            void Wake()
            {
                lock (wakeGate)
                {
                    if (!stopped && wake.CurrentCount == 0)
                    {
                        wake.Release();
                    }
                }
            }

            Task signalTask = Task.CompletedTask;
            try
            {
                var sourceSignaled = 0;
                source.Start(() =>
                {
                    Interlocked.Exchange(ref sourceSignaled, 1);
                    Wake();
                });
                if (source.WatchesFiles)
                {
                    signalTask = WatchSignalsAsync(source, () =>
                    {
                        Interlocked.Exchange(ref sourceSignaled, 1);
                        Wake();
                    }, token);
                }

                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var processed = await coordinator.ProcessEventsAsync(AccessoryChangeSources.Foreground).ConfigureAwait(false);
                        if (Interlocked.Exchange(ref sourceSignaled, 0) != 0 || DateTime.UtcNow >= nextSourceRead)
                        {
                            nextSourceRead = DateTime.UtcNow + source.Interval;
                            processed += await coordinator.SynchronizeLiveAsync(
                                () => source.ReadAsync(catalog),
                                AccessoryChangeSources.Foreground).ConfigureAwait(false);
                        }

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

                    try
                    {
                        // Background processes can persist changes even when this cycle fails.
                        var listing = await catalog.LoadListingAsync().ConfigureAwait(false);
                        if (!token.IsCancellationRequested && tracker.Observe(listing))
                        {
                            AccessoryLiveConnectionHub.PublishListing();
                        }
                    }
                    catch (Exception exception)
                    {
                        if (!string.Equals(lastError, exception.Message, StringComparison.Ordinal))
                        {
                            RuntimeDiagnosticLog.Write("live-listing", exception);
                            lastError = exception.Message;
                        }
                    }

                    if (battery != null && batteryRefresh.IsCompleted
                        && DateTime.UtcNow >= nextBatteryRefresh && !token.IsCancellationRequested)
                    {
                        nextBatteryRefresh = DateTime.UtcNow + BatteryPollInterval;
                        batteryRefresh = RefreshBatteryAsync(battery, token);
                    }

                    try
                    {
                        await wake.WaitAsync(PollInterval, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("accessory-change", exception);
            }
            finally
            {
                source.Dispose();
                await signalTask.ConfigureAwait(false);
                lock (wakeGate)
                {
                    stopped = true;
                    wake.Dispose();
                }
            }
        }

        private static async Task WatchSignalsAsync(ILiveAccessorySource source, Action changed, CancellationToken token)
        {
            string previous = null;
            string lastError = null;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var current = source.ReadSignal();
                        if (previous != null && !string.Equals(previous, current, StringComparison.Ordinal))
                        {
                            changed();
                        }

                        previous = current;
                        lastError = null;
                    }
                    catch (Exception exception)
                    {
                        if (!string.Equals(lastError, exception.Message, StringComparison.Ordinal))
                        {
                            RuntimeDiagnosticLog.Write("live-listing", exception);
                            lastError = exception.Message;
                        }
                    }

                    await Task.Delay(SignalInterval, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Foreground monitoring stopped.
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
