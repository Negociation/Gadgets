using System;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class TreasureTagProximityAnimationControl : UserControl
    {
        public TreasureTagProximityAnimationControl()
        {
            InitializeComponent();
        }

        public void SetKind(AccessoryKind kind)
        {
            EnsureLoaded();
            TagImage.Source = new BitmapImage(
                new Uri("ms-appx:///Assets/Oobe/" + TreasureTagProximityAnimation.TagImageKey(kind) + ".png"));
            TagMusicNote.Visibility = TreasureTagProximityAnimation.ShowsTagMusicNote(kind)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public void StartAnimation()
        {
            EnsureLoaded();
            ProximityStoryboard.Begin();
        }

        public void StopAnimation()
        {
            if (ProximityStoryboard == null)
            {
                return;
            }

            ProximityStoryboard.Stop();
        }

        private void EnsureLoaded()
        {
            if (AnimationRoot == null)
            {
                FindName(nameof(AnimationRoot));
            }
        }
    }
}
