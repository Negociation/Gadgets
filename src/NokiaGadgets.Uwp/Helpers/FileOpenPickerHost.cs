using System;
using System.Runtime.InteropServices;
using Windows.Storage.Pickers;

namespace NokiaGadgets.Uwp.Helpers
{
    internal static class FileOpenPickerHost
    {
        public static void Initialize(FileOpenPicker picker)
        {
            if (picker == null)
            {
                return;
            }

            try
            {
                var hwnd = GetActiveWindow();
                if (hwnd == IntPtr.Zero)
                {
                    return;
                }

                var initializeWithWindow = (IInitializeWithWindow)(object)picker;
                initializeWithWindow.Initialize(hwnd);
            }
            catch (Exception)
            {
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [ComImport]
        [Guid("3E68D4BD-7135-4D10-8018-9FB6D9F33FA1")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithWindow
        {
            void Initialize(IntPtr hwnd);
        }
    }
}
