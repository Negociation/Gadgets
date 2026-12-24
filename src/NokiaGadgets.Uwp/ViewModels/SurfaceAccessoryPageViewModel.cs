using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class SurfaceAccessoryPageViewModel : DevicePageViewModel
    {
        public SurfaceAccessoryPageViewModel(
            DevicePageModel model,
            AccessoryProfile profile,
            AccessoryExperience experience,
            string displayName)
            : base(model, profile, experience, displayName)
        {
        }

        public override void ApplyIdentity(string serialNumber, string firmwareVersion, string softwareVersion)
        {
            ApplyIdentityFromParent(serialNumber, firmwareVersion, softwareVersion);
        }

        private void ApplyIdentityFromParent(string serialNumber, string firmwareVersion, string softwareVersion)
        {
            base.ApplyIdentity(serialNumber, firmwareVersion, softwareVersion);
        }
    }
}
