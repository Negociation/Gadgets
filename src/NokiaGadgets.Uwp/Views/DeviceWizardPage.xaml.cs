using System;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class DeviceWizardPage : Page
    {
        private bool _pinsImageToScreenCorner;
        private double _imageBottomMargin;

        public string AccentHex => ViewModel.AccentHex;

        public DeviceWizardPage()
        {
            InitializeComponent();
            ViewModel = App.Services.GetRequiredService<WizardPageViewModel>();
            DataContext = ViewModel;
            CompactBackButton.Content = UiCopy.Get(UiStringKeys.WizardPrevious);
            ExtendedBackButton.Content = UiCopy.Get(UiStringKeys.WizardPrevious);
        }

        public WizardPageViewModel ViewModel { get; }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (!await ViewModel.ActivateAsync(e.Parameter as string))
            {
                return;
            }

            CompactTitle.Text = UiWizardCopy.Title();
            ExtendedTitle.Text = UiWizardCopy.Title();
            CompactGreeting.Text = UiWizardCopy.Greeting(ViewModel.Wizard);
            ExtendedGreeting.Text = UiWizardCopy.Greeting(ViewModel.Wizard);
            CompactNameBox.Text = ViewModel.Wizard.DeviceName;
            ExtendedNameBox.Text = ViewModel.Wizard.DeviceName;
            ApplyLayout();
            ApplyWizardScrollHosts();
            BindStep();
            QueuePinnedImageInset();
            var initialize = ViewModel.Busy.RunAsync(WizardBusyTarget.Initialize, () => { });
            BindBusy();
            await initialize;
            BindBusy();
            ApplyWizardChrome();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Window.Current.SetTitleBar(TitleBarDragRegion);
            ApplyWizardChrome();
        }

        private void ApplyWizardChrome()
        {
            RootShellChrome.ApplyWizard(this, AccentHex);
            var accent = RootShellChrome.ParseAccent(AccentHex);
            var lightBackground = ((0.2126 * accent.R) + (0.7152 * accent.G) + (0.0722 * accent.B)) / 255.0 > 0.6;
            TitleBarBackIcon.Foreground = new SolidColorBrush(lightBackground ? Colors.Black : Colors.White);
        }

        private void TitleBarBackButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.Leave();
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyLayout();
            ApplyWizardScrollHosts();
        }

        private void WizardScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyWizardScrollHosts();
        }

        private void ApplyWizardScrollHosts()
        {
            if (CompactContentScroll != null && CompactContentHost != null)
            {
                CompactContentHost.MinHeight = CompactContentScroll.ActualHeight;
            }

            if (ExtendedFormScroll != null && ExtendedFormHost != null)
            {
                ExtendedFormHost.MinHeight = ExtendedFormScroll.ActualHeight;
            }
        }

        private void ApplyLayout()
        {
            var layout = WizardLayout.For(ViewModel.Kind, Window.Current.Bounds.Width);
            CompactLayout.Visibility = layout.IsExtended ? Visibility.Collapsed : Visibility.Visible;
            ExtendedLayout.Visibility = layout.IsExtended ? Visibility.Visible : Visibility.Collapsed;
            CompactImage.Margin = new Thickness(0, 16, 0, layout.ImageBottomMargin);
            if (!layout.IsExtended)
            {
                CenteredContent.Apply(this, CompactLayout, 0);
                BindBusy();
                ApplySquareIconButtons();
                ApplyWizardScrollHosts();
                return;
            }

            Grid.SetColumn(ExtendedImage, layout.ImageColumn);
            Grid.SetColumn(ExtendedFormPanel, layout.TextColumn);
            ApplyExtendedImagePlacement(layout);
            BindBusy();
            ApplySquareIconButtons();
            ApplyWizardScrollHosts();
        }

        private void ApplyExtendedImagePlacement(WizardLayoutPlan layout)
        {
            _pinsImageToScreenCorner = layout.PinsImageToScreenCorner;
            _imageBottomMargin = layout.ImageBottomMargin;
            if (layout.PinsImageToScreenCorner)
            {
                ExtendedLayout.Padding = new Thickness(0, 24, 40, 0);
                Grid.SetRowSpan(ExtendedImage, 2);
                ExtendedImage.HorizontalAlignment = HorizontalAlignment.Left;
                ExtendedImage.VerticalAlignment = VerticalAlignment.Bottom;
                ExtendedTextPanel.Margin = new Thickness(24, 0, 0, 24);
                ExtendedButtonRow.Margin = new Thickness(40, 24, 40, 24);
                ExtendedBackButton.HorizontalAlignment = HorizontalAlignment.Right;
                ExtendedBackButton.Margin = new Thickness(0, 0, 136, 0);
                ApplyPinnedImageInset();
                return;
            }

            ExtendedLayout.Padding = new Thickness(40, 24, 40, 24);
            Grid.SetRowSpan(ExtendedImage, 1);
            ExtendedImage.RenderTransform = null;
            ExtendedTextPanel.Margin = new Thickness(24, 0, 0, 0);
            ExtendedButtonRow.Margin = new Thickness(0, 24, 0, 0);
            ExtendedBackButton.HorizontalAlignment = HorizontalAlignment.Left;
            ExtendedBackButton.Margin = new Thickness(0);
            if (layout.CentersSideImage)
            {
                ExtendedImage.HorizontalAlignment = HorizontalAlignment.Center;
                ExtendedImage.VerticalAlignment = VerticalAlignment.Center;
                ExtendedImage.MaxWidth = layout.SideImageMaxSize;
                ExtendedImage.MaxHeight = layout.SideImageMaxSize;
                ExtendedImage.Margin = new Thickness(0, 0, 24, 0);
                return;
            }

            ExtendedImage.MaxWidth = double.PositiveInfinity;
            ExtendedImage.MaxHeight = double.PositiveInfinity;
            ExtendedImage.HorizontalAlignment = HorizontalAlignment.Center;
            ExtendedImage.VerticalAlignment = VerticalAlignment.Center;
            ExtendedImage.Margin = new Thickness(0, 0, 24, 0);
        }

        private void ExtendedImage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyPinnedImageInset();
        }

        private void ApplyPinnedImageInset()
        {
            if (!_pinsImageToScreenCorner)
            {
                return;
            }

            ExtendedImage.RenderTransform = null;
            ExtendedImage.Margin = new Thickness(0, 0, 0, _imageBottomMargin);
        }

        private void BindStep()
        {
            if (ViewModel.Wizard == null)
            {
                return;
            }

            var step = ViewModel.Wizard.CurrentStep;
            CompactTip.Text = UiWizardCopy.Tip(ViewModel.Wizard);
            ExtendedTip.Text = UiWizardCopy.Tip(ViewModel.Wizard);
            CompactNameBox.Visibility = step.ShowsNameEditor ? Visibility.Visible : Visibility.Collapsed;
            ExtendedNameBox.Visibility = step.ShowsNameEditor ? Visibility.Visible : Visibility.Collapsed;
            var image = ResolveImage(step.ImageKey);
            CompactImage.Source = image;
            ExtendedImage.Source = image;
            ApplyCompactTutorialImage(step.ShowsIconPicker);
            CompactBackButton.Visibility = ViewModel.Wizard.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
            ExtendedBackButton.Visibility = ViewModel.Wizard.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
            CompactNextButton.Content = UiWizardCopy.NextTitle(ViewModel.Wizard);
            ExtendedNextButton.Content = UiWizardCopy.NextTitle(ViewModel.Wizard);
            CompactNameBox.Text = ViewModel.Wizard.DeviceName;
            ExtendedNameBox.Text = ViewModel.Wizard.DeviceName;
            BindIconPicker();
            BindBusy();
            QueuePinnedImageInset();
        }

        private void BindBusy()
        {
            var busy = ViewModel.Busy.IsBusy;
            var textVisibility = busy ? Visibility.Collapsed : Visibility.Visible;
            CompactHeader.Visibility = textVisibility;
            CompactTip.Visibility = textVisibility;
            ExtendedTextPanel.Visibility = textVisibility;
            CompactButtonRow.Visibility = textVisibility;
            ExtendedButtonRow.Visibility = textVisibility;
            if (!busy && ViewModel.Wizard != null)
            {
                CompactNameBox.Visibility = ViewModel.Wizard.CurrentStep.ShowsNameEditor ? Visibility.Visible : Visibility.Collapsed;
                ApplyCompactTutorialImage(ViewModel.Wizard.CurrentStep.ShowsIconPicker);
            }
            else
            {
                CompactNameBox.Visibility = Visibility.Collapsed;
            }

            ApplyIconPickerVisibility();
            if (!busy
                && ViewModel.Wizard != null
                && TreasureTagWizardStepChrome.ShowsCompactIconPicker(ViewModel.Wizard.CurrentStep.ShowsIconPicker, busy))
            {
                ApplySquareIconButtons();
            }

            BindBusyRing(busy);
        }

        private void ApplyCompactTutorialImage(bool showsIconPicker)
        {
            CompactImage.MaxWidth = TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxWidth(ViewModel.Kind);
            CompactImage.MaxHeight = TreasureTagWizardStepChrome.ResolveCompactTutorialImageMaxHeight(ViewModel.Kind);
            CompactImage.Visibility = TreasureTagWizardStepChrome.ShowsCompactTutorialImage(showsIconPicker)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void EnsureIconPickerLoaded()
        {
            if (CompactIconPickerHost == null)
            {
                FindName(nameof(CompactIconPickerHost));
            }

            if (ExtendedIconPickerHost == null)
            {
                FindName(nameof(ExtendedIconPickerHost));
            }

            if (CompactIconGrid == null)
            {
                FindName(nameof(CompactIconGrid));
            }

            if (ExtendedIconGrid == null)
            {
                FindName(nameof(ExtendedIconGrid));
            }
        }

        private void BindIconPicker()
        {
            EnsureIconPickerLoaded();
            ApplyIconPickerVisibility();
            var show = ViewModel.Wizard != null && ViewModel.Wizard.CurrentStep.ShowsIconPicker;
            if (!show)
            {
                return;
            }

            FillIconGrid(CompactIconGrid);
            FillIconGrid(ExtendedIconGrid);
            ApplySquareIconButtons();
        }

        private void ApplyIconPickerVisibility()
        {
            EnsureIconPickerLoaded();
            var showsIconPicker = ViewModel.Wizard != null && ViewModel.Wizard.CurrentStep.ShowsIconPicker;
            var show = TreasureTagWizardStepChrome.ShowsCompactIconPicker(showsIconPicker, ViewModel.Busy.IsBusy);
            CompactIconPickerHost.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            ExtendedIconPickerHost.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            CompactIconPickerHost.Background = new SolidColorBrush(
                TreasureTagWizardStepChrome.CompactIconPickerBackground(showsIconPicker) == "Transparent"
                    ? Colors.Transparent
                    : Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
        }

        private void FillIconGrid(Grid grid)
        {
            grid.Children.Clear();
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            var columns = TreasureTagIconPickerLayout.Columns;
            for (var column = 0; column < columns; column++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            var kinds = TreasureTagReminderIconCatalog.PickerKinds;
            var rows = (kinds.Count + columns - 1) / columns;
            for (var row = 0; row < rows; row++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            for (var index = 0; index < kinds.Count; index++)
            {
                var kind = kinds[index];
                var button = CreateIconButton(kind);
                Grid.SetColumn(button, index % columns);
                Grid.SetRow(button, index / columns);
                grid.Children.Add(button);
            }

            grid.SizeChanged -= IconGrid_SizeChanged;
            grid.SizeChanged += IconGrid_SizeChanged;
        }

        private void IconGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplySquareIconButtons();
        }

        private void ApplySquareIconButtons()
        {
            EnsureIconPickerLoaded();
            ApplySquareIconButtons(CompactIconGrid);
            ApplySquareIconButtons(ExtendedIconGrid);
        }

        private static void ApplySquareIconButtons(Grid grid)
        {
            if (grid == null || grid.ActualWidth <= 0)
            {
                return;
            }

            var side = TreasureTagIconPickerLayout.ButtonSide(
                grid.ActualWidth,
                0,
                TreasureTagReminderIconCatalog.PickerKinds.Count);
            foreach (var child in grid.Children)
            {
                var button = child as Button;
                if (button == null)
                {
                    continue;
                }

                button.Width = side;
                button.Height = side;
                var iconSide = Math.Max(24, side * 0.46);
                var image = button.Content as Image;
                if (image != null)
                {
                    image.Width = iconSide;
                    image.Height = iconSide;
                }

                var glyph = button.Content as TextBlock;
                if (glyph != null)
                {
                    glyph.FontSize = iconSide * 0.7;
                }
            }
        }

        private Button CreateIconButton(TreasureTagReminderIconKind kind)
        {
            var selected = ViewModel.ReminderKind == kind;
            var opacity = TreasureTagIconPickerVisual.Opacity(selected);
            var button = new Button
            {
                Margin = new Thickness(TreasureTagIconPickerLayout.ButtonMargin),
                Padding = new Thickness(8),
                MinWidth = 0,
                MinHeight = 0,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Colors.Transparent),
                BorderBrush = new SolidColorBrush(Colors.Transparent),
                BorderThickness = new Thickness(0),
                Tag = kind
            };
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(button, UiTreasureTagCopy.Label(kind));
            ToolTipService.SetToolTip(button, UiTreasureTagCopy.Label(kind));

            if (kind == TreasureTagReminderIconKind.Custom && ViewModel.CustomReminderImage != null && ViewModel.CustomReminderImage.Length > 0)
            {
                var image = new Image { Width = 40, Height = 40, Stretch = Stretch.UniformToFill, Opacity = opacity };
                button.Content = image;
                _ = SetCustomImageAsync(image, ViewModel.CustomReminderImage);
            }
            else if (kind == TreasureTagReminderIconKind.Custom)
            {
                button.Content = new TextBlock
                {
                    Text = "\uE710",
                    FontFamily = (FontFamily)Application.Current.Resources["IconFont"],
                    FontSize = 28,
                    Foreground = new SolidColorBrush(Colors.White),
                    Opacity = opacity,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else
            {
                button.Content = new Image
                {
                    Width = 40,
                    Height = 40,
                    Stretch = Stretch.Uniform,
                    Opacity = opacity,
                    Source = new BitmapImage(new Uri("ms-appx:///Assets/TreasureTag/List/" + TreasureTagIconPickerVisual.AssetName(kind) + ".png"))
                };
            }

            button.Click += IconButton_Click;
            return button;
        }

        private async void IconButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null || !(button.Tag is TreasureTagReminderIconKind))
            {
                return;
            }

            var kind = (TreasureTagReminderIconKind)button.Tag;
            try
            {
                if (kind == TreasureTagReminderIconKind.Custom)
                {
                    ViewModel.BeginCustomIconPick();
                    BindIconPicker();
                    var uploaded = await TreasureTagIconPickerBuilder.PickCustomIconAsync();
                    if (uploaded == null)
                    {
                        ViewModel.CancelCustomIconPick();
                        BindIconPicker();
                        return;
                    }

                    await ViewModel.SelectReminderIconAsync(kind, uploaded);
                    BindIconPicker();
                    return;
                }

                await ViewModel.SelectReminderIconAsync(kind);
                BindIconPicker();
            }
            catch (Exception)
            {
                ViewModel.CancelCustomIconPick();
                BindIconPicker();
            }
        }

        private static async System.Threading.Tasks.Task<byte[]> PickCustomIconAsync()
        {
            var picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                ViewMode = PickerViewMode.Thumbnail
            };
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            var file = await picker.PickSingleFileAsync();
            if (file == null)
            {
                return null;
            }

            var buffer = await FileIO.ReadBufferAsync(file);
            return buffer.ToArray();
        }

        private static async System.Threading.Tasks.Task SetCustomImageAsync(Image image, byte[] bytes)
        {
            using (var stream = new InMemoryRandomAccessStream())
            {
                await stream.WriteAsync(bytes.AsBuffer());
                stream.Seek(0);
                var bitmap = new BitmapImage();
                await bitmap.SetSourceAsync(stream);
                image.Source = bitmap;
            }
        }

        private void BindBusyRing(bool busy)
        {
            var placement = WizardBusyLayout.PlacementFor(Window.Current.Bounds.Width);
            var isExtended = ExtendedLayout.Visibility == Visibility.Visible;
            var showBelowIcon = busy && placement == WizardBusyRingPlacement.BelowIcon;
            var showCompactRight = busy
                && placement == WizardBusyRingPlacement.RightForm
                && !isExtended;
            var showExtendedRight = busy
                && placement == WizardBusyRingPlacement.RightForm
                && isExtended;

            CompactBusyBelowRing.Margin = new Thickness(0, WizardBusyLayout.CompactBusyRingTopMargin(ViewModel.Kind), 0, 0);
            CompactBusyBelowRing.Visibility = showBelowIcon ? Visibility.Visible : Visibility.Collapsed;
            CompactBusyBelowRing.IsActive = showBelowIcon;
            CompactBusyRightHost.Visibility = showCompactRight ? Visibility.Visible : Visibility.Collapsed;
            CompactBusyRightRing.IsActive = showCompactRight;
            ExtendedBusyRing.Visibility = showExtendedRight ? Visibility.Visible : Visibility.Collapsed;
            ExtendedBusyRing.IsActive = showExtendedRight;
        }

        private void QueuePinnedImageInset()
        {
            ApplyPinnedImageInset();
            _ = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, ApplyPinnedImageInset);
        }

        private ImageSource ResolveImage(string imageKey)
        {
            return new BitmapImage(new Uri("ms-appx:///Assets/Oobe/" + imageKey + ".png"));
        }

        private void NameBox_LostFocus(object sender, RoutedEventArgs e)
        {
            var box = sender as TextBox;
            if (box == null || ViewModel.Wizard == null)
            {
                return;
            }

            ViewModel.SetName(box.Text);
            CompactNameBox.Text = ViewModel.Wizard.DeviceName;
            ExtendedNameBox.Text = ViewModel.Wizard.DeviceName;
        }

        public bool TryHandleBack()
        {
            if (ViewModel.Wizard != null && ViewModel.Wizard.CanGoBack)
            {
                BackButton_Click(this, new RoutedEventArgs());
                return true;
            }

            if (ViewModel.Busy.IsBusy)
            {
                return true;
            }

            ViewModel.Leave();
            return true;
        }

        private async void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.Wizard == null || !ViewModel.Busy.CanExecute(null))
            {
                return;
            }

            try
            {
                var run = ViewModel.Busy.RunAsync(WizardBusyTarget.Back, () =>
                {
                    ViewModel.GoBack();
                    BindStep();
                });
                BindBusy();
                await run;
                BindBusy();
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DeviceWizardPage.BackButton_Click", exception);
            }
        }

        private async void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.Wizard == null || !ViewModel.Busy.CanExecute(null))
            {
                return;
            }

            var completed = false;
            var run = ViewModel.Busy.RunAsync(WizardBusyTarget.Next, () =>
            {
                completed = ViewModel.GoNext();
                if (!completed)
                {
                    BindStep();
                }
            });
            BindBusy();
            await run;
            BindBusy();
            if (!completed)
            {
                return;
            }

            await ViewModel.CompleteAsync();
            ViewModel.OpenDeviceAfterComplete();
        }
    }
}