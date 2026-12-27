using System;
using System.Collections.Generic;
using System.Linq;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class TreasureTagReminderIconResolver
    {
        public static async System.Threading.Tasks.Task<TreasureTagReminderVisual> ResolveAsync(
            string iconKey,
            string bluetoothAddress,
            ITreasureTagReminderStore store)
        {
            if (!TreasureTagComposedIcon.AppliesTo(iconKey) || store == null)
            {
                return TreasureTagReminderVisual.ForOther(iconKey);
            }

            await store.InitializeAsync();
            var selection = await store.LoadAsync(bluetoothAddress);
            return await FromSelectionAsync(iconKey, bluetoothAddress, selection);
        }

        public static async System.Threading.Tasks.Task<IReadOnlyDictionary<string, TreasureTagReminderVisual>> ResolveAllAsync(
            IEnumerable<DeviceGridItem> items,
            ITreasureTagReminderStore store)
        {
            var result = new Dictionary<string, TreasureTagReminderVisual>(StringComparer.OrdinalIgnoreCase);
            if (store == null)
            {
                return result;
            }

            var snapshot = (items ?? Array.Empty<DeviceGridItem>()).ToArray();
            if (!snapshot.Any(item => item != null && !item.IsAddDevice && TreasureTagComposedIcon.AppliesTo(item.IconKey)))
            {
                return result;
            }

            await store.InitializeAsync();
            var selections = (await store.LoadAllAsync())
                .ToDictionary(item => item.BluetoothAddress, StringComparer.OrdinalIgnoreCase);
            foreach (var item in snapshot)
            {
                if (item == null || item.IsAddDevice || !TreasureTagComposedIcon.AppliesTo(item.IconKey))
                {
                    continue;
                }

                selections.TryGetValue(item.BluetoothAddress, out var selection);
                result[item.BluetoothAddress] = await FromSelectionAsync(item.IconKey, item.BluetoothAddress, selection);
            }

            return result;
        }

        public static async System.Threading.Tasks.Task PersistCustomFileAsync(TreasureTagReminderSelection selection)
        {
            if (selection == null || selection.Kind != TreasureTagReminderIconKind.Custom)
            {
                return;
            }

            await TreasureTagCustomIconComposer.EnsureAsync(
                selection.BluetoothAddress,
                selection.CustomImageBytes,
                forceRewrite: true);
        }

        public static async System.Threading.Tasks.Task<string> ResolveCustomUriAsync(
            string bluetoothAddress,
            byte[] customImageBytes)
        {
            return await TreasureTagCustomIconComposer.EnsureAsync(bluetoothAddress, customImageBytes);
        }

        private static async System.Threading.Tasks.Task<TreasureTagReminderVisual> FromSelectionAsync(
            string iconKey,
            string bluetoothAddress,
            TreasureTagReminderSelection selection)
        {
            var kind = selection == null ? TreasureTagReminderIconKind.Default : selection.Kind;
            string customUri = null;
            if (kind == TreasureTagReminderIconKind.Custom && selection != null && selection.CustomImageBytes != null)
            {
                try
                {
                    customUri = await TreasureTagCustomIconComposer.EnsureAsync(bluetoothAddress, selection.CustomImageBytes);
                }
                catch (Exception)
                {
                    kind = TreasureTagReminderIconKind.Default;
                }
            }

            var overlayUri = TreasureTagComposedIcon.OverlayUri(kind, customUri);
            string liveTileUri;
            try
            {
                liveTileUri = await TreasureTagLiveTileComposer.EnsureAsync(iconKey, bluetoothAddress, overlayUri);
            }
            catch (Exception)
            {
                liveTileUri = TreasureTagComposedIcon.BaseUriForLiveTile(iconKey);
            }

            return new TreasureTagReminderVisual(kind, customUri, overlayUri, liveTileUri);
        }
    }

    public sealed class TreasureTagReminderVisual
    {
        public TreasureTagReminderVisual(
            TreasureTagReminderIconKind kind,
            string customUri,
            string overlayUri,
            string liveTileUri)
        {
            Kind = kind;
            CustomUri = customUri;
            OverlayUri = overlayUri;
            LiveTileUri = liveTileUri;
        }

        public TreasureTagReminderIconKind Kind { get; }

        public string CustomUri { get; }

        public string OverlayUri { get; }

        public string LiveTileUri { get; }

        public static TreasureTagReminderVisual ForOther(string iconKey)
        {
            return new TreasureTagReminderVisual(
                TreasureTagReminderIconKind.Default,
                null,
                null,
                ListingTileIcon.UriFor(iconKey));
        }
    }
}
