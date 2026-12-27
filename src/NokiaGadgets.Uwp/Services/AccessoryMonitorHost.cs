using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Background;
using Windows.Foundation.Metadata;
using Windows.Storage;
using Windows.System;

namespace NokiaGadgets.Uwp.Services
{
    public static class AccessoryMonitorHost
    {
        private static IAccessoryMonitorLifecycle Lifecycle =>
            App.Services != null
                ? App.Services.GetRequiredService<IAccessoryMonitorLifecycle>()
                : MonitoringCompositionRoot.CreateLifecycle(WinRtMonitoringComposition.Foreground);

        public static Task EnsureStartedAsync(bool requestStartup)
        {
            return Lifecycle.StartAsync(requestStartup);
        }

        public static Task<bool> SetEnabledAsync(bool enabled)
        {
            return Lifecycle.SetEnabledAsync(enabled);
        }

        public static async Task SetAutoWizardEnabledAsync(bool enabled)
        {
            WinRtAutoWizardSettings.SetEnabled(enabled);
            await EnsureStartedAsync(requestStartup: enabled).ConfigureAwait(true);
        }
    }

    public abstract class AccessoryMonitorLifecycle : IAccessoryMonitorLifecycle
    {
        protected AccessoryMonitorLifecycle(WinRtMonitoringComposition composition)
        {
            Composition = composition ?? throw new ArgumentNullException(nameof(composition));
        }

        protected WinRtMonitoringComposition Composition { get; }

        public async Task StartAsync(bool requestStartup)
        {
            try
            {
                Prepare();
                if (!ShouldKeepMonitor())
                {
                    await StopAsync().ConfigureAwait(true);
                    WriteStatus("disabled");
                    return;
                }

                await StartPlatformAsync(requestStartup).ConfigureAwait(true);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.Start", exception);
                WriteStatus("error:" + exception.Message);
            }
        }

        public async Task<bool> SetEnabledAsync(bool enabled)
        {
            Prepare();
            if (!enabled)
            {
                WinRtBackgroundExecutionSettings.SetEnabled(false);
                WinRtTreasureTagBackground.UnregisterAll();
                if (!ShouldKeepMonitor())
                {
                    await StopAsync().ConfigureAwait(true);
                    WriteStatus("disabled");
                    return true;
                }

                await KeepRunningWithoutBackgroundAsync().ConfigureAwait(true);
                return true;
            }

            WinRtBackgroundExecutionSettings.SetEnabled(true);
            var allowed = await RequestBackgroundAccessAsync().ConfigureAwait(true);
            if (!allowed)
            {
                WinRtBackgroundExecutionSettings.SetEnabled(false);
                await OpenBackgroundSettingsAsync().ConfigureAwait(true);
                if (ShouldKeepMonitor())
                {
                    await KeepRunningWithoutBackgroundAsync().ConfigureAwait(true);
                    return false;
                }

                WriteStatus("denied");
                return false;
            }

            await EnablePlatformAsync().ConfigureAwait(true);
            return true;
        }

        public async Task StopAsync()
        {
            Unregister(AccessoryMonitorSchedule.TaskName);
            Unregister(DeviceHubEventContract.TaskName);
            WinRtTreasureTagBackground.UnregisterAll();
            await StopPlatformAsync().ConfigureAwait(true);
        }

        protected abstract Task StartPlatformAsync(bool requestStartup);
        protected abstract Task EnablePlatformAsync();
        protected abstract Task KeepRunningWithoutBackgroundAsync();
        protected abstract Task StopPlatformAsync();

        protected virtual void Prepare()
        {
        }

        protected async Task RunBaselineAsync()
        {
            try
            {
                await AccessoryMonitorRunner.RunAsync(Composition, AccessoryChangeSources.Foreground)
                    .ConfigureAwait(true);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.RunBaseline", exception);
            }
        }

        protected static bool ShouldKeepMonitor()
        {
            return MonitorKeepAlivePolicy.ShouldKeepRunning(
                WinRtBackgroundExecutionSettings.IsEnabled(),
                WinRtAutoWizardSettings.IsEnabled(),
                WinRtUiOpenSettings.IsOpen());
        }

        protected static async Task<bool> RequestBackgroundAccessAsync()
        {
            var access = await BackgroundExecutionManager.RequestAccessAsync();
            return access != BackgroundAccessStatus.DeniedByUser
                && access != BackgroundAccessStatus.DeniedBySystemPolicy;
        }

        protected static void Unregister(string name)
        {
            foreach (var task in BackgroundTaskRegistration.AllTasks)
            {
                if (string.Equals(task.Value.Name, name, StringComparison.Ordinal))
                {
                    task.Value.Unregister(true);
                }
            }
        }

        protected static void WriteStatus(string status)
        {
            ApplicationData.Current.LocalSettings.Values["monitor:registration"] = status;
            try
            {
                var path = System.IO.Path.Combine(ApplicationData.Current.LocalFolder.Path, "monitor-registration.txt");
                System.IO.File.WriteAllText(path, status);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.WriteStatus", exception);
            }
        }

        private static async Task OpenBackgroundSettingsAsync()
        {
            try
            {
                await Launcher.LaunchUriAsync(new Uri("ms-settings:privacy-backgroundapps"));
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.OpenBackgroundSettings", exception);
            }
        }
    }

    public sealed class DesktopAccessoryMonitorLifecycle : AccessoryMonitorLifecycle
    {
        public DesktopAccessoryMonitorLifecycle(WinRtMonitoringComposition composition)
            : base(composition)
        {
        }

        protected override void Prepare()
        {
            Unregister(AccessoryMonitorSchedule.TaskName);
            Unregister(DeviceHubEventContract.TaskName);
        }

        protected override async Task StartPlatformAsync(bool requestStartup)
        {
            var backgroundEnabled = WinRtBackgroundExecutionSettings.IsEnabled();
            var backgroundAllowed = true;
            if (backgroundEnabled)
            {
                backgroundAllowed = await RequestBackgroundAccessAsync().ConfigureAwait(true);
                if (!MonitorKeepAlivePolicy.ShouldLaunchDesktopMonitor(
                    backgroundEnabled,
                    backgroundAllowed,
                    WinRtAutoWizardSettings.IsEnabled(),
                    WinRtUiOpenSettings.IsOpen()))
                {
                    WriteStatus("denied");
                    return;
                }
            }

            await LaunchDesktopMonitorAsync().ConfigureAwait(true);
            if (backgroundEnabled && backgroundAllowed)
            {
                await RunBaselineAsync().ConfigureAwait(true);
            }

            if (requestStartup)
            {
                await TryEnableStartupAsync().ConfigureAwait(true);
            }

            WriteStatus("desktop-monitor");
        }

        protected override async Task EnablePlatformAsync()
        {
            await LaunchDesktopMonitorAsync().ConfigureAwait(true);
            await RunBaselineAsync().ConfigureAwait(true);
            await TryEnableStartupAsync().ConfigureAwait(true);
            WriteStatus("desktop-monitor");
        }

        protected override async Task KeepRunningWithoutBackgroundAsync()
        {
            await LaunchDesktopMonitorAsync().ConfigureAwait(true);
            WriteStatus("desktop-monitor");
        }

        protected override async Task StopPlatformAsync()
        {
            try
            {
                var startup = await StartupTask.GetAsync(AccessoryMonitorSchedule.StartupTaskId);
                if (startup.State == StartupTaskState.Enabled)
                {
                    startup.Disable();
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.DisableStartup", exception);
            }
        }

        private static async Task LaunchDesktopMonitorAsync()
        {
            if (!ApiInformation.IsApiContractPresent("Windows.ApplicationModel.FullTrustAppContract", 1, 0))
            {
                WriteStatus("no-fulltrust");
                return;
            }

            await FullTrustProcessLauncher.LaunchFullTrustProcessForCurrentAppAsync();
        }

        private static async Task TryEnableStartupAsync()
        {
            try
            {
                var startup = await StartupTask.GetAsync(AccessoryMonitorSchedule.StartupTaskId);
                if (startup.State == StartupTaskState.Disabled)
                {
                    await startup.RequestEnableAsync();
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.EnableStartup", exception);
            }
        }
    }

    public abstract class MobileAccessoryMonitorLifecycle : AccessoryMonitorLifecycle
    {
        protected MobileAccessoryMonitorLifecycle(WinRtMonitoringComposition composition)
            : base(composition)
        {
        }

        protected override Task StartPlatformAsync(bool requestStartup)
        {
            return StartMobileMonitorAsync();
        }

        protected override Task EnablePlatformAsync()
        {
            return StartMobileMonitorAsync();
        }

        protected override Task KeepRunningWithoutBackgroundAsync()
        {
            return StartMobileMonitorAsync();
        }

        protected override Task StopPlatformAsync()
        {
            return Task.CompletedTask;
        }

        private async Task StartMobileMonitorAsync()
        {
            if (WinRtBackgroundExecutionSettings.IsEnabled())
            {
                var allowed = await RequestBackgroundAccessAsync().ConfigureAwait(true);
                if (!allowed)
                {
                    WinRtTreasureTagBackground.UnregisterAll();
                    WriteStatus("denied");
                    return;
                }

                RegisterMobileTimer();
                // The native service follows the saved toggle immediately, so register for that preference.
                DeviceHubTriggerRegistration.Synchronize(WinRtModernGadgetsSettings.IsEnabled());
                WinRtTreasureTagBackground.RequestSynchronization();
                await RunBaselineAsync().ConfigureAwait(true);
                WinRtTreasureTagBackground.RequestSynchronization();
            }
            else
            {
                DeviceHubTriggerRegistration.Synchronize(false);
                WinRtTreasureTagBackground.UnregisterAll();
            }

            WriteStatus("mobile-monitor");
        }

        private static void RegisterMobileTimer()
        {
            foreach (var task in BackgroundTaskRegistration.AllTasks)
            {
                if (string.Equals(task.Value.Name, AccessoryMonitorSchedule.TaskName, StringComparison.Ordinal))
                {
                    return;
                }
            }

            var builder = new BackgroundTaskBuilder
            {
                Name = AccessoryMonitorSchedule.TaskName,
                TaskEntryPoint = AccessoryMonitorSchedule.TaskEntryPoint
            };
            builder.SetTrigger(new TimeTrigger((uint)AccessoryMonitorSchedule.IntervalMinutes, false));
            builder.Register();
        }
    }

    public sealed class ModernMobileAccessoryMonitorLifecycle : MobileAccessoryMonitorLifecycle
    {
        public ModernMobileAccessoryMonitorLifecycle(WinRtMonitoringComposition composition)
            : base(composition)
        {
        }
    }

    public sealed class LegacyMobileAccessoryMonitorLifecycle : MobileAccessoryMonitorLifecycle
    {
        public LegacyMobileAccessoryMonitorLifecycle(WinRtMonitoringComposition composition)
            : base(composition)
        {
        }
    }

    public static class DeviceHubTriggerRegistration
    {
        public static void Synchronize(bool enabled)
        {
            try
            {
                var registered = false;
                foreach (var task in BackgroundTaskRegistration.AllTasks)
                {
                    if (!string.Equals(task.Value.Name, DeviceHubEventContract.TaskName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (enabled && !registered)
                    {
                        registered = true;
                    }
                    else
                    {
                        task.Value.Unregister(true);
                    }
                }

                if (!enabled || registered)
                {
                    SaveStatus(enabled ? "registered" : "unregistered");
                    return;
                }

                if (!ApiInformation.IsTypePresent("Windows.ApplicationModel.Background.DeviceManufacturerNotificationTrigger"))
                {
                    SaveStatus("unavailable");
                    return;
                }

                var builder = new BackgroundTaskBuilder
                {
                    Name = DeviceHubEventContract.TaskName,
                    TaskEntryPoint = DeviceHubEventContract.TaskEntryPoint
                };
                builder.SetTrigger(new DeviceManufacturerNotificationTrigger(DeviceHubEventContract.TriggerQualifier, false));
                builder.Register();
                SaveStatus("registered");
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DeviceHubTriggerRegistration", exception);
                SaveStatus("error:0x" + exception.HResult.ToString("X8") + " " + exception.Message);
            }
        }

        public static string ReadStatus()
        {
            var values = ApplicationData.Current.LocalSettings.Values;
            return values.ContainsKey(StatusKey) && values[StatusKey] != null
                ? values[StatusKey].ToString()
                : string.Empty;
        }

        private const string StatusKey = "monitor:devicehub-trigger";

        private static void SaveStatus(string status)
        {
            ApplicationData.Current.LocalSettings.Values[StatusKey] = status;
            RuntimeDiagnosticLog.Write("oem-trigger", "registration=" + status + " at=" + DateTimeOffset.Now.ToString("o"));
        }
    }
}
