using System;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel.Background;

namespace NokiaGadgets.Background
{
    public sealed class TreasureTagGattTask : IBackgroundTask
    {
        public async void Run(IBackgroundTaskInstance taskInstance)
        {
            var deferral = taskInstance.GetDeferral();
            try
            {
                await WinRtTreasureTagBackground.HandleAsync(taskInstance).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("TreasureTagGattTask", exception);
            }
            finally
            {
                deferral.Complete();
            }
        }
    }
}
