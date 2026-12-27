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
        private const int MaxAppendedCharacters = DiagnosticLog.DefaultMaxCharacters * 2;
        private static bool _loaded;
        private static int _fileCharacters;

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
                lock (Gate)
                {
                    EnsureLoaded();
                    var line = Buffer.WriteAndGetLine(source, message);
                    if (_fileCharacters + line.Length + 1 > MaxAppendedCharacters)
                    {
                        Persist();
                        return;
                    }

                    var entry = (_fileCharacters > 0 ? "\n" : string.Empty) + line;
                    File.AppendAllText(FilePath(), entry);
                    _fileCharacters += entry.Length;
                }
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
                lock (Gate)
                {
                    EnsureLoaded();
                    Buffer.Clear();
                    Persist();
                }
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
                        var text = File.ReadAllText(path);
                        Buffer.Load(text);
                        _fileCharacters = text.Length;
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
                var snapshot = Buffer.Snapshot();
                File.WriteAllText(FilePath(), snapshot);
                _fileCharacters = snapshot.Length;
            }
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, FileName);
        }
    }
}
