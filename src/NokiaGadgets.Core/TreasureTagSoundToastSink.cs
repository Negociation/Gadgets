namespace NokiaGadgets.Core;

public interface ITreasureTagAlertSoundPlayer
{
    /// <summary>Starts direct playback. Returns false when the toast should play the sound.</summary>
    bool TryPlay(string audioUri);
}

public interface ITreasureTagAlertSoundFailureNotifier
{
    bool TryPlay(string audioUri, Action onFailure);
}

/// <summary>Plays Treasure Tag alerts directly, as the legacy Nokia Gadgets app did.</summary>
public sealed class TreasureTagSoundToastSink : IAccessoryToastSink
{
    private readonly IAccessoryToastSink _toasts;
    private readonly ITreasureTagAlertSoundPlayer _player;
    private readonly Action<Exception>? _log;

    public TreasureTagSoundToastSink(
        IAccessoryToastSink toasts,
        ITreasureTagAlertSoundPlayer player,
        Action<Exception>? log = null)
    {
        _toasts = toasts ?? throw new ArgumentNullException(nameof(toasts));
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _log = log;
    }

    public void Show(
        string title,
        string body,
        string iconUri,
        string launchArguments,
        bool silent = false,
        string? audioUri = null)
    {
        if (!IsTreasureTagSound(audioUri))
        {
            _toasts.Show(title, body, iconUri, launchArguments, silent, audioUri);
            return;
        }

        if (silent)
        {
            _toasts.Show(title, body, iconUri, launchArguments, silent: true);
            return;
        }

        var played = false;
        var delivery = new Delivery();

        void Fallback()
        {
            lock (delivery)
            {
                if (!delivery.Shown)
                {
                    delivery.Failed = true;
                    return;
                }
            }

            try
            {
                _toasts.Show(title, body, iconUri, launchArguments, silent: false, audioUri: audioUri);
            }
            catch (Exception exception)
            {
                _log?.Invoke(exception);
            }
        }

        try
        {
            played = _player is ITreasureTagAlertSoundFailureNotifier notifier
                ? notifier.TryPlay(audioUri!, Fallback)
                : _player.TryPlay(audioUri!);
        }
        catch (Exception exception)
        {
            _log?.Invoke(exception);
        }

        lock (delivery)
        {
            if (delivery.Failed)
            {
                played = false;
            }

            _toasts.Show(
                title,
                body,
                iconUri,
                launchArguments,
                silent: played,
                audioUri: played ? null : audioUri);
            delivery.Shown = played;
        }
    }

    private sealed class Delivery
    {
        public bool Shown;
        public bool Failed;
    }

    private static bool IsTreasureTagSound(string? audioUri)
    {
        return string.Equals(audioUri, TreasureTagAlertSoundCatalog.FindPhoneUri, StringComparison.Ordinal)
            || string.Equals(audioUri, TreasureTagAlertSoundCatalog.LostTagUri, StringComparison.Ordinal);
    }
}
