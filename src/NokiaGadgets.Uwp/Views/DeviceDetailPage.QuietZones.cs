using System;
using System.Collections.Generic;
using System.Linq;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Controls;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class DeviceDetailPage : Page
    {
        private readonly WinRtQuietZoneStore _quietZones = new WinRtQuietZoneStore();
        private readonly HashSet<string> _pendingQuietZoneSsids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _addingQuietZones;

        private void BindQuietZoneCard(CustomizeOptionCard card, CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null || viewModel.Option.Id != TreasureTagAlertPolicy.QuietZoneOptionId)
            {
                return;
            }

            var marked = _quietZones.Load(_address);
            var panel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            panel.Children.Add(new TextBlock
            {
                Text = QuietZoneStatusCopy(marked),
                Opacity = 0.8,
                TextWrapping = TextWrapping.Wrap
            });

            if (QuietZonePolicy.ShouldSilence(viewModel.IsOn, WinRtWifiNetworkService.Shared.CurrentSsid, marked))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = UiCopy.Get(UiStringKeys.QuietZoneInZone),
                    Opacity = 0.75,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 6, 0, 0)
                });
            }

            if (viewModel.IsOn)
            {
                var edit = new HyperlinkButton
                {
                    Content = UiCopy.Get(UiStringKeys.QuietZoneEdit),
                    Padding = new Thickness(0),
                    Margin = new Thickness(0, 8, 0, 0)
                };
                edit.Click += async (sender, args) => await ShowQuietZoneSectionAsync().ConfigureAwait(true);
                panel.Children.Add(edit);
            }

            card.ExtraContent.Content = panel;
            card.ExtraContent.Visibility = Visibility.Visible;
        }

        private async System.Threading.Tasks.Task ShowQuietZoneSectionAsync()
        {
            _showingSection = true;
            _addingQuietZones = false;
            OverviewPane.Visibility = Visibility.Collapsed;
            SectionPane.Visibility = Visibility.Visible;
            SectionTitle.Text = UiCopy.Get(UiStringKeys.CustomizeQuietZone);
            FindSection.Visibility = Visibility.Collapsed;
            CustomizeSection.Visibility = Visibility.Collapsed;
            ExclusionSection.Visibility = Visibility.Collapsed;
            AddQuietZoneSection.Visibility = Visibility.Collapsed;
            QuietZoneSection.Visibility = Visibility.Visible;
            QuietZoneHelpText.Text = UiCopy.Get(UiStringKeys.QuietZoneHelp);
            QuietZoneAddButton.Content = UiCopy.Get(UiStringKeys.QuietZoneAdd);
            BindQuietZoneList();
            ApplyCompactBarChrome();
            ApplyScrollState(DeviceHeroScroll.ForSection());
            CompactBar.UpdateLayout();
            ApplySectionScrollPadding();
            SectionScroll.ChangeView(null, 0, null, true);
            await System.Threading.Tasks.Task.CompletedTask;
        }

        private void BindQuietZoneList()
        {
            QuietZonePanel.Children.Clear();
            WinRtWifiNetworkService.Shared.RefreshCurrentSsid();
            var marked = _quietZones.Load(_address);
            QuietZoneStatusText.Text = QuietZoneStatusCopy(marked);
            if (marked.Count == 0)
            {
                return;
            }

            foreach (var ssid in marked)
            {
                QuietZonePanel.Children.Add(CreateQuietZoneRow(ssid, marked));
            }
        }

        private FrameworkElement CreateQuietZoneRow(string ssid, IReadOnlyList<string> marked)
        {
            var connected = string.Equals(ssid, WinRtWifiNetworkService.Shared.CurrentSsid, StringComparison.OrdinalIgnoreCase);
            var row = new Grid
            {
                Margin = new Thickness(0, 0, 0, 8),
                Background = (Brush)Application.Current.Resources["SettingsSurfaceBrush"],
                Padding = new Thickness(16, 12, 16, 12)
            };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(new TextBlock
            {
                Text = ssid,
                FontSize = 16,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = connected ? 1 : 0.75
            });
            var remove = new Button
            {
                Content = new FontIcon
                {
                    Glyph = "\uE74D",
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 16
                },
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Windows.UI.Colors.Transparent),
                BorderThickness = new Thickness(0)
            };
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(remove, ssid);
            remove.Click += (sender, args) =>
            {
                var next = marked.Where(item => !string.Equals(item, ssid, StringComparison.OrdinalIgnoreCase)).ToList();
                _quietZones.Save(_address, next);
                BindQuietZoneList();
                BindCustomizeCards();
            };
            Grid.SetColumn(remove, 1);
            row.Children.Add(remove);
            return row;
        }

        private async void QuietZoneAddButton_Click(object sender, RoutedEventArgs e)
        {
            await ShowAddQuietZoneSectionAsync().ConfigureAwait(true);
        }

        private async System.Threading.Tasks.Task ShowAddQuietZoneSectionAsync()
        {
            _showingSection = true;
            _addingQuietZones = true;
            QuietZoneSection.Visibility = Visibility.Collapsed;
            AddQuietZoneSection.Visibility = Visibility.Visible;
            SectionTitle.Text = UiCopy.Get(UiStringKeys.QuietZoneSelectTitle);
            AddQuietZoneHelpText.Text = UiCopy.Get(UiStringKeys.QuietZoneSelectHelp);
            AddQuietZoneWifiSettingsLink.Content = UiCopy.Get(UiStringKeys.QuietZoneWifiSettings);
            AddQuietZoneOkButton.Content = UiCopy.Get(UiStringKeys.QuietZoneOk);
            AddQuietZoneCancelButton.Content = UiCopy.Get(UiStringKeys.QuietZoneCancel);
            AddQuietZoneStatusText.Text = UiCopy.Get(UiStringKeys.QuietZoneScanning);
            AddQuietZoneProgress.Visibility = Visibility.Visible;
            AddQuietZonePanel.Children.Clear();
            _pendingQuietZoneSsids.Clear();
            foreach (var ssid in _quietZones.Load(_address))
            {
                _pendingQuietZoneSsids.Add(ssid);
            }

            ApplyCompactBarChrome();
            var scan = await WinRtWifiNetworkService.Shared.ScanAsync();
            AddQuietZoneProgress.Visibility = Visibility.Collapsed;
            RenderNearbyNetworks(scan);
        }

        private void RenderNearbyNetworks(WifiScanResult scan)
        {
            AddQuietZonePanel.Children.Clear();
            AddQuietZoneWifiSettingsLink.Visibility = scan.IsWifiOff || scan.IsAccessDenied
                ? Visibility.Visible
                : Visibility.Collapsed;
            if (scan.IsWifiOff || scan.IsAccessDenied)
            {
                AddQuietZoneStatusText.Text = UiCopy.Get(UiStringKeys.QuietZoneWifiOff);
                return;
            }

            if (scan.Networks.Count == 0)
            {
                AddQuietZoneStatusText.Text = UiCopy.Get(UiStringKeys.QuietZoneNoNetworks);
                return;
            }

            AddQuietZoneStatusText.Text = string.Empty;
            foreach (var network in scan.Networks)
            {
                AddQuietZonePanel.Children.Add(CreateNearbyNetworkRow(network));
            }
        }

        private FrameworkElement CreateNearbyNetworkRow(NearbyWifiNetwork network)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var check = new CheckBox
            {
                Content = network.Ssid,
                IsChecked = _pendingQuietZoneSsids.Contains(network.Ssid),
                VerticalAlignment = VerticalAlignment.Center
            };
            check.Checked += (sender, args) => _pendingQuietZoneSsids.Add(network.Ssid);
            check.Unchecked += (sender, args) => _pendingQuietZoneSsids.Remove(network.Ssid);
            row.Children.Add(check);
            var signal = new TextBlock
            {
                Text = SignalGlyph(network.SignalBars),
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 18,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.8
            };
            Grid.SetColumn(signal, 1);
            row.Children.Add(signal);
            return row;
        }

        private void AddQuietZoneOkButton_Click(object sender, RoutedEventArgs e)
        {
            _quietZones.Save(_address, _pendingQuietZoneSsids);
            _ = ShowQuietZoneSectionAsync();
        }

        private async void AddQuietZoneCancelButton_Click(object sender, RoutedEventArgs e)
        {
            await ShowQuietZoneSectionAsync().ConfigureAwait(true);
        }

        private async void AddQuietZoneWifiSettingsLink_Click(object sender, RoutedEventArgs e)
        {
            await Launcher.LaunchUriAsync(new Uri("ms-settings:network-wifi"));
        }

        private static string QuietZoneStatusCopy(IReadOnlyList<string> marked)
        {
            if (marked == null || marked.Count == 0)
            {
                return UiCopy.Get(UiStringKeys.QuietZoneNone);
            }

            if (marked.Count == 1)
            {
                return UiCopy.Get(UiStringKeys.QuietZoneActiveOne);
            }

            return UiCopy.Format(UiStringKeys.QuietZoneActiveMany, marked.Count);
        }

        private static string SignalGlyph(int bars)
        {
            switch (bars)
            {
                case 4:
                    return "\uE874";
                case 3:
                    return "\uE873";
                case 2:
                    return "\uE872";
                case 1:
                    return "\uE871";
                default:
                    return "\uE870";
            }
        }
    }
}
