using UnityEngine;

public readonly struct SoundHandle
{
    private readonly AudioSlot slot;
    private readonly int version;

    internal SoundHandle(AudioSlot slot)
    {
        this.slot = slot;
        version = slot.Version;
    }

    public static SoundHandle Invalid => default;

    public bool IsValid => slot != null && slot.Version == version && slot.IsActive;
    public bool IsPlaying => IsValid && !slot.IsPaused && !slot.IsStopping;
    public SoundData Data => IsValid ? slot.Data : null;

    public void Stop(float fadeTime = 0f)
    {
        if (IsValid)
            slot.Stop(fadeTime);
    }

    public void Pause()
    {
        if (IsValid)
            slot.SetHandlePaused(true);
    }

    public void Resume()
    {
        if (IsValid)
            slot.SetHandlePaused(false);
    }

    public void SetVolume(float volumeScale)
    {
        if (IsValid)
            slot.VolumeScale = Mathf.Max(0f, volumeScale);
    }

    public void SetPitch(float pitch)
    {
        if (IsValid)
            slot.Source.pitch = pitch;
    }

    public void SetPosition(Vector3 position)
    {
        if (IsValid)
            slot.SetPosition(position);
    }

    public void Follow(Transform target)
    {
        if (IsValid)
            slot.SetFollow(target);
    }
}
