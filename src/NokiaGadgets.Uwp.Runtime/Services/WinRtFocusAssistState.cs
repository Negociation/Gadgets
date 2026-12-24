using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtFocusAssistState
    {
        public static bool IsActive()
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.FocusAssistFileName);
            return File.Exists(path) && FocusAssistState.IsActive(File.ReadAllText(path));
        }
    }
}
