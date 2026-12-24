using System.Collections.Generic;
using NokiaGadgets.Uwp.Controls;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Views
{
    public class DeviceCustomizeView : UserControl
    {
        public StackPanel CustomizeOptionsPanel { get; protected set; }

        public ExpandableBox PenPressureBox { get; protected set; }

        public Image PenPressureCurveImage { get; protected set; }

        public StackPanel EqualizerHost { get; protected set; }

        public IReadOnlyList<CustomizeOptionCard> DeclaredOptionCards()
        {
            var cards = new List<CustomizeOptionCard>();
            if (CustomizeOptionsPanel == null)
            {
                return cards;
            }

            foreach (var child in CustomizeOptionsPanel.Children)
            {
                var card = child as CustomizeOptionCard;
                if (card != null)
                {
                    cards.Add(card);
                }
            }

            return cards;
        }
    }
}
