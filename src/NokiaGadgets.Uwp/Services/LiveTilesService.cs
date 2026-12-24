using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Data.Xml.Dom;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Notifications;
using Windows.UI.StartScreen;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class LiveTilesService : ILiveTilesService
    {
        private readonly object _sync = new object();
        private readonly ITreasureTagReminderStore _reminderIcons;
        private readonly IDeviceOptionSettings _settings;
        private bool _initialized;

        public LiveTilesService(ITreasureTagReminderStore reminderIcons, IDeviceOptionSettings settings)
        {
            _reminderIcons = reminderIcons;
            _settings = settings;
        }

        public void Initialize()
        {
            lock (_sync)
            {
                if (_initialized)
                {
                    return;
                }

                try
                {
                    TileUpdateManager.CreateTileUpdaterForApplication().EnableNotificationQueue(true);
                }
                catch (Exception exception)
                {
                    RuntimeExceptionLog.Write("LiveTilesService.Initialize", exception);
                }

                _initialized = true;
            }
        }

        public async Task RefreshAsync(IReadOnlyList<ConnectedDevice> devices, IReadOnlyList<string> pinnedAddresses)
        {
            Initialize();
            var list = devices ?? Array.Empty<ConnectedDevice>();
            UpdateApplication(list);

            var pinned = new HashSet<string>(pinnedAddresses ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var device in list.Where(item => pinned.Contains(item.BluetoothAddress)))
            {
                await UpdateSecondaryAsync(device).ConfigureAwait(true);
            }
        }

        public async Task<bool> PinAsync(ConnectedDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var snapshot = await CreateDeviceSnapshotAsync(device);
            if (SecondaryTile.Exists(snapshot.TileId))
            {
                await UpdateSecondaryAsync(device).ConfigureAwait(true);
                return true;
            }

            var tile = CreateSecondaryTile(snapshot);
            var created = await tile.RequestCreateAsync();
            if (created)
            {
                await UpdateSecondaryAsync(device).ConfigureAwait(true);
            }

            return created;
        }

        public async Task UnpinAsync(string bluetoothAddress)
        {
            var tileId = LiveTileFactory.TileIdFor(bluetoothAddress);
            if (!SecondaryTile.Exists(tileId))
            {
                return;
            }

            var tile = new SecondaryTile(tileId);
            await tile.RequestDeleteAsync();
        }

        private void UpdateApplication(IReadOnlyList<ConnectedDevice> devices)
        {
            try
            {
                var snapshot = LiveTileFactory.ForApplication(
                    devices,
                    UiCopy.Get(UiStringKeys.ListingConnectedOne),
                    UiCopy.Get(UiStringKeys.ListingConnectedMany));
                var updater = TileUpdateManager.CreateTileUpdaterForApplication();
                updater.EnableNotificationQueue(true);
                updater.Clear();
                updater.Update(CreateNotification(CombineBindings(snapshot)));
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("LiveTilesService.UpdateApplication", exception);
            }
        }

        private async Task UpdateSecondaryAsync(ConnectedDevice device)
        {
            var snapshot = await CreateDeviceSnapshotAsync(device);
            if (!SecondaryTile.Exists(snapshot.TileId))
            {
                return;
            }

            try
            {
                var tile = new SecondaryTile(snapshot.TileId)
                {
                    DisplayName = snapshot.DisplayName
                };
                tile.VisualElements.BackgroundColor = snapshot.BackgroundColor == "transparent"
                    ? Colors.Transparent
                    : Colors.Black;
                tile.VisualElements.ForegroundText = ForegroundText.Light;
                await tile.UpdateAsync();

                var updater = TileUpdateManager.CreateTileUpdaterForSecondaryTile(snapshot.TileId);
                updater.EnableNotificationQueue(true);
                updater.Clear();
                if (snapshot.SmallRotates)
                {
                    foreach (var xml in snapshot.SmallQueueXml)
                    {
                        updater.Update(CreateNotification(MergeSmallInto(snapshot, xml)));
                    }
                }
                else
                {
                    updater.Update(CreateNotification(CombineBindings(snapshot)));
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("LiveTilesService.UpdateSecondary", exception);
            }
        }

        private static SecondaryTile CreateSecondaryTile(LiveTileSnapshot snapshot)
        {
            var logo = new Uri(snapshot.IconUri);
            var tile = new SecondaryTile(
                snapshot.TileId,
                snapshot.DisplayName,
                snapshot.Arguments,
                logo,
                TileSize.Square150x150);
            tile.VisualElements.Square71x71Logo = logo;
            tile.VisualElements.Square44x44Logo = logo;
            tile.VisualElements.Wide310x150Logo = logo;
            tile.VisualElements.Square310x310Logo = logo;
            tile.VisualElements.ShowNameOnSquare150x150Logo = true;
            tile.VisualElements.ShowNameOnWide310x150Logo = true;
            tile.VisualElements.ShowNameOnSquare310x310Logo = true;
            tile.VisualElements.BackgroundColor = snapshot.BackgroundColor == "transparent"
                ? Colors.Transparent
                : Colors.Black;
            tile.VisualElements.ForegroundText = ForegroundText.Light;
            return tile;
        }

        private static string CombineBindings(LiveTileSnapshot snapshot)
        {
            return "<tile><visual branding=\"nameAndLogo\">" +
                   ExtractBinding(snapshot.MediumXml) +
                   ExtractBinding(snapshot.WideXml) +
                   ExtractBinding(snapshot.LargeXml) +
                   "</visual></tile>";
        }

        private static string MergeSmallInto(LiveTileSnapshot snapshot, string smallXml)
        {
            return "<tile><visual branding=\"none\">" +
                   ExtractBinding(smallXml) +
                   ExtractBinding(snapshot.MediumXml) +
                   ExtractBinding(snapshot.WideXml) +
                   ExtractBinding(snapshot.LargeXml) +
                   "</visual></tile>";
        }

        private static string ExtractBinding(string xml)
        {
            var start = xml.IndexOf("<binding", StringComparison.Ordinal);
            var end = xml.IndexOf("</binding>", StringComparison.Ordinal);
            if (start < 0 || end < 0)
            {
                return string.Empty;
            }

            return xml.Substring(start, end - start + "</binding>".Length);
        }

        private async Task<LiveTileSnapshot> CreateDeviceSnapshotAsync(ConnectedDevice device)
        {
            var profile = NokiaAccessoryCatalog.Resolve(device);
            var visual = await TreasureTagReminderIconResolver.ResolveAsync(
                profile.IconKey,
                device.BluetoothAddress,
                _reminderIcons);
            return LiveTileFactory.ForDevice(
                device,
                ReadCustomName(device.BluetoothAddress),
                UiCopy.Get(UiStringKeys.StatusConnected),
                UiCopy.Get(UiStringKeys.StatusDisconnected),
                visual.Kind,
                visual.LiveTileUri,
                TreasureTagMuteChrome.IsMuted(_settings.Read(device.BluetoothAddress, DeviceNotificationCatalog.MuteOptionId, "0")),
                UiCopy.Get(UiStringKeys.DeviceMuteActive),
                UiCopy.Get(UiStringKeys.DeviceMuteSilenced));
        }

        private string ReadCustomName(string bluetoothAddress)
        {
            var stored = _settings.Read(bluetoothAddress, "accessory-name", string.Empty);
            return string.IsNullOrWhiteSpace(stored) ? null : stored;
        }

        private static TileNotification CreateNotification(string xml)
        {
            var document = new XmlDocument();
            document.LoadXml(xml);
            return new TileNotification(document)
            {
                ExpirationTime = DateTimeOffset.UtcNow.AddDays(1)
            };
        }
    }
}
