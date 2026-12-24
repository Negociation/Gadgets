using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class RelatedSupportSection : UserControl
    {
        public RelatedSupportSection()
        {
            InitializeComponent();
        }

        public event RoutedEventHandler ExpandedChanged;

        private void SupportBox_ExpandedChanged(object sender, RoutedEventArgs e)
        {
            ExpandedChanged?.Invoke(this, e);
        }
    }
}
