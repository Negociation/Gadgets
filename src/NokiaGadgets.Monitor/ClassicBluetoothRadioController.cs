using System.Runtime.InteropServices;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Monitor;

internal static class ClassicBluetoothRadioController
{
    private const uint BluetoothServiceDisable = 0x00;
    private const uint BluetoothServiceEnable = 0x01;
    private const uint IoctlBthDisconnectDevice = 0x0041000C;
    private const int ErrorDeviceNotConnected = 1167;

    public static void DisconnectRemovedDevice(string bluetoothAddress)
    {
        // Keep audio services enabled so a removed device can reconnect later and start a new setup.
        var result = DisconnectLink(ParseAddress(bluetoothAddress));
        if (!result.Succeeded)
        {
            throw new System.ComponentModel.Win32Exception(
                result.Error,
                "Não foi possível desconectar o acessório Bluetooth: "
                + new System.ComponentModel.Win32Exception(result.Error).Message);
        }
    }

    public static void DisconnectLowEnergy(string bluetoothAddress)
    {
        var result = DisconnectLink(ParseAddress(bluetoothAddress));
        if (!result.Succeeded)
        {
            // Releasing GATT sessions can still close the link; the app verifies the resulting state.
            Program.WriteTrace(
                "bluetooth-radio BLE disconnect " + bluetoothAddress + " error=" + result.Error);
        }
    }

    private static DisconnectResult DisconnectLink(ulong address)
    {
        var radios = FindRadios();
        var lastError = 0;
        var succeeded = false;
        try
        {
            foreach (var radio in radios)
            {
                var error = DisconnectAcl(radio, address);
                if (error == 0 || error == ErrorDeviceNotConnected)
                {
                    succeeded = true;
                }
                else
                {
                    lastError = error;
                }
            }
        }
        finally
        {
            foreach (var radio in radios)
            {
                CloseHandle(radio);
            }
        }

        if (radios.Count == 0)
        {
            throw new InvalidOperationException("Nenhum rádio Bluetooth encontrado neste computador.");
        }

        return new DisconnectResult(succeeded, lastError);
    }

    private readonly struct DisconnectResult
    {
        public DisconnectResult(bool succeeded, int error)
        {
            Succeeded = succeeded;
            Error = error;
        }

        public bool Succeeded { get; }
        public int Error { get; }
    }

    public static void Apply(BluetoothRadioCommand command)
    {
        if (command == null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        var address = ParseAddress(command.BluetoothAddress);
        var found = false;
        foreach (var radio in FindRadios())
        {
            try
            {
                if (!TryFindDevice(radio, address, out var info))
                {
                    continue;
                }

                found = true;
                if (command.Action == BluetoothRadioAction.Connect)
                {
                    SetAudioServices(radio, ref info, BluetoothServiceEnable);
                }
                else
                {
                    SetAudioServices(radio, ref info, BluetoothServiceDisable);
                    var error = DisconnectAcl(radio, address);
                    if (error != 0 && error != ErrorDeviceNotConnected)
                    {
                        Program.WriteTrace(
                            "bluetooth-radio disconnect " + command.BluetoothAddress + " error=" + error);
                    }
                }
            }
            finally
            {
                CloseHandle(radio);
            }
        }

        if (!found)
        {
            throw new InvalidOperationException("Aparelho Bluetooth clássico não encontrado.");
        }
    }

    private static void SetAudioServices(IntPtr radio, ref BluetoothDeviceInfo info, uint flags)
    {
        foreach (var profile in ClassicBluetoothAudioServices.ProfileIds)
        {
            var service = profile;
            BluetoothSetServiceState(radio, ref info, ref service, flags);
        }
    }

    private static int DisconnectAcl(IntPtr radio, ulong address)
    {
        var buffer = BitConverter.GetBytes(address);
        var succeeded = DeviceIoControl(
            radio,
            IoctlBthDisconnectDevice,
            buffer,
            buffer.Length,
            IntPtr.Zero,
            0,
            out _,
            IntPtr.Zero);
        return succeeded ? 0 : Marshal.GetLastWin32Error();
    }

    private static bool TryFindDevice(IntPtr radio, ulong address, out BluetoothDeviceInfo match)
    {
        match = default;
        var search = new BluetoothDeviceSearchParams
        {
            dwSize = (uint)Marshal.SizeOf<BluetoothDeviceSearchParams>(),
            fReturnAuthenticated = 1,
            fReturnRemembered = 1,
            fReturnUnknown = 1,
            fReturnConnected = 1,
            fIssueInquiry = 0,
            cTimeoutMultiplier = 0,
            hRadio = radio
        };
        var info = new BluetoothDeviceInfo { dwSize = (uint)Marshal.SizeOf<BluetoothDeviceInfo>() };
        var find = BluetoothFindFirstDevice(ref search, ref info);
        if (find == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            do
            {
                if (info.Address == address)
                {
                    match = info;
                    return true;
                }

                info.dwSize = (uint)Marshal.SizeOf<BluetoothDeviceInfo>();
            }
            while (BluetoothFindNextDevice(find, ref info));
        }
        finally
        {
            BluetoothFindDeviceClose(find);
        }

        return false;
    }

    private static List<IntPtr> FindRadios()
    {
        var radios = new List<IntPtr>();
        var parameters = new BluetoothFindRadioParams { dwSize = (uint)Marshal.SizeOf<BluetoothFindRadioParams>() };
        var find = BluetoothFindFirstRadio(ref parameters, out var radio);
        if (find == IntPtr.Zero)
        {
            return radios;
        }

        try
        {
            do
            {
                radios.Add(radio);
            }
            while (BluetoothFindNextRadio(find, out radio));
        }
        finally
        {
            BluetoothFindRadioClose(find);
        }

        return radios;
    }

    private static ulong ParseAddress(string bluetoothAddress)
    {
        var hex = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
        return Convert.ToUInt64(hex, 16);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BluetoothFindRadioParams
    {
        public uint dwSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BluetoothDeviceSearchParams
    {
        public uint dwSize;
        public int fReturnAuthenticated;
        public int fReturnRemembered;
        public int fReturnUnknown;
        public int fReturnConnected;
        public int fIssueInquiry;
        public byte cTimeoutMultiplier;
        public IntPtr hRadio;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemTime
    {
        public ushort Year;
        public ushort Month;
        public ushort DayOfWeek;
        public ushort Day;
        public ushort Hour;
        public ushort Minute;
        public ushort Second;
        public ushort Milliseconds;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BluetoothDeviceInfo
    {
        public uint dwSize;
        public ulong Address;
        public uint ClassOfDevice;
        public int Connected;
        public int Remembered;
        public int Authenticated;
        public SystemTime LastSeen;
        public SystemTime LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
        public string Name;
    }

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstRadio(ref BluetoothFindRadioParams parameters, out IntPtr radio);

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern bool BluetoothFindNextRadio(IntPtr find, out IntPtr radio);

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern bool BluetoothFindRadioClose(IntPtr find);

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstDevice(ref BluetoothDeviceSearchParams search, ref BluetoothDeviceInfo info);

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern bool BluetoothFindNextDevice(IntPtr find, ref BluetoothDeviceInfo info);

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern bool BluetoothFindDeviceClose(IntPtr find);

    [DllImport("BluetoothAPIs.dll", SetLastError = true)]
    private static extern uint BluetoothSetServiceState(
        IntPtr radio,
        ref BluetoothDeviceInfo device,
        ref Guid service,
        uint flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        IntPtr device,
        uint controlCode,
        byte[] inBuffer,
        int inBufferSize,
        IntPtr outBuffer,
        int outBufferSize,
        out int bytesReturned,
        IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);
}
