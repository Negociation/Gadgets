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
        private async System.Threading.Tasks.Task ShowExclusionSectionAsync(string title)
        {
            _showingSection = true;
            OverviewPane.Visibility = Visibility.Collapsed;
            SectionPane.Visibility = Visibility.Visible;
            SectionTitle.Text = title;
            FindSection.Visibility = Visibility.Collapsed;
            CustomizeSection.Visibility = Visibility.Collapsed;
            ExclusionSection.Visibility = Visibility.Visible;
            QuietZoneSection.Visibility = Visibility.Collapsed;
            AddQuietZoneSection.Visibility = Visibility.Collapsed;
            _addingQuietZones = false;
            ApplyCompactBarChrome();
            ApplyScrollState(DeviceHeroScroll.ForSection());
            CompactBar.UpdateLayout();
            ApplySectionScrollPadding();
            SectionScroll.ChangeView(null, 0, null, true);
            ExclusionHelpText.Text = InclusionHelpText();
            await BindExclusionsAsync().ConfigureAwait(true);
        }

        private string InclusionHelpText()
        {
            if (!_detail.UsesInclusionList)
            {
                return UiCopy.Get(UiStringKeys.DeviceExclusionHelp);
            }

            return UiCopy.Get(TreasureTagInclusionChrome.HelpKey(_detail.IsTagAlertEnabled));
        }

        private async System.Threading.Tasks.Task BindExclusionsAsync()
        {
            ExclusionPanel.Children.Clear();
            ExclusionStatusText.Text = UiCopy.Get(UiStringKeys.DeviceExclusionRequesting);
            try
            {
                await _detail.LoadExclusionsAsync().ConfigureAwait(true);
                ExclusionStatusText.Text = _detail.ExclusionStatus;
                RenderExclusionCards();
            }
            catch (Exception exception)
            {
                ExclusionStatusText.Text = exception.Message;
            }
        }

        private void ExclusionSearch_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput
                && args.Reason != AutoSuggestionBoxTextChangeReason.ProgrammaticChange)
            {
                return;
            }

            _detail.ApplyExclusionFilter(sender.Text);
            RenderExclusionCards();
        }

        private void RenderExclusionCards()
        {
            ExclusionPanel.Children.Clear();
            foreach (var app in _detail.VisibleExclusionApps)
            {
                ExclusionPanel.Children.Add(CreateExclusionCard(app));
            }
        }

        private Button CreateExclusionCard(ExclusionAppViewModel app)
        {
            var card = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Background = (Brush)Application.Current.Resources["SettingsSurfaceBrush"],
                BorderThickness = new Thickness(0),
                Padding = new Thickness(16, 12, 16, 12),
                CornerRadius = new CornerRadius(3),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.Children.Add(CreateExclusionIcon(app));

            var text = new StackPanel { Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock
            {
                Text = app.DisplayName,
                FontSize = 16,
                FontWeight = Windows.UI.Text.FontWeights.SemiBold
            });
            if (!string.IsNullOrWhiteSpace(app.IgnoredText))
            {
                text.Children.Add(new TextBlock
                {
                    Text = app.IgnoredText,
                    Opacity = 0.7,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }
            Grid.SetColumn(text, 1);
            content.Children.Add(text);

            var toggle = new ToggleSwitch
            {
                IsOn = app.IsExcluded,
                IsEnabled = _detail.CanEditInclusionApps,
                OnContent = UiCopy.Get(_detail.UsesInclusionList
                    ? UiStringKeys.DeviceInclusionAlert
                    : UiStringKeys.DeviceExclusionBlock),
                OffContent = UiCopy.Get(_detail.UsesInclusionList
                    ? UiStringKeys.DeviceInclusionSilent
                    : UiStringKeys.DeviceExclusionBlink),
                MinWidth = 0,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0)
            };
            var ignoreCardClick = false;
            toggle.PointerPressed += (sender, args) =>
            {
                ignoreCardClick = true;
            };
            toggle.Toggled += async (sender, args) =>
            {
                await _detail.SetExclusionAsync(app, toggle.IsOn).ConfigureAwait(true);
            };
            Grid.SetColumn(toggle, 2);
            content.Children.Add(toggle);

            var more = new FontIcon
            {
                Glyph = "\uE76C",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Opacity = 0.7,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(more, UiCopy.Get(UiStringKeys.DeviceExclusionMore));
            Grid.SetColumn(more, 3);
            content.Children.Add(more);

            card.Content = content;
            card.Click += async (sender, args) =>
            {
                if (ignoreCardClick)
                {
                    ignoreCardClick = false;
                    return;
                }

                await _detail.OpenExclusionDetailsAsync(app).ConfigureAwait(true);
            };
            return card;
        }

        private static FrameworkElement CreateExclusionIcon(ExclusionAppViewModel app)
        {
            var tile = new Border
            {
                Width = ExclusionAppTile.Size,
                Height = ExclusionAppTile.Size,
                Background = (Brush)Application.Current.Resources["SystemControlBackgroundAccentBrush"],
                CornerRadius = new CornerRadius(ExclusionAppTile.CornerRadius),
                VerticalAlignment = VerticalAlignment.Center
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
                Foreground = new SolidColorBrush(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            return tile;
        }

        private void BindNotificationOptions()
        {
            if (_viewModel == null)
            {
                return;
            }

            _suppressNotificationEvents = true;
            _notificationBindRetries = 0;
            ApplyStoredNotificationChoices();
            QueueNotificationChoiceSync();
        }

        private void ApplyStoredNotificationChoices()
        {
            _detail.ApplyStoredNotifications();
        }

        private void QueueNotificationChoiceSync()
        {
            _ = Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, FinishNotificationChoiceBind);
        }

        private void FinishNotificationChoiceBind()
        {
            SyncNotificationChoiceControls();
            if (!NotificationChoiceControlsMatch() && _notificationBindRetries < 5)
            {
                _notificationBindRetries++;
                QueueNotificationChoiceSync();
                return;
            }

            _suppressNotificationEvents = false;
        }

        private bool NotificationChoiceControlsMatch()
        {
            var pickers = FindNotificationChoiceOptions(OptionList);
            if (pickers.Count == 0)
            {
                return _viewModel == null || _viewModel.NotificationOptions.Count == 0;
            }

            foreach (var picker in pickers)
            {
                if (!picker.MatchesBoundChoice())
                {
                    return false;
                }
            }

            return true;
        }

        private void NotificationChoice_Changed(object sender, SelectionChangedEventArgs e)
        {
            var picker = sender as NotificationChoiceOption;
            if (_suppressNotificationEvents && (e == null || e.RemovedItems.Count == 0))
            {
                return;
            }

            var option = picker == null ? null : picker.DataContext as DeviceNotificationOptionViewModel;
            if (option == null)
            {
                return;
            }

            var selectedChoice = e.AddedItems.Count > 0 ? e.AddedItems[0] as string : null;
            var choice = UiChoiceMap.ToStored(DeviceNotificationChoice.ResolveSavedChoice(selectedChoice, picker.SelectedChoice, option.ChoiceValue));
            var stored = ReadSetting(option.Id, DeviceNotificationCatalog.NoActionChoice);
            if (!DeviceNotificationChoice.ShouldSaveChoice(choice, stored, isUserChange: true))
            {
                return;
            }

            SaveNotificationChoice(option, choice);
        }

        private void SaveNotificationChoice(DeviceNotificationOptionViewModel option, string choice)
        {
            if (option == null || string.IsNullOrWhiteSpace(choice))
            {
                return;
            }

            _detail.SaveNotificationChoice(option, choice, true);
            InlineActionStatus.Text = _detail.InlineActionStatus;
        }

        private void SyncNotificationChoiceControls()
        {
            foreach (var picker in FindNotificationChoiceOptions(OptionList))
            {
                picker.ApplyBoundChoice();
            }
        }

        private void PersistVisibleNotificationChoices()
        {
            foreach (var picker in FindNotificationChoiceOptions(OptionList))
            {
                var option = picker.DataContext as DeviceNotificationOptionViewModel;
                if (option == null)
                {
                    continue;
                }

                SaveNotificationChoice(option, UiChoiceMap.ToStored(picker.SelectedChoice));
            }

            _detail.PersistVisibleNotifications();
        }

        private void PersistVisibleNotificationToggles()
        {
            _detail.PersistVisibleNotifications();
        }

        private static IReadOnlyList<NotificationChoiceOption> FindNotificationChoiceOptions(DependencyObject root)
        {
            var pickers = new List<NotificationChoiceOption>();
            CollectNotificationChoiceOptions(root, pickers);
            return pickers;
        }

        private static void CollectNotificationChoiceOptions(DependencyObject root, IList<NotificationChoiceOption> pickers)
        {
            if (root == null)
            {
                return;
            }

            var picker = root as NotificationChoiceOption;
            if (picker != null)
            {
                pickers.Add(picker);
                return;
            }

            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var index = 0; index < count; index++)
            {
                CollectNotificationChoiceOptions(VisualTreeHelper.GetChild(root, index), pickers);
            }
        }

        private async void NotificationToggle_Toggled(object sender, RoutedEventArgs e)
        {
            var control = sender as FrameworkElement;
            var option = control == null ? null : control.DataContext as DeviceNotificationOptionViewModel;
            if (option == null)
            {
                return;
            }

            await _detail.ApplyNotificationToggleAsync(option, !_suppressNotificationEvents);
            InlineActionStatus.Text = _detail.InlineActionStatus;
        }
    }
}
