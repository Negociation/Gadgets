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
        private void BindCustomizeCards()
        {
            EnsureFamilyCustomizeView();
            _customizeIconGrid = null;
            _penPressureCurveImage = null;
            _jblEqualizerCanvas = null;
            _jblEqualizerSliders = Array.Empty<Slider>();
            _jblEqualizerGains = Array.Empty<float>();
            _jblEqualizerDragging = false;
            _suppressCustomizeEvents = true;
            RemoveDynamicCustomizeChildren();
            var declared = _familyCustomizeView.DeclaredOptionCards();
            var boundIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var card in declared)
            {
                var viewModel = FindCustomizeOption(card.OptionId);
                if (viewModel == null)
                {
                    card.Visibility = Visibility.Collapsed;
                    continue;
                }

                card.Visibility = Visibility.Visible;
                BindCustomizeCard(card, viewModel);
                boundIds.Add(viewModel.Option.Id);
            }

            foreach (var viewModel in _detail.CustomizeOptions)
            {
                if (boundIds.Contains(viewModel.Option.Id))
                {
                    continue;
                }

                var card = new CustomizeOptionCard { OptionId = viewModel.Option.Id };
                BindCustomizeCard(card, viewModel);
                CustomizeHostPanel.Children.Add(card);
            }

            foreach (var viewModel in _detail.CustomizeOptions)
            {
                if (viewModel.Option.Id == SurfacePenPressureCurve.OptionId)
                {
                    BindPenPressureAdvancedBox(viewModel);
                }

                if (viewModel.Option.Id == "jbl-equalizer"
                    && _detail is JblControlDetailViewModel jblDetail
                    && JblSpeakerCatalog.BandCount(jblDetail.EqualizerFamily) > 0)
                {
                    var equalizer = CreateJblEqualizerAdvancedBox();
                    if (_familyCustomizeView.EqualizerHost != null)
                    {
                        _familyCustomizeView.EqualizerHost.Children.Clear();
                        _familyCustomizeView.EqualizerHost.Children.Add(equalizer);
                    }
                    else
                    {
                        CustomizeHostPanel.Children.Add(equalizer);
                    }
                }
            }

            if (_familyCustomizeView.PenPressureBox != null
                && FindCustomizeOption(SurfacePenPressureCurve.OptionId) == null)
            {
                _familyCustomizeView.PenPressureBox.Visibility = Visibility.Collapsed;
            }

            _suppressCustomizeEvents = false;
        }

        private void EnsureFamilyCustomizeView()
        {
            if (_familyCustomizeView != null)
            {
                return;
            }

            DeviceViewCatalog.For(_viewModel.Profile.Kind);
            _familyCustomizeView = DeviceCustomizeViewFactory.Create(_viewModel.Profile.Kind);
            FamilyCustomizeHost.Content = _familyCustomizeView;
        }

        private StackPanel CustomizeHostPanel
        {
            get { return _familyCustomizeView.CustomizeOptionsPanel; }
        }

        private CustomizeOptionViewModel FindCustomizeOption(string optionId)
        {
            foreach (var option in _detail.CustomizeOptions)
            {
                if (option.Option.Id == optionId)
                {
                    return option;
                }
            }

            return null;
        }

        private void RemoveDynamicCustomizeChildren()
        {
            var declared = _familyCustomizeView.DeclaredOptionCards();
            var panel = CustomizeHostPanel;
            for (var index = panel.Children.Count - 1; index >= 0; index--)
            {
                var card = panel.Children[index] as CustomizeOptionCard;
                if (card != null && ContainsCard(declared, card))
                {
                    continue;
                }

                if (panel.Children[index] is ExpandableBox && ReferenceEquals(panel.Children[index], _familyCustomizeView.PenPressureBox))
                {
                    continue;
                }

                if (ReferenceEquals(panel.Children[index], _familyCustomizeView.EqualizerHost))
                {
                    continue;
                }

                panel.Children.RemoveAt(index);
            }

            if (_familyCustomizeView.EqualizerHost != null)
            {
                _familyCustomizeView.EqualizerHost.Children.Clear();
            }
        }

        private static bool ContainsCard(IReadOnlyList<CustomizeOptionCard> declared, CustomizeOptionCard card)
        {
            foreach (var item in declared)
            {
                if (ReferenceEquals(item, card))
                {
                    return true;
                }
            }

            return false;
        }

        private void BindCustomizeButtonHint()
        {
            CustomizeButtonHint.Message = UiCopy.Get(UiStringKeys.CustomizeButtonHint);
            CustomizeButtonHint.Closed -= CustomizeButtonHint_Closed;
            CustomizeButtonHint.Closed += CustomizeButtonHint_Closed;
            CustomizeButtonHint.IsOpen = _detail.ShowsButtonHint && !_customizeButtonHintDismissed;
        }

        private void CustomizeButtonHint_Closed(Microsoft.UI.Xaml.Controls.InfoBar sender, Microsoft.UI.Xaml.Controls.InfoBarClosedEventArgs args)
        {
            _customizeButtonHintDismissed = true;
        }

        private void BindCustomizeIconGrid()
        {
            if (_customizeIconGrid == null)
            {
                return;
            }

            TreasureTagIconPickerBuilder.Fill(
                _customizeIconGrid,
                _detail.ReminderKind,
                _detail.CustomReminderImage,
                CustomizeIconButton_Click);
            TreasureTagIconPickerBuilder.ApplySquare(_customizeIconGrid);
        }

        private void CustomizeIconGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            TreasureTagIconPickerBuilder.ApplySquare(_customizeIconGrid);
        }

        private async void CustomizeIconButton_Click(object sender, RoutedEventArgs e)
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
                    _detail.BeginCustomIconPick();
                    BindCustomizeIconGrid();
                    var uploaded = await TreasureTagIconPickerBuilder.PickCustomIconAsync();
                    if (uploaded == null)
                    {
                        _detail.CancelCustomIconPick();
                        BindCustomizeIconGrid();
                        return;
                    }

                    await _detail.SelectReminderIconAsync(kind, uploaded);
                    BindCustomizeIconGrid();
                    BindPartial(HeroName.Text);
                    CustomizeStatusMessage.Text = _detail.CustomizeStatus;
                    return;
                }

                await _detail.SelectReminderIconAsync(kind);
                BindCustomizeIconGrid();
                BindPartial(HeroName.Text);
                CustomizeStatusMessage.Text = _detail.CustomizeStatus;
            }
            catch (Exception exception)
            {
                CustomizeStatusMessage.Text = exception.Message;
            }
        }

        private CustomizeOptionCard CreateCustomizeCard(CustomizeOptionViewModel viewModel)
        {
            var card = new CustomizeOptionCard { OptionId = viewModel.Option.Id };
            BindCustomizeCard(card, viewModel);
            return card;
        }

        private void BindCustomizeCard(CustomizeOptionCard card, CustomizeOptionViewModel viewModel)
        {
            var usesReminderGrid = viewModel.IsChoice
                && viewModel.Option.Id == "reminder-icon"
                && _detail.ShowsReminderGrid;
            var displayedChoices = new List<string>();
            if (viewModel.IsChoice && !usesReminderGrid)
            {
                foreach (var choice in DeviceDetailViewModel.ChoicesFor(viewModel.Option.Id, _viewModel.Profile.Kind))
                {
                    displayedChoices.Add(UiChoiceMap.ToDisplay(choice));
                }
            }

            card.Bind(viewModel, displayedChoices, usesReminderGrid);
            if (viewModel.IsTime)
            {
                card.SetTime(ParseTime(viewModel.TextValue, DeviceDetailViewModel.DefaultTime(viewModel.Option.Id)));
            }

            BindQuietZoneCard(card, viewModel);

            if (usesReminderGrid)
            {
                _customizeIconGrid = new Grid { HorizontalAlignment = HorizontalAlignment.Stretch };
                _customizeIconGrid.SizeChanged += CustomizeIconGrid_SizeChanged;
                TreasureTagIconPickerBuilder.Fill(
                    _customizeIconGrid,
                    _detail.ReminderKind,
                    _detail.CustomReminderImage,
                    CustomizeIconButton_Click);
                card.ExtraContent.Content = _customizeIconGrid;
            }

            card.TextCommitCommand = new RelayCommand(() =>
            {
                _detail.SaveCustomizeText(viewModel, card.TextEditor.Text);
                if (viewModel.Option.Id == "accessory-name" && !string.IsNullOrWhiteSpace(card.TextEditor.Text))
                {
                    HeroName.Text = card.TextEditor.Text;
                    CompactName.Text = card.TextEditor.Text;
                }
            });
            card.ToggleCommand = new RelayCommand(() => { _ = ApplyCardToggleAsync(card, viewModel); });
            card.SliderApplyCommand = new RelayCommand(() => { _ = ApplyCardSliderAsync(viewModel); });
            card.SliderChangedCommand = new RelayCommand(() =>
            {
                if (viewModel.Option.Id != SurfacePenPressureCurve.OptionId)
                {
                    return;
                }

                UpdatePenPressureCurve((int)Math.Round(viewModel.SliderValue));
                _detail.SaveCustomizeText(viewModel, ((int)Math.Round(viewModel.SliderValue)).ToString());
            });
            card.ChoiceCommand = new RelayCommand(() => { _ = ApplyCardChoiceAsync(card, viewModel); });
            card.TimeCommand = new RelayCommand(() => { _ = ApplyCardTimeAsync(card, viewModel); });
            card.ActionCommand = new RelayCommand(() => { _ = ApplyCardActionAsync(viewModel); });
        }

        private async System.Threading.Tasks.Task ApplyCardToggleAsync(CustomizeOptionCard card, CustomizeOptionViewModel viewModel)
        {
            if (_suppressCustomizeEvents)
            {
                return;
            }

            if (_detail is JblControlDetailViewModel jblToggle)
            {
                var applied = await jblToggle.ApplyJblToggleAsync(viewModel);
                CustomizeStatusMessage.Text = jblToggle.CustomizeStatus;
                if (!applied)
                {
                    card.SetToggle(!viewModel.IsOn);
                    viewModel.IsOn = card.ToggleEditor.IsOn;
                }

                return;
            }

            await ApplyToggleAsync(viewModel, card.ToggleEditor);
        }

        private async System.Threading.Tasks.Task ApplyCardSliderAsync(CustomizeOptionViewModel viewModel)
        {
            if (_detail is JblControlDetailViewModel jblSlider)
            {
                await jblSlider.ApplyJblSliderAsync(viewModel);
                CustomizeStatusMessage.Text = jblSlider.CustomizeStatus;
                return;
            }

            await ApplySliderAsync(viewModel);
        }

        private async System.Threading.Tasks.Task ApplyCardChoiceAsync(CustomizeOptionCard card, CustomizeOptionViewModel viewModel)
        {
            if (_suppressCustomizeEvents)
            {
                return;
            }

            var previous = ReadSetting(viewModel.Option.Id, viewModel.ChoiceValue);
            if (DeviceDetailViewModel.IsMyrskyBrightness(viewModel.Option.Id))
            {
                var applied = await _detail.ApplyMyrskyLightingAsync(viewModel.Option.Id, viewModel.ChoiceValue);
                CustomizeStatusMessage.Text = _detail.CustomizeStatus;
                if (!applied)
                {
                    viewModel.ChoiceValue = previous;
                    card.SetChoice(UiChoiceMap.ToDisplay(previous));
                }

                return;
            }

            if (_detail is JblControlDetailViewModel jblChoice)
            {
                await jblChoice.ApplyJblChoiceAsync(viewModel);
                CustomizeStatusMessage.Text = jblChoice.CustomizeStatus;
                return;
            }

            await _detail.ApplyCustomizeChoiceAsync(viewModel);
            CustomizeStatusMessage.Text = _detail.CustomizeStatus;
        }

        private async System.Threading.Tasks.Task ApplyCardTimeAsync(CustomizeOptionCard card, CustomizeOptionViewModel viewModel)
        {
            if (_suppressCustomizeEvents)
            {
                return;
            }

            var applied = await _detail.ApplyMyrskyLightingAsync(viewModel.Option.Id, viewModel.TextValue);
            CustomizeStatusMessage.Text = _detail.CustomizeStatus;
            if (!applied)
            {
                card.SetTime(ParseTime(
                    ReadSetting(viewModel.Option.Id, DeviceDetailViewModel.DefaultTime(viewModel.Option.Id)),
                    DeviceDetailViewModel.DefaultTime(viewModel.Option.Id)));
            }
        }

        private async System.Threading.Tasks.Task ApplyCardActionAsync(CustomizeOptionViewModel viewModel)
        {
            await _detail.ApplyCustomizeActionAsync(viewModel);
            CustomizeStatusMessage.Text = _detail.CustomizeStatus;
            if (viewModel.Option.Id == SurfaceMouseSettings.ResetOptionId
                || viewModel.Option.Id == SurfaceKeyboardSettings.ResetOptionId)
            {
                await _detail.LoadCustomizeAsync(ReadSetting("accessory-name", _viewModel.DisplayName));
                BindCustomizeCards();
            }
        }

        private void BindPenPressureAdvancedBox(CustomizeOptionViewModel viewModel)
        {
            if (_familyCustomizeView.PenPressureBox != null && _familyCustomizeView.PenPressureCurveImage != null)
            {
                _familyCustomizeView.PenPressureBox.Visibility = Visibility.Visible;
                _familyCustomizeView.PenPressureBox.Title = UiCopy.Get(UiStringKeys.CustomizePenPressureAdvanced);
                _familyCustomizeView.PenPressureBox.IconGlyph = SurfacePenPressureCurve.AdvancedGlyph;
                _penPressureCurveImage = _familyCustomizeView.PenPressureCurveImage;
                _penPressureCurveImage.MaxWidth = SurfacePenPressureCurve.MaxGraphWidth;
                UpdatePenPressureCurve((int)Math.Round(viewModel.SliderValue));
                return;
            }

            CustomizeHostPanel.Children.Add(CreatePenPressureAdvancedBox(viewModel));
        }

        private async System.Threading.Tasks.Task ApplyToggleAsync(CustomizeOptionViewModel viewModel, ToggleSwitch toggle)
        {
            var applied = await _detail.ApplyCustomizeToggleAsync(viewModel);
            CustomizeStatusMessage.Text = _detail.CustomizeStatus;
            if (applied)
            {
                if (viewModel.Option.Id == TreasureTagAlertPolicy.QuietZoneOptionId)
                {
                    BindCustomizeCards();
                }

                return;
            }

            _suppressCustomizeEvents = true;
            toggle.IsOn = !toggle.IsOn;
            viewModel.IsOn = toggle.IsOn;
            _suppressCustomizeEvents = false;
        }

        private ExpandableBox CreatePenPressureAdvancedBox(CustomizeOptionViewModel viewModel)
        {
            _penPressureCurveImage = new Image
            {
                MaxWidth = SurfacePenPressureCurve.MaxGraphWidth,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 8, 0, 0)
            };
            UpdatePenPressureCurve((int)Math.Round(viewModel.SliderValue));
            return new ExpandableBox
            {
                Title = UiCopy.Get(UiStringKeys.CustomizePenPressureAdvanced),
                IconGlyph = SurfacePenPressureCurve.AdvancedGlyph,
                IsExpanded = true,
                Margin = new Thickness(0, 0, 0, 12),
                Body = _penPressureCurveImage
            };
        }

        private void UpdatePenPressureCurve(int level)
        {
            if (_penPressureCurveImage == null)
            {
                return;
            }

            _penPressureCurveImage.Source = new BitmapImage(
                new Uri(SurfacePenPressureCurve.UriFor(level)));
        }

        private ExpandableBox CreateJblEqualizerAdvancedBox()
        {
            var jbl = _detail as JblControlDetailViewModel;
            _jblEqualizerFamily = jbl == null ? JblEqFamily.None : jbl.EqualizerFamily;
            _jblEqualizerGains = jbl == null ? Array.Empty<float>() : (float[])jbl.EqualizerGains.Clone();
            var body = new StackPanel();
            _jblEqualizerCanvas = new Canvas
            {
                Width = NativeEqualizerGraph.MaxGraphWidth,
                Height = NativeEqualizerGraph.GraphHeight
            };
            _jblEqualizerCanvas.SizeChanged += (sender, args) => DrawJblEqualizer();
            _jblEqualizerCanvas.PointerPressed += JblEqualizerCanvas_PointerPressed;
            _jblEqualizerCanvas.PointerMoved += JblEqualizerCanvas_PointerMoved;
            _jblEqualizerCanvas.PointerReleased += JblEqualizerCanvas_PointerReleased;
            _jblEqualizerCanvas.PointerCanceled += JblEqualizerCanvas_PointerReleased;
            body.Children.Add(new Viewbox
            {
                Stretch = Stretch.Uniform,
                MaxWidth = NativeEqualizerGraph.MaxGraphWidth,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 0, 0, 12),
                Child = _jblEqualizerCanvas
            });

            _jblEqualizerSliders = new Slider[_jblEqualizerGains.Length];
            for (var index = 0; index < _jblEqualizerGains.Length; index++)
            {
                var band = index;
                var slider = new Slider
                {
                    Minimum = JblSpeakerCatalog.MinimumGain(_jblEqualizerFamily, band),
                    Maximum = JblSpeakerCatalog.MaximumGain(_jblEqualizerFamily),
                    StepFrequency = EqualizerStep(_jblEqualizerFamily),
                    Value = _jblEqualizerGains[band],
                    Header = JblSpeakerCatalog.BandLabel(_jblEqualizerFamily, band)
                };
                slider.ValueChanged += (sender, args) =>
                {
                    _jblEqualizerGains[band] = (float)slider.Value;
                    DrawJblEqualizer();
                };
                _jblEqualizerSliders[band] = slider;
                body.Children.Add(slider);
            }

            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var apply = new Button
            {
                Content = UiCopy.Get(UiStringKeys.CustomizeJblEqualizerApply),
                Margin = new Thickness(0, 8, 0, 0),
                HorizontalAlignment = SettingsLayout.StacksControlBelowCopy(windowWidth)
                    ? HorizontalAlignment.Stretch
                    : HorizontalAlignment.Left
            };
            apply.Click += async (sender, args) =>
            {
                if (jbl == null)
                {
                    return;
                }

                await jbl.ApplyEqualizerAsync(_jblEqualizerGains);
                CustomizeStatusMessage.Text = jbl.CustomizeStatus;
            };
            body.Children.Add(apply);

            return new ExpandableBox
            {
                Title = UiCopy.Get(UiStringKeys.CustomizeJblEqualizerAdvanced),
                IconGlyph = NativeEqualizerGraph.AdvancedGlyph,
                IsExpanded = true,
                Margin = new Thickness(0, 0, 0, 12),
                Body = body
            };
        }

        private void DrawJblEqualizer()
        {
            if (_jblEqualizerCanvas == null)
            {
                return;
            }

            _jblEqualizerCanvas.Children.Clear();
            var width = Math.Min(NativeEqualizerGraph.MaxGraphWidth, Math.Max(1, _jblEqualizerCanvas.ActualWidth));
            var height = Math.Max(1, _jblEqualizerCanvas.ActualHeight);
            var layout = NativeEqualizerGraph.LayoutForFamily(_jblEqualizerFamily, _jblEqualizerGains, width, height);
            var accent = (Brush)Application.Current.Resources["SystemControlForegroundAccentBrush"];
            var idle = (Brush)Application.Current.Resources["SystemControlBackgroundBaseMediumLowBrush"];
            var foreground = (Brush)Application.Current.Resources["SystemControlForegroundBaseHighBrush"];

            _jblEqualizerCanvas.Children.Add(CreateGraphLabel(layout.MaxLabel, 4, layout.PlotTop - 8, foreground));
            _jblEqualizerCanvas.Children.Add(CreateGraphLabel("dB", 8, layout.ZeroY - 8, foreground));
            _jblEqualizerCanvas.Children.Add(CreateGraphLabel(layout.MinLabel, 4, layout.PlotBottom - 10, foreground));

            var zeroLine = new Windows.UI.Xaml.Shapes.Line
            {
                X1 = layout.PlotLeft,
                X2 = layout.PlotRight,
                Y1 = layout.ZeroY,
                Y2 = layout.ZeroY,
                Stroke = idle,
                StrokeThickness = 1
            };
            _jblEqualizerCanvas.Children.Add(zeroLine);

            foreach (var tick in layout.Ticks)
            {
                var rectangle = new Windows.UI.Xaml.Shapes.Rectangle
                {
                    Width = tick.Width,
                    Height = tick.Height,
                    Fill = tick.IsLit ? accent : idle
                };
                Canvas.SetLeft(rectangle, tick.X);
                Canvas.SetTop(rectangle, tick.Y);
                _jblEqualizerCanvas.Children.Add(rectangle);
            }

            var polyline = new Windows.UI.Xaml.Shapes.Polyline
            {
                Stroke = accent,
                StrokeThickness = 2
            };
            foreach (var point in layout.Curve)
            {
                polyline.Points.Add(new Windows.Foundation.Point(point.X, point.Y));
            }

            _jblEqualizerCanvas.Children.Add(polyline);

            foreach (var column in layout.Columns)
            {
                var label = CreateGraphLabel(column.FrequencyLabel, column.CenterX - 14, layout.PlotBottom + 6, foreground);
                _jblEqualizerCanvas.Children.Add(label);
            }

            _jblEqualizerCanvas.Children.Add(CreateGraphLabel("Hz", (layout.PlotLeft + layout.PlotRight) / 2 - 8, height - 18, foreground));
        }

        private void JblEqualizerCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            _jblEqualizerDragging = true;
            _jblEqualizerCanvas?.CapturePointer(e.Pointer);
            ApplyEqualizerPointer(e);
        }

        private void JblEqualizerCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (_jblEqualizerDragging)
            {
                ApplyEqualizerPointer(e);
            }
        }

        private void JblEqualizerCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
        {
            _jblEqualizerDragging = false;
            _jblEqualizerCanvas?.ReleasePointerCapture(e.Pointer);
        }

        private void ApplyEqualizerPointer(PointerRoutedEventArgs e)
        {
            if (_jblEqualizerCanvas == null || _jblEqualizerGains.Length == 0)
            {
                return;
            }

            var point = e.GetCurrentPoint(_jblEqualizerCanvas).Position;
            var width = Math.Min(NativeEqualizerGraph.MaxGraphWidth, Math.Max(1, _jblEqualizerCanvas.ActualWidth));
            var height = Math.Max(1, _jblEqualizerCanvas.ActualHeight);
            var layout = NativeEqualizerGraph.LayoutForFamily(_jblEqualizerFamily, _jblEqualizerGains, width, height);
            var band = NativeEqualizerGraph.BandIndexFromX(layout, point.X);
            var gain = SnapEqualizerGain(NativeEqualizerGraph.GainFromY(layout, point.Y), band);
            _jblEqualizerGains[band] = gain;
            if (band < _jblEqualizerSliders.Length && _jblEqualizerSliders[band] != null)
            {
                _jblEqualizerSliders[band].Value = gain;
            }
            else
            {
                DrawJblEqualizer();
            }
        }

        private float SnapEqualizerGain(float gain, int band)
        {
            var minimum = JblSpeakerCatalog.MinimumGain(_jblEqualizerFamily, band);
            var maximum = JblSpeakerCatalog.MaximumGain(_jblEqualizerFamily);
            var step = (float)EqualizerStep(_jblEqualizerFamily);
            var snapped = (float)(Math.Round(gain / step) * step);
            if (snapped < minimum)
            {
                return minimum;
            }

            return snapped > maximum ? maximum : snapped;
        }

        private static double EqualizerStep(JblEqFamily family)
        {
            return family == JblEqFamily.PartyBoxSimple || family == JblEqFamily.LegacySimple || family == JblEqFamily.LegacyLevels
                ? 1
                : 0.5;
        }

        private static TextBlock CreateGraphLabel(string text, double left, double top, Brush foreground)
        {
            var label = new TextBlock
            {
                Text = text,
                FontSize = 12,
                Foreground = foreground
            };
            Canvas.SetLeft(label, left);
            Canvas.SetTop(label, top);
            return label;
        }

        private async System.Threading.Tasks.Task ApplySliderAsync(CustomizeOptionViewModel viewModel)
        {
            await _detail.ApplyCustomizeSliderAsync(viewModel);
            CustomizeStatusMessage.Text = _detail.CustomizeStatus;
        }

        private static Button CreateGattInfoButton(string tooltip)
        {
            var button = new Button
            {
                Width = 32,
                Height = 32,
                Padding = new Thickness(0),
                Margin = new Thickness(8, 0, 0, 0),
                Background = new SolidColorBrush(Colors.Transparent),
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Content = new TextBlock
                {
                    Text = "\uE946",
                    FontFamily = (FontFamily)Application.Current.Resources["IconFont"],
                    FontSize = 16,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            ToolTipService.SetToolTip(button, tooltip);
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(button, UiCopy.Get(UiStringKeys.DeviceGattInfo));
            Windows.UI.Xaml.Automation.AutomationProperties.SetHelpText(button, tooltip);
            return button;
        }

        private static TimeSpan ParseTime(string value, string fallback)
        {
            TimeSpan parsed;
            if (TimeSpan.TryParse(value, out parsed))
            {
                return parsed;
            }

            return TimeSpan.Parse(fallback);
        }

        private static string FormatTime(TimeSpan time)
        {
            return time.Hours.ToString("00") + ":" + time.Minutes.ToString("00");
        }
    }
}
