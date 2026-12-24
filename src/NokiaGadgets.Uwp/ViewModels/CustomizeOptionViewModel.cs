using System.ComponentModel;
using System.Runtime.CompilerServices;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class CustomizeOptionViewModel : INotifyPropertyChanged
    {
        private bool _isOn;
        private double _sliderValue;
        private string _textValue = string.Empty;
        private string _choiceValue = string.Empty;

        public CustomizeOptionViewModel(CustomizeOption option)
        {
            Option = option;
            Title = UiDeviceCopy.CustomizeTitle(option.Id, option.Title);
            Description = UiDeviceCopy.CustomizeDescription(option.Id, option.Description);
            IsToggle = option.ControlKind == CustomizeControlKind.Toggle;
            IsSlider = option.ControlKind == CustomizeControlKind.Slider;
            IsText = option.ControlKind == CustomizeControlKind.Text;
            IsChoice = option.ControlKind == CustomizeControlKind.Choice;
            IsTime = option.ControlKind == CustomizeControlKind.Time;
            IsAction = option.ControlKind == CustomizeControlKind.Action;
            IsInfo = option.ControlKind == CustomizeControlKind.Info;
            HasGattCommand = GattFeatureInfo.HasGatt(option.ServiceUuid, option.CharacteristicUuid);
            GattSummary = HasGattCommand
                ? option.ServiceUuid.Value.ToString("D").ToUpperInvariant() + " / " + option.CharacteristicUuid.Value.ToString("D").ToUpperInvariant()
                : UiCopy.Get(UiStringKeys.GattNoneSummary);
            GattTooltip = UiGattCopy.Tooltip(option.ServiceUuid, option.CharacteristicUuid);
            Minimum = option.Minimum;
            Maximum = option.Maximum;
            SliderValue = option.Minimum;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public CustomizeOption Option { get; }

        public string Title { get; }

        public string Description { get; }

        public bool IsToggle { get; }

        public bool IsSlider { get; }

        public bool IsText { get; }

        public bool IsChoice { get; }

        public bool IsTime { get; }

        public bool IsAction { get; }

        public bool IsInfo { get; }

        public bool HasGattCommand { get; }

        public string GattSummary { get; }

        public string GattTooltip { get; }

        public int Minimum { get; }

        public int Maximum { get; }

        public bool IsOn
        {
            get { return _isOn; }
            set { SetField(ref _isOn, value); }
        }

        public double SliderValue
        {
            get { return _sliderValue; }
            set { SetField(ref _sliderValue, value); }
        }

        public string TextValue
        {
            get { return _textValue; }
            set { SetField(ref _textValue, value); }
        }

        public string ChoiceValue
        {
            get { return _choiceValue; }
            set { SetField(ref _choiceValue, value); }
        }

        private void SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
