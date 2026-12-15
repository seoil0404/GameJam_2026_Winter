using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class AudioManager : MonoBehaviour
{
    private const string ResourcePath = "AudioManager";
    private const string PrefsPrefix = "Audio.";
    private const float MinDecibel = -80f;

    private static AudioManager instance;

    [SerializeField] private SoundLibrary library;

    [Header("Mixer")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;
    [SerializeField] private AudioMixerSnapshot normalSnapshot;
    [SerializeField] private AudioMixerSnapshot pausedSnapshot;

    [Header("Pool")]
    [SerializeField, Min(1)] private int initialPoolSize = 16;
    [SerializeField, Min(1)] private int maxPoolSize = 48;

    [Header("BGM")]
    [SerializeField, Min(0f)] private float defaultBgmFade = 1f;

    [Header("Ducking")]
    [SerializeField, Range(0f, 1f)] private float duckVolume = 0.35f;
    [SerializeField, Min(0.01f)] private float duckAttack = 0.1f;
    [SerializeField, Min(0.01f)] private float duckRelease = 0.6f;

    [Header("Default Volume")]
    [SerializeField, Range(0f, 1f)] private float defaultMasterVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float defaultBgmVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float defaultSfxVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float defaultUiVolume = 1f;

    private static readonly AudioChannel[] Channels = (AudioChannel[])Enum.GetValues(typeof(AudioChannel));

    private readonly List<AudioSlot> pool = new List<AudioSlot>();
    private readonly AudioSlot[] bgmSlots = new AudioSlot[2];
    private readonly Dictionary<SoundData, float> lastPlayTimes = new Dictionary<SoundData, float>();
    private readonly float[] volumes = new float[Channels.Length];
    private readonly bool[] mutes = new bool[Channels.Length];

    private Dictionary<int, SoundData> sounds = new Dictionary<int, SoundData>();
    private int currentBgmIndex;
    private float duck = 1f;
    private bool isGamePaused;

    public static event Action<AudioChannel, float> VolumeChanged;

    public static bool IsReady => instance != null;
    public static bool IsGamePaused => instance != null && instance.isGamePaused;

    public static SoundData CurrentBgm
    {
        get
        {
            if (instance == null)
                return null;

            var slot = instance.bgmSlots[instance.currentBgmIndex];
            return slot.IsActive && !slot.IsStopping ? slot.Data : null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        var prefab = Resources.Load<AudioManager>(ResourcePath);
        if (prefab != null)
        {
            Instantiate(prefab).name = nameof(AudioManager);
            return;
        }

        Debug.LogWarning($"[AudioManager] Resources/{ResourcePath} prefab not found. Running without library and mixer.");
        new GameObject(nameof(AudioManager)).AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        if (library != null)
            sounds = library.BuildLookup();

        for (int i = 0; i < bgmSlots.Length; i++)
            bgmSlots[i] = CreateSlot($"BGM {i}");

        for (int i = 0; i < initialPoolSize; i++)
            pool.Add(CreateSlot($"SFX {i}"));

        LoadVolumes();
    }

    private void Start()
    {
        foreach (var channel in Channels)
            ApplyChannelVolume(channel);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void LateUpdate()
    {
        float deltaTime = Time.unscaledDeltaTime;
        bool shouldDuck = false;

        foreach (var slot in pool)
        {
            if (!slot.IsActive)
                continue;

            var data = slot.Data;
            if (slot.Tick(deltaTime, CategoryMultiplier(data.Category)) && data.DuckBgm && !slot.IsPaused)
                shouldDuck = true;
        }

        float duckTarget = shouldDuck ? duckVolume : 1f;
        float duckDuration = duckTarget < duck ? duckAttack : duckRelease;
        duck = Mathf.MoveTowards(duck, duckTarget, (1f - duckVolume) / duckDuration * deltaTime);

        float bgmMultiplier = CategoryMultiplier(SoundCategory.Bgm) * duck;
        foreach (var slot in bgmSlots)
            slot.Tick(deltaTime, bgmMultiplier);
    }

    public static void PlayBgm(SoundId id, float fadeTime = -1f)
    {
        if (!TryGetInstanceAndSound(id, out var manager, out var data))
            return;

        manager.PlayBgmInternal(data, fadeTime < 0f ? manager.defaultBgmFade : fadeTime);
    }

    public static void StopBgm(float fadeTime = -1f)
    {
        if (instance == null)
            return;

        float fade = fadeTime < 0f ? instance.defaultBgmFade : fadeTime;
        foreach (var slot in instance.bgmSlots)
            slot.Stop(fade);
    }

    public static void PauseBgm()
    {
        if (instance != null)
            instance.bgmSlots[instance.currentBgmIndex].SetHandlePaused(true);
    }

    public static void ResumeBgm()
    {
        if (instance != null)
            instance.bgmSlots[instance.currentBgmIndex].SetHandlePaused(false);
    }

    public static SoundHandle PlaySfx(SoundId id)
    {
        if (!TryGetInstanceAndSound(id, out var manager, out var data))
            return SoundHandle.Invalid;

        return manager.PlayOneShot(data, 0f, null, null);
    }

    public static SoundHandle PlaySfxAt(SoundId id, Vector3 position)
    {
        if (!TryGetInstanceAndSound(id, out var manager, out var data))
            return SoundHandle.Invalid;

        return manager.PlayOneShot(data, Spatial(data), position, null);
    }

    public static SoundHandle PlaySfxFollow(SoundId id, Transform target)
    {
        if (target == null)
            return PlaySfx(id);

        if (!TryGetInstanceAndSound(id, out var manager, out var data))
            return SoundHandle.Invalid;

        return manager.PlayOneShot(data, Spatial(data), target.position, target);
    }

    public static void StopAllSfx(float fadeTime = 0f)
    {
        if (instance == null)
            return;

        foreach (var slot in instance.pool)
            slot.Stop(fadeTime);
    }

    public static void SetGamePaused(bool paused, float transitionTime = 0.3f)
    {
        if (instance == null || instance.isGamePaused == paused)
            return;

        instance.isGamePaused = paused;
        foreach (var slot in instance.pool)
        {
            if (slot.IsActive && slot.Data.Category == SoundCategory.Sfx)
                slot.SetSystemPaused(paused);
        }

        TransitionToSnapshot(paused ? AudioSnapshotType.Paused : AudioSnapshotType.Normal, transitionTime);
    }

    public static void TransitionToSnapshot(AudioSnapshotType type, float transitionTime = 0.3f)
    {
        if (instance == null)
            return;

        var snapshot = type == AudioSnapshotType.Paused ? instance.pausedSnapshot : instance.normalSnapshot;
        if (snapshot != null)
            snapshot.TransitionTo(transitionTime);
    }

    public static void SetVolume(AudioChannel channel, float volume)
    {
        if (instance == null)
            return;

        volume = Mathf.Clamp01(volume);
        instance.volumes[(int)channel] = volume;
        PlayerPrefs.SetFloat(VolumeKey(channel), volume);
        instance.ApplyChannelVolume(channel);
        VolumeChanged?.Invoke(channel, volume);
    }

    public static float GetVolume(AudioChannel channel) =>
        instance != null ? instance.volumes[(int)channel] : 1f;

    public static void SetMute(AudioChannel channel, bool mute)
    {
        if (instance == null)
            return;

        instance.mutes[(int)channel] = mute;
        PlayerPrefs.SetInt(MuteKey(channel), mute ? 1 : 0);
        instance.ApplyChannelVolume(channel);
        VolumeChanged?.Invoke(channel, instance.volumes[(int)channel]);
    }

    public static bool IsMuted(AudioChannel channel) =>
        instance != null && instance.mutes[(int)channel];

    public static bool TryGetSound(SoundId id, out SoundData data)
    {
        data = null;
        return instance != null && instance.sounds.TryGetValue((int)id, out data);
    }

    private static bool TryGetInstanceAndSound(SoundId id, out AudioManager manager, out SoundData data)
    {
        manager = instance;
        data = null;

        if (manager == null || id == SoundId.None)
            return false;

        if (!manager.sounds.TryGetValue((int)id, out data) || data == null)
        {
            Debug.LogWarning($"[AudioManager] Sound not found in library: {id}");
            return false;
        }

        return true;
    }

    private static float Spatial(SoundData data) => data.SpatialBlend > 0f ? data.SpatialBlend : 1f;

    private void PlayBgmInternal(SoundData data, float fadeTime)
    {
        var current = bgmSlots[currentBgmIndex];
        if (current.IsActive && !current.IsStopping && current.Data == data)
        {
            current.SetHandlePaused(false);
            return;
        }

        current.Stop(fadeTime);

        currentBgmIndex = 1 - currentBgmIndex;
        var next = bgmSlots[currentBgmIndex];
        next.Release();

        if (next.Play(data, GroupFor(data.Category), fadeTime, 0f))
            next.Tick(0f, CategoryMultiplier(SoundCategory.Bgm) * duck);
    }

    private SoundHandle PlayOneShot(SoundData data, float? spatialBlend, Vector3? position, Transform follow)
    {
        float now = Time.unscaledTime;
        if (data.Cooldown > 0f && lastPlayTimes.TryGetValue(data, out float last) && now - last < data.Cooldown)
            return SoundHandle.Invalid;

        var slot = AcquireSlot(data);
        if (!slot.Play(data, GroupFor(data.Category), 0f, spatialBlend ?? 0f))
            return SoundHandle.Invalid;

        lastPlayTimes[data] = now;

        if (follow != null)
            slot.SetFollow(follow);
        else if (position.HasValue)
            slot.SetPosition(position.Value);
        else
            slot.SetPosition(transform.position);

        if (isGamePaused && data.Category == SoundCategory.Sfx)
            slot.SetSystemPaused(true);

        slot.Tick(0f, CategoryMultiplier(data.Category));
        return new SoundHandle(slot);
    }

    private AudioSlot AcquireSlot(SoundData data)
    {
        if (data.MaxInstances > 0)
        {
            int count = 0;
            AudioSlot oldestSame = null;
            foreach (var slot in pool)
            {
                if (!slot.IsActive || slot.Data != data)
                    continue;

                count++;
                if (oldestSame == null || slot.StartTime < oldestSame.StartTime)
                    oldestSame = slot;
            }

            if (count >= data.MaxInstances && oldestSame != null)
            {
                oldestSame.Release();
                return oldestSame;
            }
        }

        foreach (var slot in pool)
        {
            if (!slot.IsActive)
                return slot;
        }

        if (pool.Count < maxPoolSize)
        {
            var created = CreateSlot($"SFX {pool.Count}");
            pool.Add(created);
            return created;
        }

        AudioSlot victim = null;
        foreach (var slot in pool)
        {
            bool better = victim == null
                || (victim.Data.Loop && !slot.Data.Loop)
                || (victim.Data.Loop == slot.Data.Loop && slot.StartTime < victim.StartTime);
            if (better)
                victim = slot;
        }

        victim.Release();
        return victim;
    }

    private AudioSlot CreateSlot(string slotName)
    {
        var go = new GameObject(slotName);
        go.transform.SetParent(transform, false);
        return new AudioSlot(go.AddComponent<AudioSource>());
    }

    private AudioMixerGroup GroupFor(SoundCategory category) => category switch
    {
        SoundCategory.Bgm => bgmGroup,
        SoundCategory.Ui => uiGroup,
        _ => sfxGroup,
    };

    private float CategoryMultiplier(SoundCategory category)
    {
        if (mixer != null)
            return 1f;

        var channel = category switch
        {
            SoundCategory.Bgm => AudioChannel.Bgm,
            SoundCategory.Ui => AudioChannel.Ui,
            _ => AudioChannel.Sfx,
        };
        return EffectiveVolume(channel);
    }

    private float EffectiveVolume(AudioChannel channel) =>
        mutes[(int)channel] ? 0f : volumes[(int)channel];

    private void ApplyChannelVolume(AudioChannel channel)
    {
        float volume = EffectiveVolume(channel);

        if (mixer != null)
        {
            if (!mixer.SetFloat(ParameterName(channel), ToDecibel(volume)))
                Debug.LogWarning($"[AudioManager] Mixer parameter not exposed: {ParameterName(channel)}");
        }
        else if (channel == AudioChannel.Master)
        {
            AudioListener.volume = volume;
        }
    }

    private void LoadVolumes()
    {
        foreach (var channel in Channels)
        {
            int i = (int)channel;
            volumes[i] = PlayerPrefs.GetFloat(VolumeKey(channel), DefaultVolume(channel));
            mutes[i] = PlayerPrefs.GetInt(MuteKey(channel), 0) == 1;
        }
    }

    private float DefaultVolume(AudioChannel channel) => channel switch
    {
        AudioChannel.Bgm => defaultBgmVolume,
        AudioChannel.Sfx => defaultSfxVolume,
        AudioChannel.Ui => defaultUiVolume,
        _ => defaultMasterVolume,
    };

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        foreach (var slot in pool)
        {
            if (slot.IsActive && slot.Data.Category == SoundCategory.Sfx)
                slot.Release();
        }

        lastPlayTimes.Clear();
    }

    public static string ParameterName(AudioChannel channel) => channel + "Volume";

    private static string VolumeKey(AudioChannel channel) => PrefsPrefix + "Volume." + channel;
    private static string MuteKey(AudioChannel channel) => PrefsPrefix + "Mute." + channel;

    private static float ToDecibel(float linear) =>
        linear <= 0.0001f ? MinDecibel : Mathf.Log10(linear) * 20f;
}
