using System.Collections.Generic;
using System.Windows.Input;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class CustomizeOptionCard : UserControl
    {
        public static readonly DependencyProperty OptionIdProperty = DependencyProperty.Register(
            nameof(OptionId),
            typeof(string),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty TextCommitCommandProperty = DependencyProperty.Register(
            nameof(TextCommitCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        public static readonly DependencyProperty ToggleCommandProperty = DependencyProperty.Register(
            nameof(ToggleCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        public static readonly DependencyProperty SliderApplyCommandProperty = DependencyProperty.Register(
            nameof(SliderApplyCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        public static readonly DependencyProperty SliderChangedCommandProperty = DependencyProperty.Register(
            nameof(SliderChangedCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        public static readonly DependencyProperty ChoiceCommandProperty = DependencyProperty.Register(
            nameof(ChoiceCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        public static readonly DependencyProperty TimeCommandProperty = DependencyProperty.Register(
            nameof(TimeCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(
            nameof(ActionCommand),
            typeof(ICommand),
            typeof(CustomizeOptionCard),
            new PropertyMetadata(null));

        private bool _suppressEvents;

        public CustomizeOptionCard()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            ApplyButton.Content = UiCopy.Get(UiStringKeys.DeviceApply);
            ApplyCompactLayout();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyCompactLayout();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyCompactLayout();
        }

        private void ApplyCompactLayout()
        {
            var windowWidth = CompactOptionChrome.ResolveWindowWidth(this);
            CompactOptionChrome.ApplyToggleLabels(
                ValueToggle,
                SettingsLayout.HidesToggleLabels(windowWidth),
                UiCopy.Get(UiStringKeys.SettingsOn),
                UiCopy.Get(UiStringKeys.SettingsOff));
            var stretchButtons = SettingsLayout.StacksControlBelowCopy(windowWidth);
            ApplyButton.HorizontalAlignment = stretchButtons
                ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Left;
            ActionButton.HorizontalAlignment = stretchButtons
                ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Left;
        }

        public string OptionId
        {
            get { return (string)GetValue(OptionIdProperty); }
            set { SetValue(OptionIdProperty, value); }
        }

        public ICommand TextCommitCommand
        {
            get { return (ICommand)GetValue(TextCommitCommandProperty); }
            set { SetValue(TextCommitCommandProperty, value); }
        }

        public ICommand ToggleCommand
        {
            get { return (ICommand)GetValue(ToggleCommandProperty); }
            set { SetValue(ToggleCommandProperty, value); }
        }

        public ICommand SliderApplyCommand
        {
            get { return (ICommand)GetValue(SliderApplyCommandProperty); }
            set { SetValue(SliderApplyCommandProperty, value); }
        }

        public ICommand SliderChangedCommand
        {
            get { return (ICommand)GetValue(SliderChangedCommandProperty); }
            set { SetValue(SliderChangedCommandProperty, value); }
        }

        public ICommand ChoiceCommand
        {
            get { return (ICommand)GetValue(ChoiceCommandProperty); }
            set { SetValue(ChoiceCommandProperty, value); }
        }

        public ICommand TimeCommand
        {
            get { return (ICommand)GetValue(TimeCommandProperty); }
            set { SetValue(TimeCommandProperty, value); }
        }

        public ICommand ActionCommand
        {
            get { return (ICommand)GetValue(ActionCommandProperty); }
            set { SetValue(ActionCommandProperty, value); }
        }

        public CustomizeOptionViewModel ViewModel { get; private set; }

        public TextBox TextEditor => ValueBox;

        public ToggleSwitch ToggleEditor => ValueToggle;

        public Slider SliderEditor => ValueSlider;

        public ComboBox ChoiceEditor => ValueCombo;

        public TimePicker TimeEditor => ValueTime;

        public ContentPresenter ExtraContent => ExtraHost;

        public void Bind(
            CustomizeOptionViewModel viewModel,
            IReadOnlyList<string> displayedChoices,
            bool usesReminderGrid)
        {
            ViewModel = viewModel;
            OptionId = viewModel.Option.Id;
            TitleBlock.Text = viewModel.Title;
            DescriptionBlock.Text = viewModel.Description;
            ToolTipService.SetToolTip(GattInfoButton, viewModel.GattTooltip);
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(GattInfoButton, UiCopy.Get(UiStringKeys.DeviceGattInfo));
            Windows.UI.Xaml.Automation.AutomationProperties.SetHelpText(GattInfoButton, viewModel.GattTooltip);

            _suppressEvents = true;
            HideEditors();
            ExtraHost.Content = null;

            if (viewModel.IsText)
            {
                ValueBox.Text = viewModel.TextValue;
                ValueBox.Visibility = Visibility.Visible;
            }
            else if (viewModel.IsToggle)
            {
                ValueToggle.IsOn = viewModel.IsOn;
                ValueToggle.Visibility = Visibility.Visible;
            }
            else if (viewModel.IsSlider)
            {
                ValueSlider.Minimum = viewModel.Minimum;
                ValueSlider.Maximum = viewModel.Maximum;
                ValueSlider.StepFrequency = viewModel.Option.Id == SurfaceMouseSettings.DpiOptionId
                    ? SurfaceMouse2022Hid.DpiStep
                    : 1;
                ValueSlider.Value = viewModel.SliderValue;
                SliderHost.Visibility = Visibility.Visible;
            }
            else if (viewModel.IsChoice && usesReminderGrid)
            {
                ExtraHost.Visibility = Visibility.Visible;
            }
            else if (viewModel.IsChoice)
            {
                ValueCombo.Items.Clear();
                if (displayedChoices != null)
                {
                    foreach (var choice in displayedChoices)
                    {
                        ValueCombo.Items.Add(choice);
                    }
                }

                var displayedChoice = UiChoiceMap.ToDisplay(viewModel.ChoiceValue);
                if (!string.IsNullOrWhiteSpace(displayedChoice) && ValueCombo.Items.Contains(displayedChoice))
                {
                    ValueCombo.SelectedItem = displayedChoice;
                }
                else if (ValueCombo.Items.Count > 0)
                {
                    ValueCombo.SelectedIndex = 0;
                }

                ValueCombo.Visibility = Visibility.Visible;
            }
            else if (viewModel.IsTime)
            {
                ValueTime.Time = ParseTime(viewModel.TextValue);
                ValueTime.Visibility = Visibility.Visible;
            }
            else if (viewModel.IsAction)
            {
                ActionButton.Content = viewModel.Title;
                ActionButton.Visibility = Visibility.Visible;
            }

            _suppressEvents = false;
        }

        public void SetToggle(bool isOn)
        {
            _suppressEvents = true;
            ValueToggle.IsOn = isOn;
            _suppressEvents = false;
        }

        public void SetChoice(string displayed)
        {
            _suppressEvents = true;
            ValueCombo.SelectedItem = displayed;
            _suppressEvents = false;
        }

        public void SetTime(System.TimeSpan time)
        {
            _suppressEvents = true;
            ValueTime.Time = time;
            _suppressEvents = false;
        }

        private void HideEditors()
        {
            ValueBox.Visibility = Visibility.Collapsed;
            ValueToggle.Visibility = Visibility.Collapsed;
            SliderHost.Visibility = Visibility.Collapsed;
            ValueCombo.Visibility = Visibility.Collapsed;
            ValueTime.Visibility = Visibility.Collapsed;
            ActionButton.Visibility = Visibility.Collapsed;
        }

        private void ValueBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null)
            {
                return;
            }

            ViewModel.TextValue = ValueBox.Text;
            Execute(TextCommitCommand);
        }

        private void ValueToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents || ViewModel == null)
            {
                return;
            }

            ViewModel.IsOn = ValueToggle.IsOn;
            Execute(ToggleCommand);
        }

        private void ValueSlider_ValueChanged(object sender, Windows.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (_suppressEvents || ViewModel == null)
            {
                return;
            }

            ViewModel.SliderValue = ValueSlider.Value;
            Execute(SliderChangedCommand);
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null)
            {
                return;
            }

            ViewModel.SliderValue = ValueSlider.Value;
            Execute(SliderApplyCommand);
        }

        private void ValueCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressEvents || ViewModel == null || ValueCombo.SelectedItem == null)
            {
                return;
            }

            ViewModel.ChoiceValue = UiChoiceMap.ToStored(ValueCombo.SelectedItem.ToString());
            Execute(ChoiceCommand);
        }

        private void ValueTime_TimeChanged(object sender, TimePickerValueChangedEventArgs e)
        {
            if (_suppressEvents || ViewModel == null)
            {
                return;
            }

            ViewModel.TextValue = FormatTime(e.NewTime);
            Execute(TimeCommand);
        }

        private void ActionButton_Click(object sender, RoutedEventArgs e)
        {
            Execute(ActionCommand);
        }

        private static void Execute(ICommand command)
        {
            if (command != null && command.CanExecute(null))
            {
                command.Execute(null);
            }
        }

        private static System.TimeSpan ParseTime(string value)
        {
            System.TimeSpan parsed;
            if (System.TimeSpan.TryParse(value, out parsed))
            {
                return parsed;
            }

            return System.TimeSpan.Zero;
        }

        private static string FormatTime(System.TimeSpan time)
        {
            return time.Hours.ToString("00") + ":" + time.Minutes.ToString("00");
        }
    }
}
