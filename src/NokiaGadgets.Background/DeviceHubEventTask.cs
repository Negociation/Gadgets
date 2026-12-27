using System;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel.Background;

namespace NokiaGadgets.Background
{
    public sealed class DeviceHubEventTask : IBackgroundTask
    {
        public async void Run(IBackgroundTaskInstance taskInstance)
        {
            var deferral = taskInstance.GetDeferral();
            try
            {
                RuntimeDiagnosticLog.Write(
                    "oem-trigger",
                    $"received at={DateTimeOffset.Now:o} task={taskInstance.Task.Name}");
                await AccessoryMonitorRunner.RunDeviceHubEventAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DeviceHubEventTask", exception);
            }
            finally
            {
                deferral.Complete();
            }
        }
    }
}
