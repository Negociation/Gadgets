using System;
using System.IO;
using System.Text;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class RuntimeExceptionLog
    {
        public static void Write(string source, Exception exception)
        {
            try
            {
                var builder = new StringBuilder();
                builder.AppendLine("[" + DateTime.UtcNow.ToString("O") + "] " + source);
                AppendException(builder, exception, 0);
                File.AppendAllText(
                    Path.Combine(ApplicationData.Current.LocalFolder.Path, "unhandled-errors.log"),
                    builder + Environment.NewLine);
                RuntimeDiagnosticLog.Write(source, exception);
            }
            catch (Exception)
            {
            }
        }

        private static void AppendException(StringBuilder builder, Exception exception, int innerLevel)
        {
            if (exception == null)
            {
                builder.AppendLine("Exception: <null>");
                return;
            }

            var prefix = innerLevel == 0 ? string.Empty : "InnerException[" + innerLevel + "] ";
            builder.AppendLine(prefix + "Type: " + exception.GetType().FullName);
            builder.AppendLine(prefix + "HRESULT: 0x" + exception.HResult.ToString("X8"));
            builder.AppendLine(prefix + "Message: " + exception.Message);
            builder.AppendLine(prefix + "StackTrace: " + (exception.StackTrace ?? "<none>"));
            if (exception.InnerException != null)
            {
                AppendException(builder, exception.InnerException, innerLevel + 1);
            }
        }
    }
}
