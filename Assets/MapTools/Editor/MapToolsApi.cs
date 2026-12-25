using UnityEditor;
using UnityEngine;
using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class MapsWrapper
{
    public MapConfiguration[] maps;
}

[System.Serializable]
public class MapConfiguration
{
    public string MapTitleEn;
    public string MapTitleRu;
    public string DescriptionEn;
    public string DescriptionRu;
    public string Author;
    public string ScreenshotPath;
    public bool IsForPowerfulPhone;
    public string MinimalGameVersion;
    public string MapVersion;
    public string ScenePath;
    public string ResourceFolderPath;
}

public class MapToolsApi
{
    public static List<MapConfiguration> Maps = new List<MapConfiguration>();
    public static int SelectedMapIndex = 0;
    static string mapsDataFilePath = Path.Combine(Application.dataPath, "MapTools/Editor/Resources/mapsData.json");

    public const string Version = "1.4";

    public static void BuildAllAssetBundlesIos() => BuildSelected(BuildTarget.iOS);
    public static void BuildAllAssetBundlesAndroid() => BuildSelected(BuildTarget.Android);

    private static void BuildSelected(BuildTarget target)
    {
        try
        {
            MapConfiguration currentMap = GetCurrentMap();
            if (currentMap != null && currentMap.MapTitleEn == "Steklyannoye Winter")
                SteklyannoyeSceneSetup.EnsureModel();
            string path = MapBundleBuilder.Build(currentMap, target, "MapsBuilds");
            Debug.Log($"Map saved to {path}");
            if (!Application.isBatchMode)
                EditorUtility.RevealInFinder(path);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    public static void LoadMaps()
    {
        if (File.Exists(mapsDataFilePath))
        {
            string json = File.ReadAllText(mapsDataFilePath);
            MapsWrapper wrapper = JsonUtility.FromJson<MapsWrapper>(json);
            if (wrapper != null && wrapper.maps != null)
                Maps = new List<MapConfiguration>(wrapper.maps);
        }

        if (Maps == null)
            Maps = new List<MapConfiguration>();
    }

    public static void SaveMaps() => WriteMaps(Maps);

    private static void WriteMaps(List<MapConfiguration> maps)
    {
        var wrapper = new MapsWrapper { maps = maps.ToArray() };
        Directory.CreateDirectory(Path.GetDirectoryName(mapsDataFilePath));
        string temporary = mapsDataFilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonUtility.ToJson(wrapper, true));
            PublishMaps(temporary, mapsDataFilePath);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

#if UNITY_EDITOR_WIN
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode,
        SetLastError = true, ExactSpelling = true)]
    private static extern bool MoveFileExW(string source, string destination, uint flags);
#endif

    private static void PublishMaps(string temporary, string destination)
    {
#if UNITY_EDITOR_WIN
        // Same-directory rename publishes the complete JSON in one operation.
        const uint replaceExisting = 1;
        for (int attempt = 0; ; attempt++)
        {
            if (MoveFileExW(temporary, destination, replaceExisting))
                return;

            int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            // Readers that omit FileShare.Delete can briefly block the rename.
            bool mayBeLocked = error == 5 || error == 32 || error == 33;
            if (!mayBeLocked || attempt == 5)
                throw new IOException($"Could not save {destination} (Windows error {error}).",
                    new System.ComponentModel.Win32Exception(error));
            System.Threading.Thread.Sleep(20 << attempt);
        }
#else
        if (File.Exists(destination))
            File.Replace(temporary, destination, null);
        else
            File.Move(temporary, destination);
#endif
    }

    internal static string UniqueTitle(string proposed, MapConfiguration edited = null)
    {
        string title = string.IsNullOrWhiteSpace(proposed) ? "New Map" : proposed.Trim();
        // Archive filenames omit spaces. Keep two maps from publishing to the same ZIP.
        var names = new HashSet<string>(Maps.Where(map => map != edited)
            .Select(map => (map.MapTitleEn ?? "").Replace(" ", "")), StringComparer.OrdinalIgnoreCase);
        string candidate = title;
        for (int suffix = 2; names.Contains(candidate.Replace(" ", "")); suffix++)
            candidate = $"{title} {suffix}";
        return candidate;
    }

    internal static void RemoveSelectedMap()
    {
        var next = new List<MapConfiguration>(Maps);
        next.RemoveAt(SelectedMapIndex);
        if (next.Count == 0)
            next.Add(CreateMap("New Map"));
        CommitLibrary(next, Math.Min(SelectedMapIndex, next.Count - 1));
    }

    public static MapConfiguration GetCurrentMap()
    {
        if (Maps != null && Maps.Count > 0 && SelectedMapIndex >= 0 && SelectedMapIndex < Maps.Count)
            return Maps[SelectedMapIndex];
        return null;
    }

    public static void AddMap()
    {
        var next = new List<MapConfiguration>(Maps) { CreateMap(UniqueTitle("New Map")) };
        CommitLibrary(next, next.Count - 1);
    }

    private static void CommitLibrary(List<MapConfiguration> next, int selectedIndex)
    {
        WriteMaps(next);
        Maps = next;
        SelectedMapIndex = selectedIndex;
    }

    private static MapConfiguration CreateMap(string title)
    {
        MapConfiguration newMap = new MapConfiguration();
        newMap.MapTitleEn = title;
        newMap.MapTitleRu = "Новая карта";
        newMap.DescriptionEn = "Here is the description in English";
        newMap.DescriptionRu = "Здесь описание на Русском языке";
        newMap.Author = "Unknown";
        newMap.ScreenshotPath = "";
        newMap.IsForPowerfulPhone = true;
        newMap.MinimalGameVersion = "1.3.1";
        newMap.MapVersion = "0.1";
        newMap.ScenePath = "";
        newMap.ResourceFolderPath = "";
        return newMap;
    }
}