using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Content;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

internal static class MapBundleBuilder
{
    internal static string Build(MapConfiguration map, BuildTarget target, string outputFolder)
    {
        if (map == null || string.IsNullOrWhiteSpace(map.ScenePath) ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(map.ScenePath) == null)
            throw new InvalidOperationException("Select a valid map scene.");
        if (target != BuildTarget.Android && target != BuildTarget.iOS)
            throw new ArgumentException("Unsupported map platform.", nameof(target));
        MapArchive.Validate(map);
        var group = BuildPipeline.GetBuildTargetGroup(target);
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
            throw new InvalidOperationException($"Install {target} Build Support in Unity Hub.");
        var scene = SceneManager.GetSceneByPath(map.ScenePath);
        if (scene.IsValid() && scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("The selected scene could not be saved.");
        if (target != EditorUserBuildSettings.activeBuildTarget &&
            !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            throw new InvalidOperationException($"Could not switch to {target}.");

        string tempDir = Path.Combine("Temp", "MapTools", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            string[] resources = GetSceneResources(map.ScenePath, target);
            var bundles = new List<AssetBundleBuild>
            {
                new AssetBundleBuild { assetBundleName = "scene", assetNames = new[] { map.ScenePath } }
            };
            if (resources.Length > 0)
                bundles.Add(new AssetBundleBuild { assetBundleName = "resource", assetNames = resources });

            var manifest = BuildPipeline.BuildAssetBundles(tempDir, bundles.ToArray(), BuildAssetBundleOptions.None, target);
            if (manifest == null || bundles.Any(bundle => !manifest.GetAllAssetBundles().Contains(bundle.assetBundleName)))
                throw new InvalidOperationException("Unity did not produce the requested map bundles.");

            // Unity omits empty bundles. For a self-contained scene, its generated manifest
            // is a loadable Resource companion with no map assets and no external dependencies.
            if (resources.Length == 0)
                File.Copy(Path.Combine(tempDir, Path.GetFileName(tempDir)), Path.Combine(tempDir, "resource"));

            return MapArchive.Write(map, target, tempDir, outputFolder);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    static string[] GetSceneResources(string scenePath, BuildTarget target)
    {
        var settings = new BuildSettings { target = target, group = BuildPipeline.GetBuildTargetGroup(target) };
        // Ask Unity for serialized player references after scene processing (including baked data).
        var references = ContentBuildInterface.CalculatePlayerDependenciesForScene(
            scenePath, settings, new BuildUsageTagSet()).referencedObjects;
        var resources = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var guid in references.Select(id => id.guid).Distinct())
        {
            string path = AssetDatabase.GUIDToAssetPath(guid.ToString());
            if (!(path.StartsWith("Assets/", StringComparison.Ordinal) ||
                  path.StartsWith("Packages/", StringComparison.Ordinal)))
                continue;
            var type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (type != null && type != typeof(MonoScript) && type != typeof(SceneAsset) &&
                type != typeof(LightingDataAsset) && type != typeof(DefaultAsset) && !(AssetImporter.GetAtPath(path) is PluginImporter))
                resources.Add(path);
        }
        return resources.ToArray();
    }
}
