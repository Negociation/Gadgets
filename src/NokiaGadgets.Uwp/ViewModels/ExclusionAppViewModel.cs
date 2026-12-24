using System;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using Windows.UI.Xaml.Media;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class ExclusionAppViewModel : Observable
    {
        private bool _isExcluded;
        private ImageSource _icon;
        private readonly bool _inclusionMode;

        public ExclusionAppViewModel(
            string appId,
            string appName,
            bool isExcluded,
            int ignoredCount,
            DateTime? lastBlinkBlockedAtUtc,
            bool inclusionMode = false)
        {
            AppId = appId;
            AppName = appName;
            DisplayName = NotificationAppCatalog.ResolveDisplayName(appId, appName);
            _isExcluded = isExcluded;
            _inclusionMode = inclusionMode;
            IgnoredCount = ignoredCount < 0 ? 0 : ignoredCount;
            LastBlinkBlockedAtUtc = lastBlinkBlockedAtUtc;
        }

        public string AppId { get; }

        public string AppName { get; }

        public string DisplayName { get; }

        public int IgnoredCount { get; }

        public DateTime? LastBlinkBlockedAtUtc { get; private set; }

        public ImageSource Icon
        {
            get => _icon;
            private set
            {
                if (Set(ref _icon, value))
                {
                    OnPropertyChanged(nameof(HasIcon));
                }
            }
        }

        public bool HasIcon => Icon != null;

        public void SetIcon(ImageSource icon)
        {
            Icon = icon;
        }

        public string IgnoredText
        {
            get
            {
                if (_inclusionMode)
                {
                    return string.Empty;
                }

                return IgnoredCount == 1
                    ? UiCopy.Get(UiStringKeys.DeviceExclusionIgnoredOne)
                    : UiCopy.Format(UiStringKeys.DeviceExclusionIgnoredMany, IgnoredCount);
            }
        }

        public string StatusText
        {
            get
            {
                if (_inclusionMode)
                {
                    return UiCopy.Get(_isExcluded
                        ? UiStringKeys.DeviceInclusionStatusAlerting
                        : UiStringKeys.DeviceInclusionStatusSilent);
                }

                return UiCopy.Get(_isExcluded
                    ? UiStringKeys.DeviceExclusionStatusBlocked
                    : UiStringKeys.DeviceExclusionStatusBlinking);
            }
        }

        public bool ShowsBlockedSince => !_inclusionMode;

        public string BlockedSinceText
        {
            get
            {
                if (_inclusionMode)
                {
                    return string.Empty;
                }

                var visible = ExclusionBlockStamp.VisibleSince(_isExcluded, LastBlinkBlockedAtUtc);
                if (visible == null)
                {
                    return UiCopy.Get(UiStringKeys.DeviceExclusionDialogSinceUnknown);
                }

                return UiCopy.Format(
                    UiStringKeys.DeviceExclusionDialogSince,
                    visible.Value.ToLocalTime().ToString("g"));
            }
        }

        public bool IsExcluded
        {
            get => _isExcluded;
            set
            {
                if (Set(ref _isExcluded, value))
                {
                    OnPropertyChanged(nameof(StatusText));
                    OnPropertyChanged(nameof(BlockedSinceText));
                }
            }
        }

        public void MarkBlocked(DateTime blockedAtUtc)
        {
            LastBlinkBlockedAtUtc = blockedAtUtc;
            OnPropertyChanged(nameof(BlockedSinceText));
        }
    }
}
