namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class SurfacePenCustomizeView : DeviceCustomizeView
    {
        public SurfacePenCustomizeView()
        {
            InitializeComponent();
            CustomizeOptionsPanel = OptionsPanel;
            PenPressureBox = PressureAdvancedBox;
            PenPressureCurveImage = PressureCurveImage;
        }
    }
}
