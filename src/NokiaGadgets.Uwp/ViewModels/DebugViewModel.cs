using System;
using System.Windows.Input;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class DebugViewModel : Observable
    {
        private string _logText = string.Empty;
        private string _statusText = string.Empty;

        public DebugViewModel()
        {
            SaveLogCommand = new RelayCommand(() => SaveRequested?.Invoke(this, EventArgs.Empty));
            ClearLogCommand = new RelayCommand(Clear);
        }

        public event EventHandler SaveRequested;

        public string Title => UiCopy.Get(UiStringKeys.DebugTitle);

        public string LoggingTitle => UiCopy.Get(UiStringKeys.DebugLoggingTitle);

        public string LoggingDescription => UiCopy.Get(UiStringKeys.DebugLoggingDescription);

        public string SaveLogText => UiCopy.Get(UiStringKeys.DebugSaveLog);

        public string ClearLogText => UiCopy.Get(UiStringKeys.DebugClearLog);

        public string LogText
        {
            get => string.IsNullOrEmpty(_logText) ? UiCopy.Get(UiStringKeys.DebugEmpty) : _logText;
            private set => Set(ref _logText, value ?? string.Empty);
        }

        public string StatusText
        {
            get => _statusText;
            private set => Set(ref _statusText, value ?? string.Empty);
        }

        public ICommand SaveLogCommand { get; }

        public ICommand ClearLogCommand { get; }

        public void Activate()
        {
            Refresh();
        }

        public void Refresh()
        {
            LogText = RuntimeDiagnosticLog.Snapshot();
        }

        public string ExportText()
        {
            var snapshot = RuntimeDiagnosticLog.Snapshot();
            return string.IsNullOrEmpty(snapshot) ? UiCopy.Get(UiStringKeys.DebugEmpty) : snapshot;
        }

        public void ReportSaved(string path)
        {
            StatusText = UiCopy.Format(UiStringKeys.DebugSaved, path ?? string.Empty);
        }

        public void ReportSaveFailed(string message)
        {
            StatusText = UiCopy.Format(UiStringKeys.DebugSaveFailed, message ?? string.Empty);
        }

        private void Clear()
        {
            RuntimeDiagnosticLog.Clear();
            StatusText = string.Empty;
            Refresh();
        }
    }
}
