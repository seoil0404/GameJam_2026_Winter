using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

[NoAutoStaticsCleanup]
public static class SoundIdGenerator
{
    private const string SavePath = "Assets/Features/AudioManagement/Generated/SoundId.cs";

    private static bool scheduled;

    public static void Schedule()
    {
        if (scheduled)
            return;

        scheduled = true;
        EditorApplication.delayCall += () =>
        {
            scheduled = false;
            Generate();
        };
    }

    [MenuItem("Tools/Audio/Generate Sound Id")]
    public static void Generate()
    {
        var sounds = AssetDatabase.FindAssets("t:" + nameof(SoundData))
            .Select(guid => AssetDatabase.LoadAssetAtPath<SoundData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(sound => sound != null)
            .OrderBy(sound => sound.name)
            .ToList();

        UpdateLibrary(sounds);
        WriteEnum(sounds);
    }

    private static void UpdateLibrary(List<SoundData> sounds)
    {
        string[] guids = AssetDatabase.FindAssets("t:" + nameof(SoundLibrary));
        if (guids.Length == 0)
        {
            Debug.LogWarning("[SoundIdGenerator] SoundLibrary asset not found.");
            return;
        }

        if (guids.Length > 1)
            Debug.LogWarning("[SoundIdGenerator] Multiple SoundLibrary assets found. Only the first one is updated.");

        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetDatabase.GUIDToAssetPath(guids[0]));
        if (library.Sounds.SequenceEqual(sounds))
            return;

        library.SetSounds(sounds);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssetIfDirty(library);
    }

    private static void WriteEnum(List<SoundData> sounds)
    {
        var builder = new StringBuilder();
        builder.AppendLine("// AUTO GENERATED FILE - DO NOT MODIFY");
        builder.AppendLine("public enum SoundId");
        builder.AppendLine("{");
        builder.AppendLine("\tNone = 0,");

        var usedNames = new HashSet<string> { "None" };
        var usedIds = new Dictionary<int, string>();

        foreach (var sound in sounds)
        {
            string identifier = SoundData.ToIdentifier(sound.name);
            int id = SoundData.ComputeId(identifier);

            if (!usedNames.Add(identifier))
            {
                Debug.LogError($"[SoundIdGenerator] Duplicate sound name: {sound.name}", sound);
                continue;
            }

            if (usedIds.TryGetValue(id, out string other))
            {
                Debug.LogError($"[SoundIdGenerator] Id collision between {other} and {identifier}. Rename one of them.", sound);
                continue;
            }

            usedIds.Add(id, identifier);
            builder.AppendLine($"\t{identifier} = {id},");
        }

        builder.AppendLine("}");

        string content = builder.ToString();
        if (File.Exists(SavePath) && File.ReadAllText(SavePath) == content)
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
        File.WriteAllText(SavePath, content);
        AssetDatabase.ImportAsset(SavePath);
    }
}

internal class SoundDataPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        bool changed = importedAssets.Any(IsSoundData)
            || movedAssets.Any(IsSoundData)
            || deletedAssets.Any(path => path.EndsWith(".asset"));

        if (changed)
            SoundIdGenerator.Schedule();
    }

    private static bool IsSoundData(string path) =>
        path.EndsWith(".asset") && AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(SoundData);
}
