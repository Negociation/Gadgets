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
        private async void InlineConnectButton_Click(object sender, RoutedEventArgs e)
        {
            var pending = _detail.ToggleConnectionAsync();
            RefreshConnectButton();
            await pending;
            await BindReloadedDeviceAsync();
            InlineActionStatus.Text = _detail.InlineActionStatus;
            RefreshConnectButton();
        }

        private void RefreshConnectButton()
        {
            var useOption = FindOption("usar");
            if (useOption == null || _viewModel == null)
            {
                return;
            }

            useOption.RefreshConnectTitle(_viewModel.IsConnected, _detail.IsConnectionBusy);
        }

        private async void InlinePlayAlertButton_Click(object sender, RoutedEventArgs e)
        {
            var pending = _detail.TogglePlaySoundAsync(TreasureTagPlaySoundSurface.Overview);
            RefreshPlaySoundButtons();
            InlineActionStatus.Text = await pending;
            RefreshPlaySoundButtons();
        }

        private void Detail_PlaySoundChanged(object sender, EventArgs e)
        {
            RefreshPlaySoundButtons();
        }

        private void RefreshPlaySoundButtons()
        {
            var playOption = FindOption("play-sound");
            if (playOption != null)
            {
                playOption.RefreshPlaySoundTitle(_detail.IsOverviewPlaySoundActive);
            }

            if (FindPlaySoundPanel.Visibility == Visibility.Visible)
            {
                FindPlaySoundButton.Content = CreateGlyphButtonContent(
                    TreasureTagPlaySoundChrome.Glyph,
                    UiCopy.Get(TreasureTagPlaySoundChrome.ButtonTitleKey(_detail.IsFindPlaySoundActive)));
            }
        }

        private static StackPanel CreateGlyphButtonContent(string glyph, string title)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new TextBlock
            {
                Text = glyph,
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(new TextBlock
            {
                Text = title,
                VerticalAlignment = VerticalAlignment.Center
            });
            return panel;
        }

        private async void InlinePinToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (_suppressPinEvents)
            {
                return;
            }

            var toggle = sender as LabeledToggleSwitch;
            if (toggle == null)
            {
                return;
            }

            var created = await _detail.SetPinnedAsync(toggle.IsOn, HeroName.Text);
            InlineActionStatus.Text = _detail.InlineActionStatus;
            if (toggle.IsOn && !created)
            {
                _suppressPinEvents = true;
                toggle.IsOn = false;
                _suppressPinEvents = false;
            }
        }

        private void ApplyHeroStatus()
        {
            ConnectionIcon.Visibility = _viewModel.ConnectionVisibility;
            BluetoothIcon.Visibility = _viewModel.BluetoothVisibility;
            AudioIcon.Visibility = _viewModel.AudioVisibility;
            AudioIcon.Opacity = _viewModel.AudioOpacity;
            MicrophoneIcon.Visibility = _viewModel.MicrophoneVisibility;
            MicrophoneIcon.Opacity = _viewModel.MicrophoneOpacity;
            MuteIcon.Visibility = _viewModel.MuteVisibility;
            MuteIcon.Text = _viewModel.MuteGlyph;
            BatteryIcon.Visibility = _viewModel.BatteryVisibility;
            BatteryIcon.Text = _viewModel.BatteryGlyph;
            BatteryValue.Visibility = _viewModel.BatteryVisibility;
            BatteryValue.Text = _viewModel.BatteryText;
            HeroTransport.Text = _viewModel.TransportLine;
            HeroInUse.Text = _viewModel.InUseText;
            HeroInUse.Visibility = _viewModel.InUseVisibility;
            HeroInUse.Foreground = new SolidColorBrush(new UISettings().GetColorValue(UIColorType.Accent));
            HeroSerial.Text = _viewModel.SerialText;
            HeroSerial.Visibility = _viewModel.SerialVisibility;
            HeroFirmware.Text = _viewModel.FirmwareText;
            HeroFirmware.Visibility = _viewModel.FirmwareVisibility;
            HeroSoftware.Text = _viewModel.SoftwareText;
            HeroSoftware.Visibility = _viewModel.SoftwareVisibility;
            HeroBatteryHealth.Text = _viewModel.BatteryHealthText ?? string.Empty;
            HeroBatteryHealth.Visibility = _viewModel.BatteryHealthVisibility;
            CompactConnectionIcon.Visibility = _viewModel.ConnectionVisibility;
            CompactBluetoothIcon.Visibility = _viewModel.BluetoothVisibility;
            CompactAudioIcon.Visibility = _viewModel.AudioVisibility;
            CompactAudioIcon.Opacity = _viewModel.AudioOpacity;
            CompactMicrophoneIcon.Visibility = _viewModel.MicrophoneVisibility;
            CompactMicrophoneIcon.Opacity = _viewModel.MicrophoneOpacity;
            CompactMuteIcon.Visibility = _viewModel.MuteVisibility;
            CompactMuteIcon.Text = _viewModel.MuteGlyph;
            CompactBatteryIcon.Visibility = _viewModel.BatteryVisibility;
            CompactIconHost.Visibility = _viewModel.CompactIconVisibility;
            CompactBatteryIcon.Text = _viewModel.BatteryGlyph;
            CompactBatteryValue.Visibility = _viewModel.BatteryVisibility;
            CompactBatteryValue.Text = _viewModel.BatteryText;
            CompactTransport.Text = _viewModel.TransportLine;
            CompactInUse.Visibility = _viewModel.InUseVisibility;
            CompactInUse.Foreground = HeroInUse.Foreground;
            ApplyLoadVisuals();
        }

        private void ApplyLoadVisuals()
        {
            if (_viewModel == null)
            {
                return;
            }

            HeroProgress.Visibility = _viewModel.ProgressVisibility;
            HeroProgress.IsIndeterminate = _viewModel.ProgressVisibility == Visibility.Visible;
            CompactProgress.Visibility = _viewModel.ProgressVisibility;
            CompactProgress.IsIndeterminate = _viewModel.ProgressVisibility == Visibility.Visible;
            HeroDetails.Visibility = _viewModel.HeroDetailsVisibility;
            CompactDetails.Visibility = _viewModel.HeroDetailsVisibility;
        }

        private void StartAudioDefaultWatch()
        {
            if (_watchingAudioDefaults)
            {
                return;
            }

            MediaDevice.DefaultAudioRenderDeviceChanged += OnDefaultAudioDeviceChanged;
            MediaDevice.DefaultAudioCaptureDeviceChanged += OnDefaultAudioDeviceChanged;
            _watchingAudioDefaults = true;
        }

        private void StopAudioDefaultWatch()
        {
            if (!_watchingAudioDefaults)
            {
                return;
            }

            MediaDevice.DefaultAudioRenderDeviceChanged -= OnDefaultAudioDeviceChanged;
            MediaDevice.DefaultAudioCaptureDeviceChanged -= OnDefaultAudioDeviceChanged;
            _watchingAudioDefaults = false;
        }

        private async System.Threading.Tasks.Task StartKeyMismatchWatchAsync()
        {
            StopKeyMismatchWatch();
            _mismatchShown = false;
            if (_viewModel == null || !PairingErrorTutorial.WatchesKeyMismatch(_viewModel.Profile.Kind))
            {
                return;
            }

            try
            {
                var hex = ConnectedDevice.NormalizeAddress(_address).Replace(":", string.Empty);
                var address = Convert.ToUInt64(hex, 16);
                _mismatchDevice = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                if (_mismatchDevice == null)
                {
                    return;
                }

                _mismatchMonitor = new PairingKeyMismatchMonitor();
                _mismatchMonitor.Inspect(
                    _mismatchDevice.ConnectionStatus == BluetoothConnectionStatus.Connected,
                    DateTime.UtcNow);
                _mismatchDevice.ConnectionStatusChanged += OnMismatchConnectionStatusChanged;
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DeviceDetailPage.StartKeyMismatchWatch", exception);
                StopKeyMismatchWatch();
            }
        }

        private void StopKeyMismatchWatch()
        {
            if (_mismatchDevice != null)
            {
                _mismatchDevice.ConnectionStatusChanged -= OnMismatchConnectionStatusChanged;
                _mismatchDevice.Dispose();
                _mismatchDevice = null;
            }

            if (_mismatchMonitor != null)
            {
                _mismatchMonitor.Reset();
                _mismatchMonitor = null;
            }
        }

        private void OnMismatchConnectionStatusChanged(BluetoothLEDevice sender, object args)
        {
            if (_mismatchMonitor == null || _mismatchShown || sender == null)
            {
                return;
            }

            var mismatch = _mismatchMonitor.Inspect(
                sender.ConnectionStatus == BluetoothConnectionStatus.Connected,
                DateTime.UtcNow);
            if (!mismatch)
            {
                return;
            }

            _mismatchShown = true;
            var launch = new PairingErrorLaunch(
                _viewModel == null ? AccessoryKind.TreasureTag : _viewModel.Profile.Kind,
                _viewModel == null ? string.Empty : _viewModel.DisplayName);
            _ = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                StopKeyMismatchWatch();
                _navigator.NavigateInShell(NavigationDestination.PairingError, launch);
            });
        }

        private async void OnDefaultAudioDeviceChanged(object sender, DefaultAudioRenderDeviceChangedEventArgs e)
        {
            await RefreshMediaStatusAsync();
        }

        private async void OnDefaultAudioDeviceChanged(object sender, DefaultAudioCaptureDeviceChangedEventArgs e)
        {
            await RefreshMediaStatusAsync();
        }

        private async System.Threading.Tasks.Task RefreshMediaStatusAsync()
        {
            if (string.IsNullOrWhiteSpace(_address) || _viewModel == null)
            {
                return;
            }

            await _detail.RefreshMediaAsync();
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                ApplyHeroStatus();
            });
        }

        private void ApplyMediaStatus(AccessoryMediaStatus media)
        {
            AudioIcon.Visibility = MediaLinkVisual.IsVisible(media.Audio) ? Visibility.Visible : Visibility.Collapsed;
            AudioIcon.Opacity = MediaLinkVisual.Opacity(media.Audio);
            MicrophoneIcon.Visibility = MediaLinkVisual.IsVisible(media.Microphone) ? Visibility.Visible : Visibility.Collapsed;
            MicrophoneIcon.Opacity = MediaLinkVisual.Opacity(media.Microphone);
            HeroInUse.Text = media.IsInUse ? UiCopy.Get(UiStringKeys.DeviceInUse) : string.Empty;
            HeroInUse.Visibility = media.IsInUse ? Visibility.Visible : Visibility.Collapsed;
            HeroInUse.Foreground = new SolidColorBrush(new UISettings().GetColorValue(UIColorType.Accent));
            CompactAudioIcon.Visibility = AudioIcon.Visibility;
            CompactAudioIcon.Opacity = AudioIcon.Opacity;
            CompactMicrophoneIcon.Visibility = MicrophoneIcon.Visibility;
            CompactMicrophoneIcon.Opacity = MicrophoneIcon.Opacity;
            CompactInUse.Visibility = HeroInUse.Visibility;
            CompactInUse.Foreground = HeroInUse.Foreground;
            ApplyLoadVisuals();
        }

        private async System.Threading.Tasks.Task BindReloadedDeviceAsync()
        {
            _suppressNotificationEvents = true;
            ApplyStoredNotificationChoices();
            HeroName.Text = _viewModel.DisplayName;
            CompactName.Text = _viewModel.DisplayName;
            OptionList.ItemsSource = _viewModel.OverviewItems;
            ExpandOptionList();
            ApplyHeroStatus();
            _suppressPinEvents = true;
            await BindInlineActionsAsync(_viewModel.IsConnected);
            _suppressPinEvents = false;
            BindFindPlaySound();
            BindNotificationOptions();
        }
    }
}
