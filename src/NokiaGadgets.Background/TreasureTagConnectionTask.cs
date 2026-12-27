using System;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel.Background;

namespace NokiaGadgets.Background
{
    public sealed class TreasureTagConnectionTask : IBackgroundTask
    {
        public async void Run(IBackgroundTaskInstance taskInstance)
        {
            var deferral = taskInstance.GetDeferral();
            try
            {
                await WinRtTreasureTagBackground.HandleConnectionAsync(taskInstance).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("TreasureTagConnectionTask", exception);
            }
            finally
            {
                deferral.Complete();
            }
        }
    }
}
