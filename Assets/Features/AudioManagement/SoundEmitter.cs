using UnityEngine;

public class SoundEmitter : MonoBehaviour
{
    [SerializeField] private SoundId sound;
    [SerializeField] private bool spatial = true;
    [SerializeField] private bool followTransform = true;

    [Header("Trigger")]
    [SerializeField] private bool playOnEnable;
    [SerializeField] private bool stopOnDisable = true;
    [SerializeField] private bool playOnTriggerEnter;
    [SerializeField] private string triggerTag = "Player";

    [Header("Stop")]
    [SerializeField, Min(0f)] private float stopFadeTime = 0.2f;

    private SoundHandle handle;

    public SoundHandle Handle => handle;

    private void OnEnable()
    {
        if (playOnEnable)
            Play();
    }

    private void OnDisable()
    {
        if (stopOnDisable)
            handle.Stop(stopFadeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!playOnTriggerEnter)
            return;

        if (string.IsNullOrEmpty(triggerTag) || other.CompareTag(triggerTag))
            Play();
    }

    public void Play()
    {
        if (!spatial)
            handle = AudioManager.PlaySfx(sound);
        else if (followTransform)
            handle = AudioManager.PlaySfxFollow(sound, transform);
        else
            handle = AudioManager.PlaySfxAt(sound, transform.position);
    }

    public void Play(SoundId id)
    {
        sound = id;
        Play();
    }

    public void Stop()
    {
        handle.Stop(stopFadeTime);
    }
}
