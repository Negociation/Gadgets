using System;
using NokiaGadgets.Core;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    /// <summary>Plays packaged Treasure Tag alert cues; failures are swallowed so UI never depends on audio.</summary>
    public sealed class UiSoundService : IUiSoundService
    {
        private MediaPlayer _player;

        public void PlayFindPhone()
        {
            Play(TreasureTagAlertSoundCatalog.FindPhoneUri);
        }

        public void PlayLostTag()
        {
            Play(TreasureTagAlertSoundCatalog.LostTagUri);
        }

        public void Stop()
        {
            try
            {
                if (_player != null)
                {
                    _player.Pause();
                    _player.Source = null;
                }
            }
            catch (Exception)
            {
            }
        }

        private void Play(string uri)
        {
            try
            {
                EnsurePlayer();
                _player.Source = MediaSource.CreateFromUri(new Uri(uri));
                _player.Play();
            }
            catch (Exception)
            {
            }
        }

        private void EnsurePlayer()
        {
            if (_player != null)
            {
                return;
            }

            _player = new MediaPlayer
            {
                AudioCategory = MediaPlayerAudioCategory.Media,
                IsLoopingEnabled = false,
                Volume = 1.0
            };
            try
            {
                _player.CommandManager.IsEnabled = false;
            }
            catch (Exception)
            {
            }
        }
    }
}
