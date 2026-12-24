using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Devices.Enumeration;
using Windows.Devices.HumanInterfaceDevice;
using Windows.Storage;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtSurfaceHidClient : ISurfaceHidClient
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(2);

        public Task<int?> ReadPenPressureAsync()
        {
            return WithTimeout(ReadPenPressureCoreAsync(), default(int?));
        }

        public Task WritePenPressureAsync(int curve)
        {
            return WithTimeout(WritePenPressureCoreAsync(curve));
        }

        public Task<int?> ReadMouseDpiAsync()
        {
            return WithTimeout(
                ExchangeMouseAsync(SurfaceMouse2022Hid.CreateGetDpiReport(), report => (int?)SurfaceMouse2022Hid.ParseDpi(report)),
                default(int?));
        }

        public Task WriteMouseDpiAsync(int dpi)
        {
            return WithTimeout(SendMouseAsync(SurfaceMouse2022Hid.CreateSetDpiReport(dpi)));
        }

        public Task<bool?> ReadMouseReverseWheelAsync()
        {
            return WithTimeout(
                ExchangeMouseAsync(SurfaceMouse2022Hid.CreateGetWheelReport(), report => (bool?)SurfaceMouse2022Hid.ParseReverseWheel(report)),
                default(bool?));
        }

        public Task WriteMouseReverseWheelAsync(bool reverse)
        {
            return WithTimeout(SendMouseAsync(SurfaceMouse2022Hid.CreateSetWheelReport(reverse)));
        }

        public Task<bool?> ReadKeyboardEmojiAsync()
        {
            return WithTimeout(
                ExchangeKeyboardAsync(SurfaceKeyboard2022Hid.CreateGetEmojiReport(), report => (bool?)SurfaceKeyboard2022Hid.ParseEmoji(report)),
                default(bool?));
        }

        public Task WriteKeyboardEmojiAsync(bool emoji)
        {
            return WithTimeout(SendKeyboardAsync(SurfaceKeyboard2022Hid.CreateSetEmojiReport(emoji)));
        }

        public Task ResetMouseKeyboardAsync()
        {
            return WithTimeout(SendAsync(
                SurfaceHidCatalog.MouseKeyboardUsagePage,
                SurfaceHidCatalog.MouseConfigurationUsage,
                SurfaceHidCatalog.CreateResetReport(),
                expectInput: true));
        }

        public Task ResetKeyboardAsync()
        {
            return WithTimeout(SendAsync(
                SurfaceHidCatalog.MouseKeyboardUsagePage,
                SurfaceHidCatalog.KeyboardConfigurationUsage,
                SurfaceHidCatalog.CreateResetReport(),
                expectInput: true));
        }

        private static async Task<T> WithTimeout<T>(Task<T> work, T fallback)
        {
            var finished = await Task.WhenAny(work, Task.Delay(OperationTimeout)).ConfigureAwait(true);
            if (finished != work)
            {
                return fallback;
            }

            return await work.ConfigureAwait(true);
        }

        private static async Task WithTimeout(Task work)
        {
            var finished = await Task.WhenAny(work, Task.Delay(OperationTimeout)).ConfigureAwait(true);
            if (finished != work)
            {
                throw new TimeoutException("Surface HID operation timed out.");
            }

            await work.ConfigureAwait(true);
        }

        private async Task<int?> ReadPenPressureCoreAsync()
        {
            var device = await OpenAsync(SurfaceHidCatalog.DigitizerUsagePage, SurfaceHidCatalog.PenPressureCurveUsage).ConfigureAwait(true);
            if (device == null)
            {
                device = await OpenAsync(SurfaceHidCatalog.DigitizerUsagePage, SurfaceHidCatalog.DigitizerControlUsage).ConfigureAwait(true);
            }

            if (device == null)
            {
                return null;
            }

            using (device)
            {
                var report = await device.GetFeatureReportAsync().AsTask().ConfigureAwait(true);
                if (report == null || report.Data == null)
                {
                    return null;
                }

                var reader = DataReader.FromBuffer(report.Data);
                var bytes = new byte[report.Data.Length];
                reader.ReadBytes(bytes);
                return SurfacePenPressureHid.ParseCurve(bytes);
            }
        }

        private async Task WritePenPressureCoreAsync(int curve)
        {
            var device = await OpenAsync(SurfaceHidCatalog.DigitizerUsagePage, SurfaceHidCatalog.PenPressureCurveUsage).ConfigureAwait(true);
            if (device == null)
            {
                device = await OpenAsync(SurfaceHidCatalog.DigitizerUsagePage, SurfaceHidCatalog.DigitizerControlUsage).ConfigureAwait(true);
            }

            if (device == null)
            {
                throw new InvalidOperationException("Digitizer HID device was not found.");
            }

            using (device)
            {
                var feature = device.CreateFeatureReport();
                var payload = SurfacePenPressureHid.CreateSetReport((byte)feature.Id, curve);
                var buffer = new byte[feature.Data.Length];
                Array.Copy(payload, buffer, Math.Min(payload.Length, buffer.Length));
                feature.Data = buffer.AsBuffer();
                await device.SendFeatureReportAsync(feature).AsTask().ConfigureAwait(true);
            }
        }

        private Task SendMouseAsync(byte[] report)
        {
            return SendAsync(SurfaceHidCatalog.MouseKeyboardUsagePage, SurfaceHidCatalog.MouseConfigurationUsage, report, expectInput: true);
        }

        private Task SendKeyboardAsync(byte[] report)
        {
            return SendAsync(SurfaceHidCatalog.MouseKeyboardUsagePage, SurfaceHidCatalog.KeyboardConfigurationUsage, report, expectInput: true);
        }

        private async Task<T> ExchangeMouseAsync<T>(byte[] report, Func<byte[], T> parse)
        {
            var input = await ExchangeAsync(SurfaceHidCatalog.MouseKeyboardUsagePage, SurfaceHidCatalog.MouseConfigurationUsage, report).ConfigureAwait(true);
            return input == null ? default : parse(input);
        }

        private async Task<T> ExchangeKeyboardAsync<T>(byte[] report, Func<byte[], T> parse)
        {
            var input = await ExchangeAsync(SurfaceHidCatalog.MouseKeyboardUsagePage, SurfaceHidCatalog.KeyboardConfigurationUsage, report).ConfigureAwait(true);
            return input == null ? default : parse(input);
        }

        private async Task SendAsync(ushort usagePage, ushort usageId, byte[] report, bool expectInput)
        {
            await ExchangeAsync(usagePage, usageId, report, expectInput).ConfigureAwait(true);
        }

        private async Task<byte[]> ExchangeAsync(ushort usagePage, ushort usageId, byte[] report, bool expectInput = true)
        {
            var device = await OpenAsync(usagePage, usageId).ConfigureAwait(true);
            if (device == null)
            {
                throw new InvalidOperationException("Surface HID device was not found.");
            }

            using (device)
            {
                var completion = expectInput
                    ? new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously)
                    : null;
                if (completion != null)
                {
                    device.InputReportReceived += (sender, args) =>
                    {
                        try
                        {
                            var data = args.Report.Data;
                            var reader = DataReader.FromBuffer(data);
                            var bytes = new byte[data.Length];
                            reader.ReadBytes(bytes);
                            completion.TrySetResult(bytes);
                        }
                        catch (Exception exception)
                        {
                            completion.TrySetException(exception);
                        }
                    };
                }

                var feature = device.CreateFeatureReport();
                var buffer = new byte[feature.Data.Length];
                Array.Copy(report, buffer, Math.Min(report.Length, buffer.Length));
                feature.Data = buffer.AsBuffer();
                await device.SendFeatureReportAsync(feature).AsTask().ConfigureAwait(true);
                if (completion == null)
                {
                    return null;
                }

                var finished = await Task.WhenAny(completion.Task, Task.Delay(500)).ConfigureAwait(true);
                if (finished != completion.Task)
                {
                    throw new TimeoutException("Surface HID input report timed out.");
                }

                return await completion.Task.ConfigureAwait(true);
            }
        }

        private static async Task<HidDevice> OpenAsync(ushort usagePage, ushort usageId)
        {
            var selector = HidDevice.GetDeviceSelector(usagePage, usageId);
            var devices = await DeviceInformation.FindAllAsync(selector).AsTask().ConfigureAwait(true);
            var first = devices.FirstOrDefault();
            if (first == null)
            {
                return null;
            }

            return await HidDevice.FromIdAsync(first.Id, FileAccessMode.ReadWrite).AsTask().ConfigureAwait(true);
        }
    }
}
