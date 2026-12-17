using System.Text.RegularExpressions;
using UnityEngine;

[CreateAssetMenu(fileName = "NewSound", menuName = "Audio/Sound Data")]
public class SoundData : ScriptableObject
{
    private const float MaxVolume = 2f;

    [SerializeField] private AudioClip[] clips = new AudioClip[0];
    [SerializeField] private SoundCategory category = SoundCategory.Sfx;

    [Header("Volume & Pitch")]
    [SerializeField, Range(0f, MaxVolume)] private float volume = 1f;
    [SerializeField, Range(0f, 0.5f)] private float volumeVariance;
    [SerializeField, Range(0.1f, 3f)] private float pitch = 1f;
    [SerializeField, Range(0f, 0.5f)] private float pitchVariance;
    [SerializeField] private bool loop;

    [Header("3D")]
    [SerializeField, Range(0f, 1f)] private float spatialBlend;
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 30f;
    [SerializeField] private AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    [Header("Limit")]
    [SerializeField, Min(0f)] private float cooldown;
    [SerializeField, Min(0)] private int maxInstances;

    [Header("Ducking")]
    [SerializeField] private bool duckBgm;

    private int lastClipIndex = -1;

    public SoundCategory Category => category;
    public bool Loop => loop;
    public float Cooldown => cooldown;
    public int MaxInstances => maxInstances;
    public bool DuckBgm => duckBgm;
    public bool HasClip => clips != null && clips.Length > 0;
    public int Id => ComputeId(ToIdentifier(name));

    public AudioClip PickClip()
    {
        if (!HasClip)
            return null;

        if (clips.Length == 1)
            return clips[0];

        int index = Random.Range(0, clips.Length);
        if (index == lastClipIndex)
            index = (index + Random.Range(1, clips.Length)) % clips.Length;

        lastClipIndex = index;
        return clips[index];
    }

    public float RandomVolume() =>
        Mathf.Clamp(volume + Random.Range(-volumeVariance, volumeVariance), 0f, MaxVolume);

    public float RandomPitch() =>
        Mathf.Max(0.01f, pitch + Random.Range(-pitchVariance, pitchVariance));

    public void ApplyTo(AudioSource source, float? spatialBlendOverride = null)
    {
        source.loop = loop;
        source.spatialBlend = spatialBlendOverride ?? spatialBlend;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.rolloffMode = rolloffMode;
    }

    public float SpatialBlend => spatialBlend;

    public static string ToIdentifier(string rawName)
    {
        if (string.IsNullOrEmpty(rawName))
            return "_";

        string identifier = Regex.Replace(rawName, @"[^a-zA-Z0-9_]", "_");
        if (char.IsDigit(identifier[0]))
            identifier = "_" + identifier;

        return identifier;
    }

    public static int ComputeId(string identifier)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char c in identifier)
            {
                hash ^= c;
                hash *= 16777619;
            }

            int id = (int)(hash & 0x7FFFFFFF);
            return id == 0 ? 1 : id;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (maxDistance < minDistance)
            maxDistance = minDistance;
    }
#endif
}
