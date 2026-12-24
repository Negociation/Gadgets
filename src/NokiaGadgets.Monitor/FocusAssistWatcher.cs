using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Monitor;

internal sealed class FocusAssistWatcher
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    public async Task RunAsync()
    {
        while (Program.ShouldKeepRunning())
        {
            try
            {
                WriteState(ReadIsActive());
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(RefreshInterval).ConfigureAwait(false);
        }
    }

    internal static bool ReadIsActive()
    {
        if (QueryNotificationState() == QuietTimeNotificationState)
        {
            return true;
        }

        var wnf = QueryWnfState();
        if (wnf == 1 || wnf == 2)
        {
            return true;
        }

        return FocusAssistState.IsProfileActive(ReadQuietHoursProfile());
    }

    private static void WriteState(bool active)
    {
        var path = Path.Combine(
            ApplicationData.Current.LocalFolder.Path,
            LocalSettingsConstants.FocusAssistFileName);
        File.WriteAllText(path, FocusAssistState.Encode(active));
    }

    private static int QueryNotificationState()
    {
        int state;
        return SHQueryUserNotificationState(out state) == 0 ? state : AcceptsNotificationsState;
    }

    private static int QueryWnfState()
    {
        try
        {
            var name = new WnfStateName { Data1 = 0xA3BF1C75, Data2 = 0x0D83063E };
            uint stamp;
            var buffer = Marshal.AllocHGlobal(4);
            try
            {
                uint size = 4;
                var status = NtQueryWnfStateData(ref name, IntPtr.Zero, IntPtr.Zero, out stamp, buffer, ref size);
                return status == 0 ? Marshal.ReadInt32(buffer) : -1;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception)
        {
            return -1;
        }
    }

    private static string? ReadQuietHoursProfile()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\Cache\DefaultAccount\$$windows.data.notifications.quiethourssettings\Current");
            var data = key == null ? null : key.GetValue("Data") as byte[];
            if (data == null || data.Length == 0)
            {
                return null;
            }

            return Encoding.Unicode.GetString(data);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private const int QuietTimeNotificationState = 6;
    private const int AcceptsNotificationsState = 5;

    [StructLayout(LayoutKind.Sequential)]
    private struct WnfStateName
    {
        public uint Data1;
        public uint Data2;
    }

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryWnfStateData(
        ref WnfStateName stateName,
        IntPtr typeId,
        IntPtr explicitScope,
        out uint changeStamp,
        IntPtr buffer,
        ref uint bufferSize);
}
