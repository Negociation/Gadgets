using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Devices.Geolocation;
using Windows.Devices.WiFi;
using Windows.Networking.Connectivity;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtWifiNetworkService : ICurrentWifiNetwork
    {
        public static WinRtWifiNetworkService Shared { get; } = new WinRtWifiNetworkService();

        private WinRtWifiNetworkService()
        {
            NetworkInformation.NetworkStatusChanged += sender => RefreshCurrentSsid();
            RefreshCurrentSsid();
        }

        public string? CurrentSsid { get; private set; }

        public void RefreshCurrentSsid()
        {
            try
            {
                var profile = NetworkInformation.GetInternetConnectionProfile();
                if (profile == null || !profile.IsWlanConnectionProfile || profile.WlanConnectionProfileDetails == null)
                {
                    CurrentSsid = null;
                    return;
                }

                var ssid = profile.WlanConnectionProfileDetails.GetConnectedSsid();
                CurrentSsid = string.IsNullOrWhiteSpace(ssid) ? null : ssid.Trim();
            }
            catch (Exception)
            {
                CurrentSsid = null;
            }
        }

        public async Task<WifiScanResult> ScanAsync()
        {
            await RequestLocationAsync().ConfigureAwait(false);
            RefreshCurrentSsid();

            try
            {
                var access = await WiFiAdapter.RequestAccessAsync();
                if (access != WiFiAccessStatus.Allowed)
                {
                    return WifiScanResult.Denied();
                }

                var adapters = await WiFiAdapter.FindAllAdaptersAsync();
                if (adapters == null || adapters.Count == 0)
                {
                    return WifiScanResult.WifiOff();
                }

                var adapter = adapters[0];
                await adapter.ScanAsync();
                var networks = new Dictionary<string, NearbyWifiNetwork>(StringComparer.OrdinalIgnoreCase);
                foreach (var network in adapter.NetworkReport.AvailableNetworks)
                {
                    if (network == null || string.IsNullOrWhiteSpace(network.Ssid))
                    {
                        continue;
                    }

                    var ssid = network.Ssid.Trim();
                    var bars = BarsFromRssi(network.NetworkRssiInDecibelMilliwatts);
                    var connected = string.Equals(ssid, CurrentSsid, StringComparison.OrdinalIgnoreCase);
                    if (!networks.TryGetValue(ssid, out var existing) || bars > existing.SignalBars)
                    {
                        networks[ssid] = new NearbyWifiNetwork(ssid, bars, connected);
                    }
                }

                return WifiScanResult.Ready(networks.Values.OrderByDescending(item => item.SignalBars).ThenBy(item => item.Ssid).ToList());
            }
            catch (Exception)
            {
                return WifiScanResult.WifiOff();
            }
        }

        private static async Task RequestLocationAsync()
        {
            try
            {
                await Geolocator.RequestAccessAsync();
            }
            catch (Exception)
            {
            }
        }

        private static int BarsFromRssi(double rssi)
        {
            if (rssi >= -55)
            {
                return 4;
            }

            if (rssi >= -66)
            {
                return 3;
            }

            if (rssi >= -77)
            {
                return 2;
            }

            if (rssi >= -88)
            {
                return 1;
            }

            return 0;
        }
    }

    public sealed class WifiScanResult
    {
        private WifiScanResult(IReadOnlyList<NearbyWifiNetwork> networks, bool wifiOff, bool accessDenied)
        {
            Networks = networks;
            IsWifiOff = wifiOff;
            IsAccessDenied = accessDenied;
        }

        public IReadOnlyList<NearbyWifiNetwork> Networks { get; }

        public bool IsWifiOff { get; }

        public bool IsAccessDenied { get; }

        public static WifiScanResult Ready(IReadOnlyList<NearbyWifiNetwork> networks)
        {
            return new WifiScanResult(networks ?? Array.Empty<NearbyWifiNetwork>(), wifiOff: false, accessDenied: false);
        }

        public static WifiScanResult WifiOff()
        {
            return new WifiScanResult(Array.Empty<NearbyWifiNetwork>(), wifiOff: true, accessDenied: false);
        }

        public static WifiScanResult Denied()
        {
            return new WifiScanResult(Array.Empty<NearbyWifiNetwork>(), wifiOff: false, accessDenied: true);
        }
    }
}
