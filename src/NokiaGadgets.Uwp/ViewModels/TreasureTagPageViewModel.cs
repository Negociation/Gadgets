using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class TreasureTagPageViewModel : DevicePageViewModel
    {
        public TreasureTagPageViewModel(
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

        public override void ApplyReminderOverlay(string overlayUri)
        {
            ApplyReminderOverlayFromParent(overlayUri);
        }

        private void ApplyMuteFromParent(bool isMuted)
        {
            base.ApplyMute(isMuted);
        }

        private void ApplyReminderOverlayFromParent(string overlayUri)
        {
            base.ApplyReminderOverlay(overlayUri);
        }
    }
}
