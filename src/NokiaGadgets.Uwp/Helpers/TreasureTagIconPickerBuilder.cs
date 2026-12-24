using System;
using System.Runtime.InteropServices.WindowsRuntime;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Storage.Streams;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class TreasureTagIconPickerBuilder
    {
        public static void Fill(
            Grid grid,
            TreasureTagReminderIconKind selected,
            byte[] customImage,
            RoutedEventHandler click)
        {
            if (grid == null)
            {
                return;
            }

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
                var button = CreateButton(kinds[index], selected, customImage, click);
                Grid.SetColumn(button, index % columns);
                Grid.SetRow(button, index / columns);
                grid.Children.Add(button);
            }
        }

        public static void ApplySquare(Grid grid)
        {
            if (grid == null || grid.ActualWidth <= 0)
            {
                return;
            }

            var side = TreasureTagIconPickerLayout.ButtonSide(
                grid.ActualWidth,
                grid.ActualHeight,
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

        public static async System.Threading.Tasks.Task<byte[]> PickCustomIconAsync()
        {
            try
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker
                {
                    SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.PicturesLibrary,
                    ViewMode = Windows.Storage.Pickers.PickerViewMode.Thumbnail
                };
                picker.FileTypeFilter.Add(".png");
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");
                FileOpenPickerHost.Initialize(picker);
                var file = await picker.PickSingleFileAsync();
                if (file == null)
                {
                    return null;
                }

                return await ReadPickedFileAsync(file);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static async System.Threading.Tasks.Task<byte[]> ReadPickedFileAsync(Windows.Storage.StorageFile file)
        {
            var local = await Windows.Storage.ApplicationData.Current.TemporaryFolder.CreateFileAsync(
                "treasure-tag-custom-pick" + file.FileType,
                Windows.Storage.CreationCollisionOption.ReplaceExisting);
            await file.CopyAndReplaceAsync(local);
            var buffer = await Windows.Storage.FileIO.ReadBufferAsync(local);
            return buffer.ToArray();
        }

        private static Button CreateButton(
            TreasureTagReminderIconKind kind,
            TreasureTagReminderIconKind selected,
            byte[] customImage,
            RoutedEventHandler click)
        {
            var isSelected = selected == kind;
            var opacity = TreasureTagIconPickerVisual.Opacity(isSelected);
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

            if (kind == TreasureTagReminderIconKind.Custom && customImage != null && customImage.Length > 0)
            {
                var image = new Image { Width = 40, Height = 40, Stretch = Stretch.UniformToFill, Opacity = opacity };
                button.Content = image;
                _ = SetCustomImageAsync(image, customImage);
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

            if (click != null)
            {
                button.Click += click;
            }

            return button;
        }

        private static async System.Threading.Tasks.Task SetCustomImageAsync(Image image, byte[] bytes)
        {
            try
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
            catch (Exception)
            {
            }
        }
    }
}
