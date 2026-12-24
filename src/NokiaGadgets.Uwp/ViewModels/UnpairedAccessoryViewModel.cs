using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class UnpairedAccessoryViewModel
    {
        public UnpairedAccessoryViewModel(UnpairedAccessory accessory)
        {
            Accessory = accessory;
            DisplayName = accessory.Name;
            AddressText = accessory.BluetoothAddress;
        }

        public UnpairedAccessory Accessory { get; }

        public string DisplayName { get; }

        public string AddressText { get; }
    }
}
