using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Controls;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class DialogService : IDialogService
    {
        public async Task ShowMessageAsync(string title, string content, string closeButtonText)
        {
            try
            {
                var dialog = new GadgetContentDialog
                {
                    Title = title,
                    Content = content,
                    CloseButtonText = closeButtonText
                };
                GadgetDialogChrome.PrepareForShow(dialog);
                await dialog.ShowAsync();
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DialogService.ShowMessage", exception);
            }
        }

        public async Task ShowExclusionDetailsAsync(ExclusionAppViewModel app)
        {
            if (app == null)
            {
                return;
            }

            try
            {
                var panel = new StackPanel();
                panel.Children.Add(CreateExclusionTile(app));

                panel.Children.Add(CreateLine(UiCopy.Get(UiStringKeys.DeviceExclusionDialogPackage), app.AppId));
                panel.Children.Add(CreateLine(UiCopy.Get(UiStringKeys.DeviceExclusionDialogStatus), app.StatusText));
                if (app.ShowsBlockedSince)
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = app.BlockedSinceText,
                        TextWrapping = TextWrapping.Wrap,
                        Opacity = 0.85
                    });
                }

                var dialog = new GadgetContentDialog
                {
                    Title = app.DisplayName,
                    Content = panel,
                    CloseButtonText = UiCopy.Get(UiStringKeys.DeviceExclusionDialogClose)
                };
                GadgetDialogChrome.PrepareForShow(dialog);
                await dialog.ShowAsync();
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DialogService.ShowExclusionDetails", exception);
            }
        }

        public async Task ShowDeviceDetailsAsync(DeviceListingDetailsViewModel details)
        {
            if (details == null)
            {
                return;
            }

            try
            {
                var panel = new DeviceListingDetailsPanel
                {
                    DataContext = details
                };
                var dialog = new GadgetContentDialog
                {
                    Title = UiCopy.Get(UiStringKeys.ListingDetails),
                    Content = panel,
                    CloseButtonText = UiCopy.Get(UiStringKeys.ListingDetailsClose),
                    DataContext = details
                };
                GadgetDialogChrome.PrepareForShow(dialog);
                await dialog.ShowAsync();
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DialogService.ShowDeviceDetails", exception);
            }
        }

        public async Task<bool> ConfirmBluetoothOffAsync()
        {
            try
            {
                var dialog = new GadgetContentDialog
                {
                    Title = UiCopy.Get(UiStringKeys.BluetoothOffDialogTitle),
                    Content = UiCopy.Get(UiStringKeys.BluetoothOffDialogMessage),
                    PrimaryButtonText = UiCopy.Get(UiStringKeys.BluetoothTurnOn),
                    CloseButtonText = UiCopy.Get(UiStringKeys.BluetoothOffDialogClose)
                };
                GadgetDialogChrome.PrepareForShow(dialog);
                return await dialog.ShowAsync() == ContentDialogResult.Primary;
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DialogService.ConfirmBluetoothOff", exception);
                return false;
            }
        }

        private static Border CreateExclusionTile(ExclusionAppViewModel app)
        {
            var tile = new Border
            {
                Width = ExclusionAppTile.Size,
                Height = ExclusionAppTile.Size,
                Background = (Brush)Application.Current.Resources["SystemControlBackgroundAccentBrush"],
                CornerRadius = new CornerRadius(ExclusionAppTile.CornerRadius),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 12)
            };

            if (app.HasIcon)
            {
                tile.Child = new Image
                {
                    Source = app.Icon,
                    Width = ExclusionAppTile.IconSize,
                    Height = ExclusionAppTile.IconSize,
                    Stretch = Stretch.UniformToFill,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                return tile;
            }

            tile.Child = new FontIcon
            {
                Glyph = "\uE71D",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 20,
                Foreground = new SolidColorBrush(Windows.UI.Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            return tile;
        }

        private static StackPanel CreateLine(string label, string value)
        {
            var line = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            line.Children.Add(new TextBlock
            {
                Text = label,
                Opacity = 0.7
            });
            line.Children.Add(new TextBlock
            {
                Text = value ?? string.Empty,
                TextWrapping = TextWrapping.Wrap,
                FontWeight = Windows.UI.Text.FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 0)
            });
            return line;
        }
    }
}
