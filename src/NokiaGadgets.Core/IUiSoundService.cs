namespace NokiaGadgets.Core;

/// <summary>Short packaged sound cues. Failures stay inside the player so UI never depends on audio.</summary>
public interface IUiSoundService
{
    void PlayFindPhone();

    void PlayLostTag();

    void Stop();
}
