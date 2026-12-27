using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class JblControlDetailViewModel : DeviceDetailViewModel
    {
        private static readonly TimeSpan ExchangeTimeout = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan PartyBoxHeartbeatInterval = TimeSpan.FromSeconds(5);
        private CancellationTokenSource _partyBoxHeartbeat;

        public JblControlDetailViewModel(
            DeviceCatalogService catalog,
            IGattAccessoryClient gatt,
            IBluetoothConnectionController connections,
            ILiveTilesService liveTiles,
            IAccessoryNotificationService notifications,
            IDeviceOptionSettings settings,
            ChargerBlinkWriter blink,
            INotificationExclusionHistoryStore exclusionHistory,
            ILastKnownLocationStore locations,
            IDialogService dialogs,
            INotificationAppIconLoader icons,
            ITreasureTagReminderStore reminderIcons)
            : base(
                catalog,
                gatt,
                connections,
                liveTiles,
                notifications,
                settings,
                blink,
                exclusionHistory,
                locations,
                dialogs,
                icons,
                reminderIcons)
        {
        }

        public float[] EqualizerGains { get; private set; } = Array.Empty<float>();

        public JblEqFamily EqualizerFamily =>
            Page == null ? JblEqFamily.None : JblSpeakerCatalog.FamilyFor(Page.Profile.Kind, Page.HardwareName);

        public override async Task LoadAsync()
        {
            await LoadFromParentAsync();
            await LoadJblStateAsync();
            StartPartyBoxHeartbeat();
        }

        public override async Task ReloadAsync()
        {
            await ReloadFromParentAsync();
            await LoadJblStateAsync();
            StartPartyBoxHeartbeat();
        }

        public void StartPartyBoxHeartbeat()
        {
            StopPartyBoxHeartbeat();
            if (Page == null || Page.Profile.Kind != AccessoryKind.JblPartyBox)
            {
                return;
            }

            _partyBoxHeartbeat = new CancellationTokenSource();
            _ = RunPartyBoxHeartbeatAsync(_partyBoxHeartbeat.Token);
        }

        public void StopPartyBoxHeartbeat()
        {
            if (_partyBoxHeartbeat == null)
            {
                return;
            }

            _partyBoxHeartbeat.Cancel();
            _partyBoxHeartbeat.Dispose();
            _partyBoxHeartbeat = null;
        }

        public async Task ApplyEqualizerAsync(float[] gains)
        {
            if (Page == null)
            {
                return;
            }

            EqualizerGains = gains;
            SaveSetting("jbl-equalizer", JblSpeakerCatalog.Serialize(gains));
            var frame = JblPortableEq.Write(EqualizerFamily, gains);
            if (frame.Length == 0)
            {
                SetCustomizeStatus("Este modelo JBL não expõe equalizer pelo protocolo atual.");
                return;
            }

            try
            {
                await Gatt.WriteBytesAsync(Address, JblUuids.ControlService, JblUuids.Write, frame, false);
                SetCustomizeStatus("Equalizador enviado ao aparelho.");
            }
            catch (Exception exception)
            {
                SetCustomizeStatus(exception.Message);
            }
        }

        public async Task<bool> ApplyJblToggleAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return false;
            }

            byte[] frame = null;
            switch (viewModel.Option.Id)
            {
                case "jbl-mute":
                    frame = JblPartyBoxProtocol.SetMute(viewModel.IsOn);
                    break;
                case "jbl-feedback-tone":
                    frame = JblPartyBoxProtocol.SetFeedbackTone(viewModel.IsOn);
                    break;
                case "jbl-volume-boost":
                    frame = JblPartyBoxProtocol.SetVolumeBoost(viewModel.IsOn);
                    break;
                case "jbl-lock-panel":
                    frame = JblPartyBoxProtocol.SetLockPanel(viewModel.IsOn);
                    break;
                case "jbl-lights":
                    frame = JblPartyBoxProtocol.SetLightSwitch(viewModel.IsOn);
                    break;
            }

            return await SendFrameAsync(viewModel.Option.Id, viewModel.IsOn ? "1" : "0", frame);
        }

        public async Task ApplyJblSliderAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return;
            }

            if (viewModel.Option.Id == "jbl-volume")
            {
                await SendFrameAsync("jbl-volume", ((int)viewModel.SliderValue).ToString(), JblPartyBoxProtocol.SetVolume((int)viewModel.SliderValue));
            }
        }

        public async Task ApplyJblChoiceAsync(CustomizeOptionViewModel viewModel)
        {
            if (viewModel == null)
            {
                return;
            }

            byte[] frame = null;
            switch (viewModel.Option.Id)
            {
                case "jbl-bass-boost":
                    frame = JblPartyBoxProtocol.SetBassBoost(BassLevel(viewModel.ChoiceValue));
                    break;
                case "jbl-light-pattern":
                    frame = JblPartyBoxProtocol.SetLightPattern(LightPattern(viewModel.ChoiceValue));
                    break;
                case "jbl-noise-control":
                    frame = JblHeadphonesProtocol.FrameForNoiseMode(viewModel.ChoiceValue);
                    break;
            }

            await SendFrameAsync(viewModel.Option.Id, viewModel.ChoiceValue, frame);
        }

        private async Task RunPartyBoxHeartbeatAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Gatt.WriteBytesAsync(
                        Address,
                        JblUuids.ControlService,
                        JblUuids.Write,
                        JblPartyBoxProtocol.Heartbeat,
                        false);
                }
                catch (Exception)
                {
                }

                try
                {
                    await Task.Delay(PartyBoxHeartbeatInterval, token);
                }
                catch (TaskCanceledException)
                {
                    return;
                }
            }
        }

        private Task LoadFromParentAsync()
        {
            return base.LoadAsync();
        }

        private Task ReloadFromParentAsync()
        {
            return base.ReloadAsync();
        }

        private async Task LoadJblStateAsync()
        {
            if (Page == null)
            {
                return;
            }

            EqualizerGains = JblSpeakerCatalog.Deserialize(EqualizerFamily, ReadSetting("jbl-equalizer", string.Empty));
            try
            {
                var info = await ReadInfoAsync();
                if (info != null)
                {
                    Page.ApplyIdentity(info.Serial, info.Firmware, null);
                    await SaveAccessoryBatteryAsync(info.BatteryPercent, info.IsCharging);
                }

                if (JblSpeakerCatalog.HasEqualizer(Page.Profile.Kind, Page.HardwareName))
                {
                    var eq = await ReadEqualizerAsync();
                    if (eq != null && eq.Gains.Length > 0)
                    {
                        EqualizerGains = eq.Gains;
                        SaveSetting("jbl-equalizer", JblSpeakerCatalog.Serialize(eq.Gains));
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private async Task<JblDeviceInfo> ReadInfoAsync()
        {
            var request = Page.Profile.Kind == AccessoryKind.JblPartyBox
                ? JblPartyBoxProtocol.RequestInfo
                : Page.Profile.Kind == AccessoryKind.JblHeadphones
                    ? JblHeadphonesProtocol.RequestInfo
                    : JblPortableInfo.Request;
            var reply = await Gatt.ExchangeAsync(
                Address,
                JblUuids.ControlService,
                JblUuids.Write,
                JblUuids.Notify,
                request,
                ExchangeTimeout);
            var frames = JblAaFrame.Decode(reply);
            var infoFrame = frames.FirstOrDefault(frame => frame.Command == 0x12);
            if (infoFrame.Payload == null)
            {
                return null;
            }

            if (Page.Profile.Kind == AccessoryKind.JblPartyBox)
            {
                return JblPartyBoxProtocol.ParseDeviceInfo(infoFrame.Payload);
            }

            if (Page.Profile.Kind == AccessoryKind.JblHeadphones)
            {
                return JblHeadphonesProtocol.ParseDeviceInfo(infoFrame.Payload);
            }

            return JblPortableInfo.Parse(infoFrame.Payload);
        }

        private async Task<JblEqSnapshot> ReadEqualizerAsync()
        {
            var family = EqualizerFamily;
            var request = family == JblEqFamily.PartyBoxSimple
                ? JblPartyBoxProtocol.RequestEq
                : JblPortableEq.ReadRequest(family);
            if (request.Length == 0)
            {
                return null;
            }

            var reply = await Gatt.ExchangeAsync(
                Address,
                JblUuids.ControlService,
                JblUuids.Write,
                JblUuids.Notify,
                request,
                ExchangeTimeout);
            if (family is JblEqFamily.Protocol4Parametric or JblEqFamily.Protocol4Quantized)
            {
                return null;
            }

            foreach (var frame in JblAaFrame.Decode(reply))
            {
                var snapshot = JblPortableEq.Parse(family, frame.Command, frame.Payload);
                if (snapshot != null)
                {
                    return snapshot;
                }
            }

            return null;
        }

        private async Task<bool> SendFrameAsync(string optionId, string stored, byte[] frame)
        {
            if (frame == null || frame.Length == 0)
            {
                SaveSetting(optionId, stored);
                SetCustomizeStatus("Opção salva neste aplicativo.");
                return true;
            }

            try
            {
                await Gatt.WriteBytesAsync(Address, JblUuids.ControlService, JblUuids.Write, frame, false);
                SaveSetting(optionId, stored);
                SetCustomizeStatus("Comando JBL enviado.");
                return true;
            }
            catch (Exception exception)
            {
                SetCustomizeStatus(exception.Message);
                return false;
            }
        }

        private static int BassLevel(string choice)
        {
            if (choice == JblChoiceIds.Bass2)
            {
                return 2;
            }

            return choice == JblChoiceIds.Bass1 ? 1 : 0;
        }

        private static byte LightPattern(string choice)
        {
            return choice switch
            {
                JblChoiceIds.LightRock => 1,
                JblChoiceIds.LightNeon => 2,
                JblChoiceIds.LightClub => 3,
                JblChoiceIds.LightFlow => 4,
                _ => 0
            };
        }
    }
}
