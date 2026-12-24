using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Controls;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.Devices.Bluetooth;
using Windows.Media.Devices;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class DeviceDetailPage : Page
    {
        private void EnsureFindMapLoaded()
        {
            if (FindLocationMap == null)
            {
                FindName(nameof(FindLocationMap));
            }

            if (FindLocationTiles == null)
            {
                FindName(nameof(FindLocationTiles));
            }
        }

        private async System.Threading.Tasks.Task BindFindLocationPreviewAsync()
        {
            EnsureFindMapLoaded();
            if (FindLocationTiles == null || FindLocationPanel == null)
            {
                return;
            }

            var mapGeneration = ++_findMapGeneration;
            FindLocationTiles.Children.Clear();
            if (!_detail.HasLastLocation)
            {
                FindLocationPanel.Visibility = Visibility.Collapsed;
                FindLocationPlace.Text = string.Empty;
                _findMapWidth = 0;
                _findMapHeight = 0;
                return;
            }

            FindLocationPanel.Visibility = Visibility.Visible;
            FindLocationPlace.Text = _detail.LastLocationPlace;
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(
                FindLocationMap,
                UiCopy.Get(UiStringKeys.DeviceLastLocationMap));

            var width = FindLocationMap.ActualWidth > 1 ? (int)Math.Round(FindLocationMap.ActualWidth) : OsmTilePreview.DefaultWidth;
            var height = ResolveFindMapHeight();
            _findMapWidth = width;
            _findMapHeight = height;
            FindLocationMap.Height = height;
            FindLocationTiles.Height = height;
            FindLocationTiles.Clip = new RectangleGeometry
            {
                Rect = new Windows.Foundation.Rect(0, 0, width, height)
            };
            var frame = OsmTilePreview.Build(
                _detail.LastLocationLatitude.Value,
                _detail.LastLocationLongitude.Value,
                width,
                height);
            FindLocationTiles.Width = frame.Width;
            FindLocationTiles.Height = frame.Height;
            var generation = _loadGeneration;

            using (var http = new HttpClient())
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("NokiaGadgets/1.0 (UWP; location preview)");
                foreach (var tile in frame.Tiles)
                {
                    if (generation != _loadGeneration || mapGeneration != _findMapGeneration)
                    {
                        return;
                    }

                    byte[] bytes;
                    try
                    {
                        bytes = await http.GetByteArrayAsync(tile.Url);
                    }
                    catch (Exception ex) when (
                        ex is HttpRequestException
                        || ex is System.Threading.Tasks.TaskCanceledException
                        || ex is System.Runtime.InteropServices.COMException)
                    {
                        continue;
                    }

                    if (generation != _loadGeneration || mapGeneration != _findMapGeneration)
                    {
                        return;
                    }

                    var bitmap = new BitmapImage();
                    using (var stream = new InMemoryRandomAccessStream())
                    {
                        await stream.WriteAsync(bytes.AsBuffer());
                        stream.Seek(0);
                        await bitmap.SetSourceAsync(stream);
                    }

                    var image = new Image
                    {
                        Source = bitmap,
                        Width = OsmTilePreview.TileSize,
                        Height = OsmTilePreview.TileSize,
                        Stretch = Stretch.Fill
                    };
                    Canvas.SetLeft(image, tile.Left);
                    Canvas.SetTop(image, tile.Top);
                    FindLocationTiles.Children.Add(image);
                }
            }

            if (generation != _loadGeneration || mapGeneration != _findMapGeneration)
            {
                return;
            }

            var pin = CreateFindMapPin();
            Canvas.SetLeft(pin, frame.PinLeft - (FindMapPinLayout.OuterDiameter / 2d));
            Canvas.SetTop(pin, frame.PinTop - (FindMapPinLayout.OuterDiameter / 2d));
            FindLocationTiles.Children.Add(pin);
        }

        private FrameworkElement CreateFindMapPin()
        {
            var accent = new UISettings().GetColorValue(UIColorType.Accent);
            var pin = new Grid
            {
                Width = FindMapPinLayout.OuterDiameter,
                Height = FindMapPinLayout.OuterDiameter
            };
            pin.Children.Add(new Windows.UI.Xaml.Shapes.Ellipse
            {
                Width = FindMapPinLayout.OuterDiameter,
                Height = FindMapPinLayout.OuterDiameter,
                Fill = new SolidColorBrush(accent),
                Opacity = FindMapPinLayout.OuterOpacity,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            pin.Children.Add(new Windows.UI.Xaml.Shapes.Ellipse
            {
                Width = FindMapPinLayout.InnerDiameter,
                Height = FindMapPinLayout.InnerDiameter,
                Fill = new SolidColorBrush(Color.FromArgb(255, 0x1F, 0x1F, 0x1F)),
                Opacity = FindMapPinLayout.InnerOpacity,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            var iconKey = _viewModel == null ? null : _viewModel.Profile.IconKey;
            var kind = _viewModel == null ? AccessoryKind.Unknown : _viewModel.Profile.Kind;
            pin.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri(FindMapPinIcon.UriFor(iconKey, kind))),
                Width = FindMapPinLayout.ImageSize,
                Height = FindMapPinLayout.ImageSize,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            return pin;
        }

        private async void FindLocationMap_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            EnsureFindMapLoaded();
            if (!_detail.HasLastLocation || FindLocationPanel.Visibility != Visibility.Visible)
            {
                return;
            }

            var width = (int)Math.Round(e.NewSize.Width);
            var height = ResolveFindMapHeight();
            if (width <= 1 || (width == _findMapWidth && height == _findMapHeight))
            {
                return;
            }

            await BindFindLocationPreviewAsync();
        }

        private async void FindLocationMap_Tapped(object sender, TappedRoutedEventArgs e)
        {
            EnsureFindMapLoaded();
            if (!_detail.HasLastLocation)
            {
                return;
            }

            var uri = FindMapsUri.ToBingMapsUri(
                _detail.LastLocationLatitude.Value,
                _detail.LastLocationLongitude.Value,
                _detail.LastLocationPlace);
            await Launcher.LaunchUriAsync(new Uri(uri));
        }

        private int ResolveFindMapHeight()
        {
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            return OsmTilePreview.HeightFor(windowWidth);
        }

        private void ApplyFindMapHeight()
        {
            EnsureFindMapLoaded();
            if (FindLocationMap == null || FindLocationTiles == null)
            {
                return;
            }

            var height = ResolveFindMapHeight();
            FindLocationMap.Height = height;
            FindLocationTiles.Height = height;
        }

        private async void FindPlaySoundButton_Click(object sender, RoutedEventArgs e)
        {
            var pending = _detail.TogglePlaySoundAsync(TreasureTagPlaySoundSurface.Find);
            RefreshPlaySoundButtons();
            var status = await pending;
            FindStatusMessage.Text = status;
            InlineActionStatus.Text = status;
            RefreshPlaySoundButtons();
        }

        private IReadOnlyList<AccessoryAction> FindActionsForDisplay()
        {
            if (_viewModel == null)
            {
                return Array.Empty<AccessoryAction>();
            }

            if (!TreasureTagFindChrome.ShowsStandaloneAlertButtons(_viewModel.Profile.Kind))
            {
                return Array.Empty<AccessoryAction>();
            }

            return _viewModel.Experience.FindActions;
        }

        private void BindFindPlaySound()
        {
            if (_viewModel == null || !TreasureTagFindChrome.ShowsPlaySound(_viewModel.Profile.Kind))
            {
                FindPlaySoundPanel.Visibility = Visibility.Collapsed;
                return;
            }

            FindPlaySoundPanel.Visibility = Visibility.Visible;
            FindPlaySoundTitle.Text = UiCopy.Get(UiStringKeys.DevicePlaySound);
            FindPlaySoundDescription.Text = UiCopy.Get(UiStringKeys.DevicePlaySoundDescription);
            FindPlaySoundButton.IsEnabled = _viewModel.IsConnected;
            RefreshPlaySoundButtons();
        }

        private void BindActions(StackPanel panel, IReadOnlyList<AccessoryAction> actions, TextBlock status)
        {
            panel.Children.Clear();
            foreach (var action in actions)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var button = new Button
                {
                    Content = UiDeviceCopy.ActionTitleForId(action.Id, action.Title),
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                button.Click += async (sender, args) => status.Text = await _detail.RunActionAsync(action);
                var info = CreateGattInfoButton(UiGattCopy.Tooltip(action.ServiceUuid, action.CharacteristicUuid, action.WriteValue));
                Grid.SetColumn(info, 1);
                row.Children.Add(button);
                row.Children.Add(info);
                panel.Children.Add(row);
            }
        }
    }
}
