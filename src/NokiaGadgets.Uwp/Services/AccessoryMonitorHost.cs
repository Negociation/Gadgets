using System;
using System.Threading.Tasks;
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
        public static async Task EnsureStartedAsync(bool requestStartup)
        {
            try
            {
                if (DevicePlatform.IsDesktop)
                {
                    UnregisterLegacyTimer();
                }

                if (!ShouldKeepMonitor())
                {
                    await DisableAsync().ConfigureAwait(true);
                    WriteStatus("disabled");
                    return;
                }

                if (!DevicePlatform.IsDesktop)
                {
                    await StartMobileMonitorAsync().ConfigureAwait(true);
                    return;
                }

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
            catch (Exception exception)
            {
                WriteStatus("error:" + exception.Message);
            }
        }

        public static async Task<bool> SetEnabledAsync(bool enabled)
        {
            if (DevicePlatform.IsDesktop)
            {
                UnregisterLegacyTimer();
            }

            if (!enabled)
            {
                WinRtBackgroundExecutionSettings.SetEnabled(false);
                if (!ShouldKeepMonitor())
                {
                    await DisableAsync().ConfigureAwait(true);
                    WriteStatus("disabled");
                    return true;
                }

                if (!DevicePlatform.IsDesktop)
                {
                    await StartMobileMonitorAsync().ConfigureAwait(true);
                    return true;
                }

                await LaunchDesktopMonitorAsync().ConfigureAwait(true);
                WriteStatus("desktop-monitor");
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
                    if (!DevicePlatform.IsDesktop)
                    {
                        await StartMobileMonitorAsync().ConfigureAwait(true);
                        return false;
                    }

                    await LaunchDesktopMonitorAsync().ConfigureAwait(true);
                    WriteStatus("desktop-monitor");
                    return false;
                }

                WriteStatus("denied");
                return false;
            }

            if (!DevicePlatform.IsDesktop)
            {
                await StartMobileMonitorAsync().ConfigureAwait(true);
                return true;
            }

            await LaunchDesktopMonitorAsync().ConfigureAwait(true);
            await RunBaselineAsync().ConfigureAwait(true);
            await TryEnableStartupAsync().ConfigureAwait(true);
            WriteStatus("desktop-monitor");
            return true;
        }

        private static async Task StartMobileMonitorAsync()
        {
            if (WinRtBackgroundExecutionSettings.IsEnabled())
            {
                var allowed = await RequestBackgroundAccessAsync().ConfigureAwait(true);
                if (!allowed)
                {
                    WriteStatus("denied");
                    return;
                }

                RegisterMobileTimer();
                await RunBaselineAsync().ConfigureAwait(true);
            }

            WriteStatus("mobile-monitor");
        }

        public static async Task SetAutoWizardEnabledAsync(bool enabled)
        {
            WinRtAutoWizardSettings.SetEnabled(enabled);
            await EnsureStartedAsync(requestStartup: enabled).ConfigureAwait(true);
        }

        private static bool ShouldKeepMonitor()
        {
            return MonitorKeepAlivePolicy.ShouldKeepRunning(
                WinRtBackgroundExecutionSettings.IsEnabled(),
                WinRtAutoWizardSettings.IsEnabled(),
                WinRtUiOpenSettings.IsOpen());
        }

        private static async Task RunBaselineAsync()
        {
            try
            {
                await AccessoryMonitorRunner.RunAsync().ConfigureAwait(true);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("AccessoryMonitorHost.RunBaseline", exception);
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

        private static async Task<bool> RequestBackgroundAccessAsync()
        {
            var access = await BackgroundExecutionManager.RequestAccessAsync();
            return access != BackgroundAccessStatus.DeniedByUser
                && access != BackgroundAccessStatus.DeniedBySystemPolicy;
        }

        private static void UnregisterLegacyTimer()
        {
            foreach (var task in BackgroundTaskRegistration.AllTasks)
            {
                if (string.Equals(task.Value.Name, AccessoryMonitorSchedule.TaskName, StringComparison.Ordinal))
                {
                    task.Value.Unregister(true);
                }
            }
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

        private static async Task DisableAsync()
        {
            UnregisterLegacyTimer();
            if (!DevicePlatform.IsDesktop)
            {
                return;
            }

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

        private static async Task TryEnableStartupAsync()
        {
            if (!DevicePlatform.IsDesktop)
            {
                return;
            }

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

        private static void WriteStatus(string status)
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
    }
}
