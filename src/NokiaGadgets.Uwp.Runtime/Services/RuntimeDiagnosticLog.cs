using System;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class RuntimeDiagnosticLog
    {
        public const string FileName = "diagnostics.log";

        private static readonly object Gate = new();
        private static readonly DiagnosticLog Buffer = new DiagnosticLog();
        private static bool _loaded;

        public static event Action Changed
        {
            add { Buffer.Changed += value; }
            remove { Buffer.Changed -= value; }
        }

        public static string Snapshot()
        {
            EnsureLoaded();
            return Buffer.Snapshot();
        }

        public static void Write(string source, string message)
        {
            try
            {
                EnsureLoaded();
                Buffer.Write(source, message);
                Persist();
            }
            catch (Exception)
            {
            }
        }

        public static void Write(string source, Exception exception)
        {
            if (exception == null)
            {
                Write(source, "exception=<null>");
                return;
            }

            Write(
                source,
                exception.GetType().FullName + " hr=0x" + exception.HResult.ToString("X8") + " " + exception.Message);
        }

        public static void Clear()
        {
            try
            {
                EnsureLoaded();
                Buffer.Clear();
                Persist();
            }
            catch (Exception)
            {
            }
        }

        public static string FormatBytes(byte[] payload)
        {
            return DiagnosticLog.FormatBytes(payload);
        }

        private static void EnsureLoaded()
        {
            lock (Gate)
            {
                if (_loaded)
                {
                    return;
                }

                _loaded = true;
                try
                {
                    var path = FilePath();
                    if (File.Exists(path))
                    {
                        Buffer.Load(File.ReadAllText(path));
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        private static void Persist()
        {
            lock (Gate)
            {
                File.WriteAllText(FilePath(), Buffer.Snapshot());
            }
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, FileName);
        }
    }
}
