namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class JblControlCustomizeView : DeviceCustomizeView
    {
        public JblControlCustomizeView()
        {
            InitializeComponent();
            CustomizeOptionsPanel = OptionsPanel;
            EqualizerHost = EqualizerPanel;
        }
    }
}
