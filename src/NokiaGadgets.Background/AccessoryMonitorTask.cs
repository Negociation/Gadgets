using System;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel.Background;

namespace NokiaGadgets.Background
{
    public sealed class AccessoryMonitorTask : IBackgroundTask
    {
        public async void Run(IBackgroundTaskInstance taskInstance)
        {
            var deferral = taskInstance.GetDeferral();
            try
            {
                await AccessoryMonitorRunner.RunAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
            finally
            {
                deferral.Complete();
            }
        }
    }
}
