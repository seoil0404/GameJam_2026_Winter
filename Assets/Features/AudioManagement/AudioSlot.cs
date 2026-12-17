using UnityEngine;
using UnityEngine.Audio;

internal class AudioSlot
{
    public readonly AudioSource Source;
    public readonly Transform Transform;

    public SoundData Data { get; private set; }
    public int Version { get; private set; }
    public bool IsActive { get; private set; }
    public float StartTime { get; private set; }
    public float VolumeScale { get; set; } = 1f;
    public bool IsStopping => stopAfterFade;
    public bool IsPaused => pausedByHandle || pausedBySystem;

    private Transform followTarget;
    private bool isFollowing;
    private float baseVolume;
    private AudioSourceGain sourceGain;
    private float fade = 1f;
    private float fadeTarget = 1f;
    private float fadeSpeed;
    private bool stopAfterFade;
    private bool pausedByHandle;
    private bool pausedBySystem;
    private float playedTime;

    public AudioSlot(AudioSource source)
    {
        Source = source;
        Transform = source.transform;
        Source.playOnAwake = false;
    }

    public bool Play(SoundData data, AudioMixerGroup group, float fadeIn, float? spatialBlendOverride)
    {
        var clip = data.PickClip();
        if (clip == null)
            return false;

        Data = data;
        IsActive = true;
        StartTime = Time.unscaledTime;
        playedTime = 0f;
        VolumeScale = 1f;
        followTarget = null;
        isFollowing = false;
        stopAfterFade = false;
        pausedByHandle = false;
        pausedBySystem = false;

        float volume = data.RandomVolume();
        baseVolume = Mathf.Min(volume, 1f);
        if (volume > 1f)
        {
            if (sourceGain == null)
                sourceGain = Source.gameObject.AddComponent<AudioSourceGain>();

            sourceGain.SetGain(volume);
            sourceGain.enabled = true;
        }
        fade = fadeIn > 0f ? 0f : 1f;
        fadeTarget = 1f;
        fadeSpeed = fadeIn > 0f ? 1f / fadeIn : 0f;

        data.ApplyTo(Source, spatialBlendOverride);
        Source.clip = clip;
        Source.pitch = data.RandomPitch();
        Source.outputAudioMixerGroup = group;
        Source.volume = 0f;
        Source.Play();
        return true;
    }

    public void SetPosition(Vector3 position)
    {
        isFollowing = false;
        followTarget = null;
        Transform.position = position;
    }

    public void SetFollow(Transform target)
    {
        followTarget = target;
        isFollowing = target != null;
        if (isFollowing)
            Transform.position = target.position;
    }

    public void Stop(float fadeTime)
    {
        if (!IsActive)
            return;

        if (fadeTime <= 0f || IsPaused)
        {
            Release();
            return;
        }

        fadeTarget = 0f;
        fadeSpeed = Mathf.Max(fade, 0.0001f) / fadeTime;
        stopAfterFade = true;
    }

    public void SetHandlePaused(bool paused)
    {
        pausedByHandle = paused;
        ApplyPause();
    }

    public void SetSystemPaused(bool paused)
    {
        pausedBySystem = paused;
        ApplyPause();
    }

    public bool Tick(float deltaTime, float volumeMultiplier)
    {
        if (!IsActive)
            return false;

        if (isFollowing)
        {
            if (followTarget == null)
            {
                Release();
                return false;
            }
            Transform.position = followTarget.position;
        }

        if (!IsPaused && !Mathf.Approximately(fade, fadeTarget))
        {
            fade = fadeSpeed > 0f ? Mathf.MoveTowards(fade, fadeTarget, fadeSpeed * deltaTime) : fadeTarget;
            if (stopAfterFade && fade <= 0f)
            {
                Release();
                return false;
            }
        }

        Source.volume = baseVolume * VolumeScale * fade * volumeMultiplier;

        if (!IsPaused && !AudioListener.pause)
            playedTime += deltaTime * Mathf.Abs(Source.pitch);

        if (!Source.loop && !IsPaused && !Source.isPlaying && playedTime >= Source.clip.length)
        {
            Release();
            return false;
        }

        return true;
    }

    public void Release()
    {
        if (Source != null)
        {
            Source.Stop();
            Source.clip = null;
        }

        if (sourceGain != null)
            sourceGain.enabled = false;

        Data = null;
        followTarget = null;
        isFollowing = false;
        stopAfterFade = false;
        pausedByHandle = false;
        pausedBySystem = false;
        IsActive = false;
        Version++;
    }

    private void ApplyPause()
    {
        if (!IsActive)
            return;

        if (IsPaused)
            Source.Pause();
        else
            Source.UnPause();
    }
}
