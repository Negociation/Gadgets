using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiTreasureTagCopy
    {
        public static string Label(TreasureTagReminderIconKind kind)
        {
            switch (kind)
            {
                case TreasureTagReminderIconKind.Keys:
                    return UiCopy.Get(UiStringKeys.ChoiceKeys);
                case TreasureTagReminderIconKind.Wallet:
                    return UiCopy.Get(UiStringKeys.ChoiceWallet);
                case TreasureTagReminderIconKind.Bag:
                    return UiCopy.Get(UiStringKeys.ChoiceBag);
                case TreasureTagReminderIconKind.Backpack:
                    return UiCopy.Get(UiStringKeys.ChoiceBackpack);
                case TreasureTagReminderIconKind.Suitcase:
                    return UiCopy.Get(UiStringKeys.ChoiceSuitcase);
                case TreasureTagReminderIconKind.Umbrella:
                    return UiCopy.Get(UiStringKeys.ChoiceUmbrella);
                case TreasureTagReminderIconKind.Star:
                    return UiCopy.Get(UiStringKeys.ChoiceStar);
                case TreasureTagReminderIconKind.Heart:
                    return UiCopy.Get(UiStringKeys.ChoiceHeart);
                case TreasureTagReminderIconKind.Toy:
                    return UiCopy.Get(UiStringKeys.ChoiceToy);
                case TreasureTagReminderIconKind.Car:
                    return UiCopy.Get(UiStringKeys.ChoiceCar);
                case TreasureTagReminderIconKind.Bicycle:
                    return UiCopy.Get(UiStringKeys.ChoiceBicycle);
                case TreasureTagReminderIconKind.Custom:
                    return UiCopy.Get(UiStringKeys.ChoiceCustom);
                default:
                    return UiCopy.Get(UiStringKeys.ChoiceDefault);
            }
        }
    }
}
