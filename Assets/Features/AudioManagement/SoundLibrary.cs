using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Audio/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [SerializeField] private List<SoundData> sounds = new List<SoundData>();

    public IReadOnlyList<SoundData> Sounds => sounds;

    public Dictionary<int, SoundData> BuildLookup()
    {
        var lookup = new Dictionary<int, SoundData>();
        foreach (var sound in sounds)
        {
            if (sound == null)
                continue;

            if (!lookup.TryAdd(sound.Id, sound))
                Debug.LogError($"[AudioManager] Duplicate sound id: {sound.name}", sound);
        }
        return lookup;
    }

#if UNITY_EDITOR
    public void SetSounds(IEnumerable<SoundData> newSounds)
    {
        sounds = new List<SoundData>(newSounds);
    }
#endif
}
