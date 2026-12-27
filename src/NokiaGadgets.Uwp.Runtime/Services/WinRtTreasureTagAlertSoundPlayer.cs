using System;
using System.IO;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.ApplicationModel;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    internal sealed class WinRtTreasureTagAlertSoundPlayer :
        ITreasureTagAlertSoundPlayer,
        ITreasureTagAlertSoundFailureNotifier
    {
        public static readonly WinRtTreasureTagAlertSoundPlayer Shared = new WinRtTreasureTagAlertSoundPlayer();

        private static readonly TimeSpan PlaybackTimeout = TimeSpan.FromSeconds(8);
        private static readonly TimeSpan ServiceTimeout = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan ServiceRetryInterval = TimeSpan.FromMinutes(1);
        private readonly object _serviceGate = new object();
        private DateTime _serviceRetryAfter = DateTime.MinValue;
        private readonly object _gate = new object();
        private Playback _current;

        public bool TryPlay(string audioUri)
        {
            return TryPlay(audioUri, null);
        }

        public bool TryPlay(string audioUri, Action onFailure)
        {
            var fileName = FileNameFor(audioUri);
            var path = Path.Combine(
                Package.Current.InstalledLocation.Path,
                "Assets",
                "TreasureTag",
                "Alerts",
                fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Treasure Tag alert sound is missing.", path);
            }

            if (!WinRtTreasureTagBackground.IsForeground)
            {
                return TryPlayThroughDeviceHub(audioUri, path);
            }

            var playback = new Playback { OnFailure = onFailure };
            Playback previous;
            lock (_gate)
            {
                previous = _current;
                _current = playback;
            }

            previous?.Finish();
            _ = PlayAsync(playback, path);
            return true;
        }

        private bool TryPlayThroughDeviceHub(string audioUri, string path)
        {
            if (WinRtMonitoringComposition.SelectCurrent().Context.Platform == MonitoringPlatform.Desktop
                || !WinRtModernGadgetsSettings.IsEnabled())
            {
                return false;
            }

            lock (_serviceGate)
            {
                if (DateTime.UtcNow < _serviceRetryAfter)
                {
                    return false;
                }

                var service = new DeviceHubTreasureTagSound(
                    ApplicationData.Current.LocalFolder.Path,
                    ServiceTimeout);
                if (!service.IsAvailable)
                {
                    return false;
                }

                var played = service.TryPlay(audioUri, path);
                if (!played)
                {
                    _serviceRetryAfter = DateTime.UtcNow + ServiceRetryInterval;
                }

                RuntimeDiagnosticLog.Write(
                    "treasure-tag",
                    "background sound service=" + (played ? "started" : "unavailable"));
                return played;
            }
        }

        private static string FileNameFor(string audioUri)
        {
            if (audioUri == TreasureTagAlertSoundCatalog.FindPhoneUri)
            {
                return TreasureTagAlertSoundCatalog.FindPhoneFileName;
            }

            if (audioUri == TreasureTagAlertSoundCatalog.LostTagUri)
            {
                return TreasureTagAlertSoundCatalog.LostTagFileName;
            }

            throw new ArgumentException("Unknown Treasure Tag alert sound.", nameof(audioUri));
        }

        private async Task PlayAsync(Playback playback, string path)
        {
            try
            {
                var file = await StorageFile.GetFileFromPathAsync(path);
                var stream = await file.OpenReadAsync();
                lock (playback.Gate)
                {
                    if (playback.Finished)
                    {
                        stream.Dispose();
                        return;
                    }

                    playback.Stream = stream;
                    var player = new MediaPlayer
                    {
                        AudioCategory = MediaPlayerAudioCategory.Alerts,
                        IsLoopingEnabled = false,
                        Volume = 1.0
                    };
                    playback.Player = player;
                    player.CommandManager.IsEnabled = false;
                    player.MediaEnded += (sender, args) => playback.Finish();
                    player.MediaFailed += (sender, args) =>
                    {
                        RuntimeDiagnosticLog.Write(
                            "treasure-tag",
                            "sound failed error=" + args.Error + " " + args.ErrorMessage);
                        playback.Fail();
                    };
                    playback.Source = MediaSource.CreateFromStream(stream, file.ContentType);
                    player.Source = playback.Source;
                    player.Play();
                }

                RuntimeDiagnosticLog.Write("treasure-tag", "sound started file=" + Path.GetFileName(path));
                await Task.WhenAny(playback.Completion.Task, Task.Delay(PlaybackTimeout)).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtTreasureTagAlertSoundPlayer", exception);
                playback.Fail();
            }
            finally
            {
                playback.Finish();
                lock (_gate)
                {
                    if (ReferenceEquals(_current, playback))
                    {
                        _current = null;
                    }
                }
            }
        }

        private sealed class Playback
        {
            public readonly object Gate = new object();
            public readonly TaskCompletionSource<bool> Completion =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            public MediaPlayer Player;
            public MediaSource Source;
            public Windows.Storage.Streams.IRandomAccessStreamWithContentType Stream;
            public bool Finished;
            public Action OnFailure;

            public void Fail()
            {
                Action callback;
                lock (Gate)
                {
                    if (Finished)
                    {
                        return;
                    }

                    callback = OnFailure;
                    OnFailure = null;
                }

                Finish();
                callback?.Invoke();
            }

            public void Finish()
            {
                MediaPlayer player;
                MediaSource source;
                IDisposable stream;
                lock (Gate)
                {
                    if (Finished)
                    {
                        return;
                    }

                    Finished = true;
                    player = Player;
                    source = Source;
                    stream = Stream;
                    Player = null;
                    Source = null;
                    Stream = null;
                }

                Completion.TrySetResult(true);
                // Dispose outside the media callback to avoid reentering the player.
                _ = Task.Run(() =>
                {
                    try
                    {
                        player?.Dispose();
                        source?.Dispose();
                        stream?.Dispose();
                    }
                    catch (Exception exception)
                    {
                        RuntimeExceptionLog.Write("WinRtTreasureTagAlertSoundPlayer.Dispose", exception);
                    }
                });
            }
        }
    }
}
