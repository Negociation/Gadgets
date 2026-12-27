using System;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Services
{
    public static class AccessoryLiveConnectionHub
    {
        public static event EventHandler<ConnectedDevice> Changed;

        public static event EventHandler ListingChanged;

        public static void Publish(ConnectedDevice device)
        {
            if (device == null)
            {
                return;
            }

            Changed?.Invoke(null, device);
        }

        public static void PublishListing()
        {
            ListingChanged?.Invoke(null, EventArgs.Empty);
        }
    }
}
