using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Views
{
    public static class DeviceCustomizeViewFactory
    {
        public static DeviceCustomizeView Create(AccessoryKind kind)
        {
            switch (DeviceViewCatalog.For(kind))
            {
                case DeviceViewFamily.SurfacePen:
                    return new SurfacePenCustomizeView();
                case DeviceViewFamily.SurfaceMouse:
                    return new SurfaceMouseCustomizeView();
                case DeviceViewFamily.SurfaceKeyboard:
                    return new SurfaceKeyboardCustomizeView();
                case DeviceViewFamily.TreasureTag:
                    return new TreasureTagCustomizeView();
                case DeviceViewFamily.WirelessCharger:
                    return new WirelessChargerCustomizeView();
                case DeviceViewFamily.ClassicAudio:
                    return new ClassicAudioCustomizeView();
                case DeviceViewFamily.JblControl:
                    return new JblControlCustomizeView();
                case DeviceViewFamily.PairFreeHeadset:
                    return new PairFreeHeadsetCustomizeView();
                default:
                    return new GenericCustomizeView();
            }
        }
    }
}
