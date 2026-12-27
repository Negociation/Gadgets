using System;
using System.Runtime.InteropServices;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Services
{
    internal static class WinRtBtRadioController
    {
        public static void Connect(string bluetoothAddress)
        {
            Apply(bluetoothAddress, connect: true);
        }

        public static void Disconnect(string bluetoothAddress)
        {
            Apply(bluetoothAddress, connect: false);
        }

        private static void Apply(string bluetoothAddress, bool connect)
        {
            var address = ParseAddress(bluetoothAddress);
            object instance = null;
            try
            {
                var type = Type.GetTypeFromCLSID(new Guid("101C5B9F-C6F7-41C4-815B-69AAC1ECA0A9"), throwOnError: true);
                instance = Activator.CreateInstance(type);
                var radio = (IBtRadioController)instance;
                if (connect)
                {
                    radio.ConnectDevice(address);
                }
                else
                {
                    radio.DisconnectDevice(address);
                }
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "Não foi possível controlar a conexão Bluetooth neste telefone.",
                    exception);
            }
            finally
            {
                if (instance != null)
                {
                    Marshal.ReleaseComObject(instance);
                }
            }
        }

        private static ulong ParseAddress(string bluetoothAddress)
        {
            var hex = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
            return Convert.ToUInt64(hex, 16);
        }

        [ComImport]
        [Guid("BB431756-4878-46C3-A8FC-EC95FF2DF54D")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IBtRadioController
        {
            void EnableBluetoothRadio(sbyte enable, IntPtr callback, int context);

            void SetInquiryMode(int mode);

            void UnknownInquirySlot();

            void CreatePairingRequest(ulong bluetoothAddress, IntPtr callback, out IntPtr pairingRequest);

            void UnpairDevice(ulong bluetoothAddress);

            void ConnectDevice(ulong bluetoothAddress);

            void DisconnectDevice(ulong bluetoothAddress);
        }
    }
}
