using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class PairFreeHeadsetPageViewModel : DevicePageViewModel
    {
        public PairFreeHeadsetPageViewModel(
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

        public override void ApplyIdentity(string serialNumber, string firmwareVersion, string softwareVersion)
        {
            ApplyIdentityFromParent(serialNumber, firmwareVersion, softwareVersion);
        }

        private void ApplyMuteFromParent(bool isMuted)
        {
            base.ApplyMute(isMuted);
        }

        private void ApplyIdentityFromParent(string serialNumber, string firmwareVersion, string softwareVersion)
        {
            base.ApplyIdentity(serialNumber, firmwareVersion, softwareVersion);
        }
    }
}
