using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class DebugPage : Page
    {
        public DebugPage()
        {
            ViewModel = App.Services.GetRequiredService<DebugViewModel>();
            InitializeComponent();
            DataContext = ViewModel;
            ViewModel.SaveRequested += ViewModel_SaveRequested;
            RuntimeDiagnosticLog.Changed += RuntimeDiagnosticLog_Changed;
        }

        public DebugViewModel ViewModel { get; }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ViewModel.Activate();
            ApplyDebugLayout();
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyDebugLayout();
        }

        private void ApplyDebugLayout()
        {
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var pagePadding = ContentLayout.ResolvePageHorizontalPadding(windowWidth);
            var screenPadding = ContentLayout.ResolveScreenHorizontalPadding(windowWidth);
            DebugRoot.Padding = new Thickness(pagePadding, 16, pagePadding, 24);
            ContentColumn.Padding = new Thickness(screenPadding, 0, screenPadding, 0);
            CenteredContent.Apply(this, ContentColumn, ContentLayout.ResolveCenteredContentPadding(windowWidth));
            ApplyActionButtonLayout(windowWidth);
        }

        private void ApplyActionButtonLayout(double windowWidth)
        {
            var stackButtons = SettingsLayout.StacksControlBelowCopy(windowWidth);
            if (stackButtons)
            {
                ActionButtons.Orientation = Orientation.Vertical;
                SaveLogButton.HorizontalAlignment = HorizontalAlignment.Stretch;
                ClearLogButton.HorizontalAlignment = HorizontalAlignment.Stretch;
                SaveLogButton.Margin = new Thickness(0, 0, 0, 8);
                ClearLogButton.Margin = new Thickness(0);
                return;
            }

            ActionButtons.Orientation = Orientation.Horizontal;
            SaveLogButton.HorizontalAlignment = HorizontalAlignment.Left;
            ClearLogButton.HorizontalAlignment = HorizontalAlignment.Left;
            SaveLogButton.Margin = new Thickness(0, 0, 8, 0);
            ClearLogButton.Margin = new Thickness(0);
        }

        private async void ViewModel_SaveRequested(object sender, EventArgs e)
        {
            try
            {
                var picker = new FileSavePicker();
                picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                picker.FileTypeChoices.Add("Text File", new List<string> { ".txt" });
                picker.SuggestedFileName = "nokia-gadgets-debug-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                var file = await picker.PickSaveFileAsync();
                if (file == null)
                {
                    return;
                }

                await FileIO.WriteTextAsync(file, ViewModel.ExportText());
                ViewModel.ReportSaved(file.Path);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("debug-save", exception);
                ViewModel.ReportSaveFailed(exception.Message);
            }
        }

        private void RuntimeDiagnosticLog_Changed()
        {
            var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Low, () => ViewModel.Refresh());
        }
    }
}
