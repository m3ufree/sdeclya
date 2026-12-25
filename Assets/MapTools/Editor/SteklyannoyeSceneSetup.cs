using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SteklyannoyeSceneSetup
{
    static SteklyannoyeSceneSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorSceneManager.GetActiveScene().path == ScenePath)
                EnsureModel();
        };
    }

    public const string ScenePath = "Assets/Steklyannoye - Winter Map/Steklyannoye - Scene.unity";
    public const string ModelPath = "Assets/Steklyannoye - Winter Map/ResourcesSteklyannoye/Map_Steklyannoye_Winter.fbx";

    [MenuItem("Steklyannoye/Setup Scene")]
    public static void EnsureModel()
    {
        if (!File.Exists(ScenePath))
            throw new FileNotFoundException("Steklyannoye scene is missing.", ScenePath);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureModelInScene(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void EnsureModelInScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        GameObject staticParent = System.Array.Find(roots, root => root.name == "static_parent");
        if (staticParent == null)
            throw new MissingComponentException("static_parent is missing from the Steklyannoye scene.");
        if (staticParent.transform.Find("Map_Steklyannoye_Winter") != null)
            return;
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
            throw new FileNotFoundException("Steklyannoye FBX model is missing.", ModelPath);
        GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
        instance.name = "Map_Steklyannoye_Winter";
        instance.transform.SetParent(staticParent.transform, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
