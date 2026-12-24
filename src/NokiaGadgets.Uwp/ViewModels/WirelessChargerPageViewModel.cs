using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class WirelessChargerPageViewModel : DevicePageViewModel
    {
        public WirelessChargerPageViewModel(
            DevicePageModel model,
            AccessoryProfile profile,
            AccessoryExperience experience,
            string displayName)
            : base(model, profile, experience, displayName)
        {
        }

        public override void ApplyMute(bool isMuted)
        {
            ApplyMuteFromParent(isMuted);
        }

        private void ApplyMuteFromParent(bool isMuted)
        {
            base.ApplyMute(isMuted);
        }
    }
}
