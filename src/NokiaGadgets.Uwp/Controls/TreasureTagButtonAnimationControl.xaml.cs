using System;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class TreasureTagButtonAnimationControl : UserControl
    {
        public TreasureTagButtonAnimationControl()
        {
            InitializeComponent();
        }

        public void SetKind(AccessoryKind kind)
        {
            EnsureLoaded();
            TagImage.Source = new BitmapImage(
                new Uri("ms-appx:///Assets/Oobe/" + TreasureTagProximityAnimation.TagImageKey(kind) + ".png"));
            TagImage.Margin = kind == AccessoryKind.TreasureTag
                ? new Thickness(159, 215, 123, 348)
                : new Thickness(124, 230, 153, 333);
        }

        public void StartAnimation()
        {
            EnsureLoaded();
            ButtonStoryboard.Begin();
        }

        public void StopAnimation()
        {
            if (ButtonStoryboard == null)
            {
                return;
            }

            ButtonStoryboard.Stop();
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
